using System;
using Game.Day;
using NUnit.Framework;

namespace Game.Tests
{
    public class WorkClockTests
    {
        // 계산하기 쉬운 속도. 4초에 게임 1분.
        const float Speed = 0.25f;

        [Test]
        public void StartsAtNine()
        {
            var clock = new WorkClock(Speed);
            Assert.AreEqual(540f, clock.Minutes);
            Assert.AreEqual("오전 9:00", clock.ClockText);
            Assert.IsFalse(clock.DayOver);
            Assert.IsFalse(clock.Paused);
        }

        [TestCase(0.25f, 4f, 1f)]
        [TestCase(ClockSpeed.Default, 4f, 3f)]
        [TestCase(1.5f, 4f, 6f)]
        public void FlowsBySpeed(float speed, float seconds, float expectedMinutes)
        {
            var clock = new WorkClock(speed);
            clock.Tick(seconds);
            Assert.AreEqual(540f + expectedMinutes, clock.Minutes, 1e-4f);
        }

        [Test]
        public void RejectsSpeedThatDoesNotFlow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WorkClock(0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WorkClock(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClockSpeed.RealMinutesPerDay(0f));
        }

        [Test]
        public void DefaultSpeedMakesTheDayTwelveRealMinutes()
        {
            Assert.AreEqual(0.75f, ClockSpeed.Default);
            Assert.AreEqual(12f, ClockSpeed.RealMinutesPerDay(ClockSpeed.Default), 1e-4f);
            Assert.AreEqual(36f, ClockSpeed.RealMinutesPerDay(0.25f), 1e-4f);
        }

        [Test]
        public void PausedDoesNotFlowAndResumesInPlace()
        {
            var clock = new WorkClock(Speed);
            clock.Tick(4f);
            IDisposable hold = clock.Pause();
            clock.Tick(400f);
            Assert.IsTrue(clock.Paused);
            Assert.AreEqual(541f, clock.Minutes, 1e-4f);

            hold.Dispose();
            clock.Tick(4f);
            Assert.IsFalse(clock.Paused);
            Assert.AreEqual(542f, clock.Minutes, 1e-4f);
        }

        [Test]
        public void StaysPausedUntilEveryHoldIsReleased()
        {
            var clock = new WorkClock(Speed);
            IDisposable menu = clock.Pause();
            IDisposable blackout = clock.Pause();

            menu.Dispose();
            menu.Dispose(); // 같은 멈춤을 두 번 풀어도 남의 멈춤은 풀리지 않는다.
            clock.Tick(4f);
            Assert.IsTrue(clock.Paused);
            Assert.AreEqual(540f, clock.Minutes);

            blackout.Dispose();
            clock.Tick(4f);
            Assert.AreEqual(541f, clock.Minutes, 1e-4f);
        }

        [Test]
        public void StopsAtSixAndNotifiesOnce()
        {
            var clock = new WorkClock(Speed);
            int ended = 0;
            clock.DayEnded += () => ended++;

            clock.Tick(100000f);
            Assert.AreEqual(1080f, clock.Minutes);
            Assert.AreEqual("오후 6:00", clock.ClockText);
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
            var clock = new WorkClock(Speed);
            int ended = 0;
            clock.DayEnded += () => ended++;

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
