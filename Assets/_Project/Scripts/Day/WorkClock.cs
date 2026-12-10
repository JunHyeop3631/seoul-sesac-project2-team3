using System;
using System.Collections.Generic;

namespace Game.Day
{
    /// <summary>
    /// 실제 1초에 흐르는 게임 분. 시계는 설정도 게임 데이터도 모른다.
    /// 값은 기획자가 게임 데이터(H1)의 근무 시간 선택지에 적는다.
    /// 게임을 시작할 때 설정(A22)에서 고른 선택지의 값을 시계에 넣는다.
    /// </summary>
    public static class ClockSpeed
    {
        /// <summary>기본값. 하루(9시간)가 12분. 게임 데이터에 근무 시간 선택지가 없을 때 쓴다.</summary>
        public const float Default = 0.75f;

        /// <summary>이 속도로 하루(9:00~18:00)가 실제로 몇 분 걸리는지. 0.75면 12, 0.25면 36.</summary>
        public static float RealMinutesPerDay(float minutesPerSecond)
        {
            if (!(minutesPerSecond > 0f)) throw new ArgumentOutOfRangeException(nameof(minutesPerSecond));
            return (WorkClock.EndMinutes - WorkClock.StartMinutes) / minutesPerSecond / 60f;
        }
    }

    /// <summary>게임 분을 "오전 9:05" 형식의 글자로 바꾼다. 글자만 필요한 쪽은 시계 없이 이것만 쓴다.</summary>
    public static class ClockText
    {
        public static string Format(float minutes)
        {
            int total = Math.Max(0, (int)Math.Floor(minutes));
            int hour24 = total / 60 % 24;
            int minute = total % 60;
            int hour12 = hour24 % 12 == 0 ? 12 : hour24 % 12;
            return (hour24 < 12 ? "오전 " : "오후 ") + hour12 + ":" + minute.ToString("00");
        }
    }

    /// <summary>
    /// A1 근무 시계. 9:00에 시작해 18:00에 멈추고 하루 종료를 한 번만 알린다.
    /// 멈춤은 멈추는 쪽이 <see cref="Pause"/>로 걸고, 받은 것을 Dispose해서 푼다.
    /// 여러 곳이 함께 걸 수 있고, 모두 풀려야 다시 흐른다. 시계는 누가 걸었는지 모른다.
    /// </summary>
    public sealed class WorkClock
    {
        public const float StartMinutes = 9 * 60;
        public const float EndMinutes = 18 * 60;

        readonly float minutesPerSecond;
        readonly HashSet<Hold> holds = new HashSet<Hold>();

        public WorkClock(float minutesPerSecond)
        {
            if (!(minutesPerSecond > 0f)) throw new ArgumentOutOfRangeException(nameof(minutesPerSecond));
            this.minutesPerSecond = minutesPerSecond;
        }

        /// <summary>하루 종료. 18:00에 닿거나 <see cref="EndNow"/>가 불리면 하루에 한 번만 나간다.</summary>
        public event Action DayEnded;

        /// <summary>자정부터 센 게임 분. 9:00은 540, 18:00은 1080.</summary>
        public float Minutes { get; private set; } = StartMinutes;

        public bool DayOver { get; private set; }

        public bool Paused => holds.Count > 0;

        public string ClockText => global::Game.Day.ClockText.Format(Minutes);

        /// <summary>멈춤을 건다. 돌려받은 것을 Dispose하면 그 멈춤만 풀린다.</summary>
        public IDisposable Pause()
        {
            var hold = new Hold(this);
            holds.Add(hold);
            return hold;
        }

        /// <summary>실제로 흐른 초를 넣는다. 멈춰 있거나 하루가 끝났으면 흐르지 않는다.</summary>
        public void Tick(float realSeconds)
        {
            if (DayOver || Paused || !(realSeconds > 0f)) return;

            Minutes += realSeconds * minutesPerSecond;
            if (Minutes < EndMinutes) return;

            Minutes = EndMinutes;
            End();
        }

        /// <summary>지금 하루를 끝낸다. 시각은 그대로 두고 알림만 낸다. 이미 끝났으면 아무 일도 없다.</summary>
        public void EndNow()
        {
            if (!DayOver) End();
        }

        void End()
        {
            DayOver = true;
            DayEnded?.Invoke();
        }

        sealed class Hold : IDisposable
        {
            WorkClock clock;

            public Hold(WorkClock clock) => this.clock = clock;

            public void Dispose()
            {
                if (clock == null) return;
                clock.holds.Remove(this);
                clock = null;
            }
        }
    }
}
