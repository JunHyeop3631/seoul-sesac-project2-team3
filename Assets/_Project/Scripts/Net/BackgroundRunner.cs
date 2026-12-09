using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace Game.Net
{
    /// <summary>메인 스레드에서 실행할 일을 맡긴다.</summary>
    public interface IMainThread
    {
        void Post(Action action);
    }

    /// <summary>
    /// 어느 스레드에서든 일을 담고, 메인 스레드가 <see cref="Drain"/>으로 꺼내 실행한다.
    /// </summary>
    public sealed class MainThreadQueue : IMainThread
    {
        readonly ConcurrentQueue<Action> queue = new ConcurrentQueue<Action>();

        public int Pending => queue.Count;

        public void Post(Action action)
        {
            if (action != null) queue.Enqueue(action);
        }

        /// <summary>
        /// 지금 담겨 있는 일만 실행한다. 실행 중에 새로 담긴 일은 다음 차례로 넘긴다.
        /// 실행한 수를 돌려준다.
        /// </summary>
        public int Drain()
        {
            int limit = queue.Count;
            int done = 0;
            while (done < limit && queue.TryDequeue(out Action action))
            {
                done++;
                action();
            }
            return done;
        }
    }

    /// <summary>
    /// C7 백그라운드 통신. 요청은 백그라운드에서 돌고, 결과는 메인 스레드에서 받는다.
    /// <see cref="CancelPending"/>을 부르면 진행 중인 요청을 취소한다.
    /// 끝까지 돌려야 하는 요청(다음 통화에서 다시 쓸 것)은 keepRunning으로 맡긴다.
    /// 취소된 요청은 완료·실패·조각 중 어느 것도 부르지 않는다.
    /// </summary>
    public sealed class BackgroundRunner : IDisposable
    {
        readonly IMainThread mainThread;
        readonly object gate = new object();
        readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        CancellationTokenSource pending = new CancellationTokenSource();

        public BackgroundRunner(IMainThread mainThread)
        {
            this.mainThread = mainThread ?? throw new ArgumentNullException(nameof(mainThread));
        }

        /// <summary>결과가 하나인 요청.</summary>
        public void Run<T>(Func<CancellationToken, Task<T>> work, Action<T> onDone, Action<Exception> onFailed,
            bool keepRunning = false)
        {
            if (work == null) throw new ArgumentNullException(nameof(work));
            if (onDone == null) throw new ArgumentNullException(nameof(onDone));
            if (onFailed == null) throw new ArgumentNullException(nameof(onFailed));

            CancellationToken token = TokenFor(keepRunning);
            Task.Run(async () =>
            {
                try
                {
                    T result = await work(token).ConfigureAwait(false);
                    PostUnlessCancelled(token, () => onDone(result));
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                }
                catch (Exception error)
                {
                    PostUnlessCancelled(token, () => onFailed(error));
                }
            });
        }

        /// <summary>
        /// 받는 대로 조각을 넘기는 요청(스트리밍 응답). work는 조각이 올 때마다 emit을 부른다.
        /// 조각은 보낸 순서대로 메인 스레드에 도착하고, onDone은 마지막 조각 뒤에 불린다.
        /// </summary>
        public void RunStream<TChunk>(Func<Action<TChunk>, CancellationToken, Task> work, Action<TChunk> onChunk,
            Action onDone, Action<Exception> onFailed, bool keepRunning = false)
        {
            if (work == null) throw new ArgumentNullException(nameof(work));
            if (onChunk == null) throw new ArgumentNullException(nameof(onChunk));
            if (onDone == null) throw new ArgumentNullException(nameof(onDone));
            if (onFailed == null) throw new ArgumentNullException(nameof(onFailed));

            CancellationToken token = TokenFor(keepRunning);
            Task.Run(async () =>
            {
                try
                {
                    await work(chunk => PostUnlessCancelled(token, () => onChunk(chunk)), token).ConfigureAwait(false);
                    PostUnlessCancelled(token, onDone);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                }
                catch (Exception error)
                {
                    PostUnlessCancelled(token, () => onFailed(error));
                }
            });
        }

        /// <summary>진행 중인 요청을 취소한다. keepRunning으로 맡긴 요청은 그대로 돈다.</summary>
        public void CancelPending()
        {
            CancellationTokenSource old;
            lock (gate)
            {
                old = pending;
                pending = new CancellationTokenSource();
            }
            old.Cancel();
        }

        /// <summary>모든 요청을 취소한다. keepRunning으로 맡긴 요청도 취소된다.</summary>
        public void Dispose()
        {
            CancelPending();
            lifetime.Cancel();
        }

        CancellationToken TokenFor(bool keepRunning)
        {
            if (keepRunning) return lifetime.Token;
            lock (gate) return pending.Token;
        }

        // 결과가 큐에 들어간 뒤에 취소될 수도 있어서, 꺼내 실행하는 때에 한 번 더 본다.
        void PostUnlessCancelled(CancellationToken token, Action action)
        {
            if (token.IsCancellationRequested) return;
            mainThread.Post(() =>
            {
                if (!token.IsCancellationRequested) action();
            });
        }
    }
}
