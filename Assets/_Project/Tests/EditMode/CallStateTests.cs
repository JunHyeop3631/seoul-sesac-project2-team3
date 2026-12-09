using System;
using System.Collections.Generic;
using Game.Call;
using Game.Call.Events;
using Game.Call.State;
using NUnit.Framework;

namespace Game.Tests
{
    public class CallStateTests
    {
        [TestCase(40, 20, false, false, 60)]
        [TestCase(40, 20, true, false, 55)]
        [TestCase(40, 0, false, true, 55)]
        [TestCase(90, 20, false, true, 100)]
        [TestCase(2, 0, true, false, 0)]
        public void StartTrust(int persona, int bonus, bool crackdown, bool sting, int expected)
        {
            Assert.AreEqual(expected, CallStartValues.Trust(persona, bonus, crackdown, sting));
        }

        [Test]
        public void CreateUsesPersonaMood()
        {
            CallState s = CallStartValues.Create("youngsook", Difficulty.Easy, 25, 55, 20, false, false);
            Assert.AreEqual("youngsook", s.PersonaId);
            Assert.AreEqual(Difficulty.Easy, s.Difficulty);
            Assert.AreEqual(45, s.Trust);
            Assert.AreEqual(55, s.Mood);
            Assert.AreEqual(1, s.Stage);
            Assert.AreEqual(Scheme.None, s.Scheme);
            Assert.AreEqual(CallState.NoRole, s.RoleIndex);
            Assert.IsFalse(s.PlayerSpoke);
        }

        [Test]
        public void ValuesStayInRange()
        {
            var s = new CallState("p", Difficulty.Hard, 50, 50);
            s.Trust = 150;
            s.Mood = -3;
            s.Stage = 9;
            Assert.AreEqual(100, s.Trust);
            Assert.AreEqual(0, s.Mood);
            Assert.AreEqual(4, s.Stage);

            s.Stage = 0;
            Assert.AreEqual(1, s.Stage);
        }

        [TestCase(29, 40, true)]
        [TestCase(30, 40, false)]
        [TestCase(29, 39, false)]
        public void Panic(int mood, int trust, bool expected)
        {
            var s = new CallState("p", Difficulty.Normal, trust, mood);
            Assert.AreEqual(expected, s.Panicked);
        }

        [Test]
        public void CluesCountOnceAndTranscriptKeepsOrder()
        {
            var s = new CallState("p", Difficulty.Normal, 50, 50);
            Assert.IsTrue(s.UseClue("c1"));
            Assert.IsFalse(s.UseClue("c1"));
            s.AddLine(new CallLine(Speaker.Victim, "여보세요?"));
            s.AddLine(new CallLine(Speaker.Player, "서울중앙지검입니다."));

            Assert.AreEqual(1, s.UsedClues.Count);
            Assert.AreEqual(2, s.Transcript.Count);
            Assert.IsTrue(s.Transcript[1].IsPlayer);
        }

        [Test]
        public void SystemLineIsMarkedByKindNotByText()
        {
            var notice = new CallLine(Speaker.System, "상대가 가족과 연락하기 전에 끝내야 함. 약 80초");
            Assert.IsTrue(notice.IsSystem);
            Assert.AreEqual("[상대가 가족과 연락하기 전에 끝내야 함. 약 80초]", notice.Display);
            Assert.AreEqual("[네?]", new CallLine(Speaker.Victim, "[네?]").Display);
            Assert.IsFalse(new CallLine(Speaker.Victim, "[네?]").IsSystem);
        }

        [Test]
        public void SchemeIdsRoundTrip()
        {
            foreach (Scheme scheme in Enum.GetValues(typeof(Scheme)))
            {
                if (scheme == Scheme.None) continue;
                Assert.AreEqual(scheme, SchemeIds.Parse(SchemeIds.Of(scheme)));
            }
            Assert.AreEqual(Scheme.Kidnap, SchemeIds.Parse(" Kidnap "));
            Assert.AreEqual(Scheme.None, SchemeIds.Parse("romance"));
            Assert.AreEqual(Scheme.None, SchemeIds.Parse(null));
        }

        [Test]
        public void EveryHangUpReasonHasItsOwnText()
        {
            var texts = new HashSet<string>();
            foreach (HangUpReason reason in Enum.GetValues(typeof(HangUpReason)))
            {
                Assert.IsTrue(texts.Add(HangUpText.For(reason)));
            }
            Assert.AreEqual(8, texts.Count);
            Assert.AreEqual("상대가 끊음", HangUpText.For(HangUpReason.VictimHungUp));
        }

        [Test]
        public void HubForwardsEventsAndSkipsIdle()
        {
            var hub = new CallEventHub();
            ICallEvents events = hub;
            ICallEventSink sink = hub;
            var phases = new List<CallPhase>();
            HangUpReason? reason = null;
            string code = null;
            long amount = 0;
            events.PhaseChanged += phases.Add;
            events.HungUp += r => reason = r;
            events.TransferPromised += (c, a) => { code = c; amount = a; };

            sink.RaisePhase(CallPhase.Idle);
            sink.RaisePhase(CallPhase.Ringing);
            sink.RaisePhase(CallPhase.Ended);
            sink.RaiseHungUp(HangUpReason.VictimHungUp);
            sink.RaiseTransferPromised("4821", 32_000_000);

            CollectionAssert.AreEqual(new[] { CallPhase.Ringing, CallPhase.Ended }, phases);
            Assert.AreEqual(HangUpReason.VictimHungUp, reason);
            Assert.AreEqual("4821", code);
            Assert.AreEqual(32_000_000, amount);
        }

        [Test]
        public void ListenerCanTakeOnlyTheGroupItNeeds()
        {
            var hub = new CallEventHub();
            ICallMoneyEvents money = hub;
            ICallStateEvents state = hub;
            ICallTalkEvents talk = hub;
            ICallFlowEvents flow = hub;
            var heard = new List<string>();
            money.DialPressed += key => heard.Add("dial " + key);
            state.StateChanged += (trust, mood) => heard.Add("state " + trust + " " + mood);
            state.StageChanged += stage => heard.Add("stage " + stage);
            state.SchemeChanged += scheme => heard.Add("scheme " + scheme);
            talk.LineSpoken += line => heard.Add("line " + line.Text);
            talk.InfoConfirmed += info => heard.Add("info " + info);
            flow.HoldChanged += started => heard.Add("hold " + started);
            flow.AwaitingReply += () => heard.Add("waiting");

            hub.RaiseDial('7');
            hub.RaiseState(40, 55);
            hub.RaiseStage(2);
            hub.RaiseScheme(Scheme.Loan);
            hub.RaiseLine(new CallLine(Speaker.Player, "안녕하세요"));
            hub.RaiseInfoConfirmed("주민번호 앞자리");
            hub.RaiseHold(true);
            hub.RaiseAwaitingReply();

            CollectionAssert.AreEqual(new[]
            {
                "dial 7", "state 40 55", "stage 2", "scheme Loan", "line 안녕하세요", "info 주민번호 앞자리", "hold True", "waiting",
            }, heard);
        }

        [Test]
        public void RaisingWithNoListenerDoesNothing()
        {
            var hub = new CallEventHub();
            Assert.DoesNotThrow(() =>
            {
                hub.RaisePhase(CallPhase.Talking);
                hub.RaiseHungUp(HangUpReason.Blackout);
                hub.RaiseDial('1');
            });
        }
    }
}
