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
            var s = CallStartValues.Create("youngsook", Difficulty.Easy, 40, 55, 20, false, false);
            Assert.AreEqual("youngsook", s.PersonaId);
            Assert.AreEqual(60, s.Trust);
            Assert.AreEqual(55, s.Mood);
            Assert.AreEqual(1, s.Stage);
            Assert.AreEqual(Scheme.None, s.Scheme);
        }

        [Test]
        public void ValuesStayInRange()
        {
            var s = new CallState("p", Difficulty.Hard, 50, 50);
            s.Trust = 150; s.Mood = -3; s.Stage = 9;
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
            s.AddLine(new CallLine(false, "여보세요?"));
            s.AddLine(new CallLine(true, "서울중앙지검입니다."));
            Assert.AreEqual(1, s.UsedClues.Count);
            Assert.AreEqual(2, s.Transcript.Count);
            Assert.IsTrue(s.Transcript[1].IsPlayer);
        }

        [Test]
        public void HubForwardsEventsAndSkipsIdle()
        {
            var hub = new CallEventHub();
            ICallEvents events = hub;
            ICallEventSink sink = hub;
            int phases = 0; HangUpReason? reason = null; string code = null; long amount = 0;
            events.PhaseChanged += _ => phases++;
            events.HungUp += r => reason = r;
            events.TransferPromised += (c, a) => { code = c; amount = a; };

            sink.RaisePhase(CallPhase.Idle);
            sink.RaisePhase(CallPhase.Ringing);
            sink.RaisePhase(CallPhase.Ended);
            sink.RaiseHungUp(HangUpReason.VictimHungUp);
            sink.RaiseTransferPromised("4821", 30_000_000);

            Assert.AreEqual(2, phases);
            Assert.AreEqual(HangUpReason.VictimHungUp, reason);
            Assert.AreEqual("4821", code);
            Assert.AreEqual(30_000_000, amount);
        }
    }
}
