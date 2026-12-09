using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Game.Net;
using NUnit.Framework;

namespace Game.Tests
{
    public class BackgroundRunnerTests
    {
        static void WaitFor(Func<bool> condition)
        {
            var watch = Stopwatch.StartNew();
            while (!condition())
            {
                if (watch.ElapsedMilliseconds > 5000) Assert.Fail("5초 안에 조건이 맞지 않았다.");
                Thread.Sleep(2);
            }
        }

        static Action<Exception> FailOnError => error => Assert.Fail("실패가 왔다: " + error);

        [Test]
        public void DrainRunsOnlyWhatWasQueuedAtStart()
        {
            var queue = new MainThreadQueue();
            var ran = new List<string>();
            queue.Post(() =>
            {
                ran.Add("first");
                queue.Post(() => ran.Add("second"));
            });

            Assert.AreEqual(1, queue.Drain());
            CollectionAssert.AreEqual(new[] { "first" }, ran);
            Assert.AreEqual(1, queue.Drain());
            CollectionAssert.AreEqual(new[] { "first", "second" }, ran);
            Assert.AreEqual(0, queue.Drain());
        }

        [Test]
        public void ResultArrivesOnlyWhenMainThreadDrains()
        {
            var queue = new MainThreadQueue();
            using (var runner = new BackgroundRunner(queue))
            {
                int mainThread = Thread.CurrentThread.ManagedThreadId;
                int workThread = mainThread;
                int doneThread = -1;
                int result = 0;

                runner.Run(_ =>
                {
                    workThread = Thread.CurrentThread.ManagedThreadId;
                    return Task.FromResult(5);
                }, value =>
                {
                    result = value;
                    doneThread = Thread.CurrentThread.ManagedThreadId;
                }, FailOnError);

                WaitFor(() => queue.Pending > 0);
                Assert.AreEqual(0, result);

                queue.Drain();
                Assert.AreEqual(5, result);
                Assert.AreEqual(mainThread, doneThread);
                Assert.AreNotEqual(mainThread, workThread);
            }
        }

        [Test]
        public void FailureArrivesAsFailure()
        {
            var queue = new MainThreadQueue();
            using (var runner = new BackgroundRunner(queue))
            {
                Exception caught = null;
                runner.Run<int>(_ => throw new InvalidOperationException("끊김"),
                    _ => Assert.Fail("완료가 왔다."), error => caught = error);

                WaitFor(() => queue.Pending > 0);
                queue.Drain();
                Assert.IsInstanceOf<InvalidOperationException>(caught);
            }
        }

        [Test]
        public void CancelPendingDropsRunningRequestButKeepsTheOneMarkedToFinish()
        {
            var queue = new MainThreadQueue();
            using (var runner = new BackgroundRunner(queue))
            {
                var release = new TaskCompletionSource<int>();
                bool callDone = false;
                bool callFailed = false;
                int kept = 0;

                runner.Run(async token =>
                {
                    int value = await release.Task.ConfigureAwait(false);
                    token.ThrowIfCancellationRequested();
                    return value;
                }, _ => callDone = true, _ => callFailed = true);
                runner.Run(async _ => await release.Task.ConfigureAwait(false), value => kept = value, FailOnError,
                    keepRunning: true);

                runner.CancelPending();
                release.SetResult(7);

                WaitFor(() => queue.Pending > 0);
                Thread.Sleep(50);
                while (queue.Drain() > 0) { }

                Assert.AreEqual(7, kept);
                Assert.IsFalse(callDone);
                Assert.IsFalse(callFailed);
            }
        }

        [Test]
        public void ResultAlreadyQueuedIsDroppedWhenCancelledBeforeDrain()
        {
            var queue = new MainThreadQueue();
            using (var runner = new BackgroundRunner(queue))
            {
                bool done = false;
                runner.Run(_ => Task.FromResult(1), _ => done = true, FailOnError);

                WaitFor(() => queue.Pending > 0);
                runner.CancelPending();
                queue.Drain();

                Assert.IsFalse(done);
            }
        }

        [Test]
        public void RequestsStartedAfterCancelStillRun()
        {
            var queue = new MainThreadQueue();
            using (var runner = new BackgroundRunner(queue))
            {
                runner.CancelPending();
                int result = 0;
                runner.Run(_ => Task.FromResult(3), value => result = value, FailOnError);

                WaitFor(() => queue.Pending > 0);
                queue.Drain();
                Assert.AreEqual(3, result);
            }
        }

        [Test]
        public void StreamDeliversChunksInOrderThenDone()
        {
            var queue = new MainThreadQueue();
            using (var runner = new BackgroundRunner(queue))
            {
                var received = new List<string>();
                runner.RunStream<string>((emit, _) =>
                {
                    emit("a");
                    emit("b");
                    emit("c");
                    return Task.CompletedTask;
                }, received.Add, () => received.Add("done"), FailOnError);

                WaitFor(() => queue.Pending >= 4);
                queue.Drain();
                CollectionAssert.AreEqual(new[] { "a", "b", "c", "done" }, received);
            }
        }

        [Test]
        public void SseParserSplitsEventsAcrossChunks()
        {
            byte[] bytes = Encoding.UTF8.GetBytes(
                ": 주석\r\nevent: delta\r\ndata: 여보세요\r\n\r\ndata: 첫 줄\ndata: 둘째 줄\n\nevent: ping\n\ndata: 끝\n\n");
            var events = new List<SseEvent>();
            var parser = new SseParser();

            // 한글 글자 가운데와 CRLF 가운데에서도 끊기도록 7바이트씩 넣는다.
            for (int i = 0; i < bytes.Length; i += 7)
            {
                parser.Push(bytes, i, Math.Min(7, bytes.Length - i), events.Add);
            }

            Assert.AreEqual(3, events.Count);
            Assert.AreEqual("delta", events[0].Name);
            Assert.AreEqual("여보세요", events[0].Data);
            Assert.AreEqual("", events[1].Name);
            Assert.AreEqual("첫 줄\n둘째 줄", events[1].Data);
            Assert.AreEqual("", events[2].Name);
            Assert.AreEqual("끝", events[2].Data);
        }
    }
}
