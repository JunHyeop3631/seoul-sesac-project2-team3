using Game.Day;
using NUnit.Framework;

namespace Game.Tests
{
    public class WorkClockTests
    {
        [Test]
        public void StartsAtNineAndDoesNotFlowBeforeBegin()
        {
            var clock = new WorkClock(ClockSpeed.Demo);
            Assert.AreEqual(540f, clock.Minutes);
            clock.Tick(100f);
            Assert.AreEqual(540f, clock.Minutes);
            Assert.IsFalse(clock.Started);
        }

        [TestCase(0.25f, 4f, 1f)]
        [TestCase(0.75f, 4f, 3f)]
        public void FlowsBySpeed(float speed, float seconds, float expectedMinutes)
        {
            var clock = new WorkClock(speed);
            clock.Begin();
            clock.Tick(seconds);
            Assert.AreEqual(540f + expectedMinutes, clock.Minutes, 1e-4f);
        }

        [Test]
        public void PausedDoesNotFlowAndResumesInPlace()
        {
            var clock = new WorkClock(ClockSpeed.Demo);
            clock.Begin();
            clock.Tick(4f);
            clock.Paused = true;
            clock.Tick(400f);
            Assert.AreEqual(541f, clock.Minutes, 1e-4f);
            clock.Paused = false;
            clock.Tick(4f);
            Assert.AreEqual(542f, clock.Minutes, 1e-4f);
        }

        [Test]
        public void StopsAtSixAndNotifiesOnce()
        {
            var clock = new WorkClock(ClockSpeed.Demo);
            int ended = 0;
            clock.DayEnded += () => ended++;
            clock.Begin();
            clock.Tick(100000f);
            Assert.AreEqual(1080f, clock.Minutes);
            Assert.IsTrue(clock.DayOver);
            Assert.AreEqual(1, ended);
            clock.Tick(100f);
            clock.EndNow();
            Assert.AreEqual(1080f, clock.Minutes);
            Assert.AreEqual(1, ended);
        }

        [Test]
        public void EndNowNotifiesOnceAndStopsTime()
        {
            var clock = new WorkClock(ClockSpeed.Demo);
            int ended = 0;
            clock.DayEnded += () => ended++;
            clock.Begin();
            clock.Tick(4f);
            clock.EndNow();
            clock.EndNow();
            clock.Tick(100f);
            Assert.AreEqual(1, ended);
            Assert.IsTrue(clock.DayOver);
            Assert.AreEqual(541f, clock.Minutes, 1e-4f);
        }

        [TestCase(540f, "오전 9:00")]
        [TestCase(545.9f, "오전 9:05")]
        [TestCase(720f, "오후 12:00")]
        [TestCase(780f, "오후 1:00")]
        [TestCase(1080f, "오후 6:00")]
        public void FormatsClockText(float minutes, string expected)
        {
            Assert.AreEqual(expected, ClockText.Format(minutes));
        }
    }
}
