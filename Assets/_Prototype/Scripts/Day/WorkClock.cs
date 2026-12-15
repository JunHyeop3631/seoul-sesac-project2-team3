using System;
using UnityEngine;

namespace Game.Prototype
{
    // 근무 시계: 시작 시각에서 흘러 퇴근 시각이 되면 하루가 끝났다고 알린다.
    public class WorkClock : IWorkClock
    {
        readonly float endMinutes;
        readonly float minutesPerSecond;
        readonly ICoworkerSim coworkers;

        public float StartMinutes { get; }
        public float Minutes { get; private set; }
        public bool DayOver { get; private set; }
        public bool Paused { get; set; }
        public event Action DayEnded;

        public WorkClock(float startMinutes, float endMinutes, float minutesPerSecond, bool paused, ICoworkerSim coworkers)
        {
            StartMinutes = startMinutes;
            Minutes = startMinutes;
            this.endMinutes = endMinutes;
            this.minutesPerSecond = minutesPerSecond;
            Paused = paused;
            this.coworkers = coworkers;
        }

        // 개발용: 퇴근 직전으로 시계를 옮긴다(DayCycle 의 F9)
        public void SkipTo(float minutes)
        {
            if (!DayOver) Minutes = Mathf.Max(Minutes, minutes);
        }

        internal void SetDebugTime(float minutes)
        {
            if (!DayOver) Minutes = Mathf.Clamp(minutes, 0f, endMinutes);
        }

        // 한 프레임만큼 간다. 시계가 계속 가고 있으면 true
        public bool Tick(float deltaTime)
        {
            if (DayOver || Paused) return false;
            Minutes += deltaTime * minutesPerSecond;
            if (Minutes >= endMinutes)
            {
                Minutes = endMinutes;
                EndDayNow();
                return false;
            }
            return true;
        }

        // 18시가 되거나, 할당량을 채운 뒤 플레이어가 먼저 퇴근할 때
        public void EndDayNow()
        {
            if (DayOver) return;
            DayOver = true;
            coworkers.Active = false;
            DayEnded?.Invoke();
        }

        public string ClockText
        {
            get
            {
                int m = Mathf.FloorToInt(Minutes);
                int h = (m / 60) % 24, mm = m % 60;
                string ampm = h < 12 ? "오전" : "오후";
                int h12 = h % 12 == 0 ? 12 : h % 12;
                return $"{ampm} {h12}:{mm:00}";
            }
        }
    }
}
