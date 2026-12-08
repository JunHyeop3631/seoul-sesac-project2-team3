using System;

namespace Game.Day
{
    /// <summary>
    /// A1. 근무 시계. 게임 속 시각을 흐르게 하고 퇴근 시각을 알린다.
    /// 흐른 실제 시간은 밖에서 넣어 준다(Tick). 시작은 밖에서 알린다(Begin):
    /// 인트로(A0)가 있는 날에는 인트로가 끝났을 때, 없는 날에는 근무가 시작될 때 부른다.
    /// </summary>
    public sealed class WorkClock
    {
        public const float StartMinutes = 9 * 60;
        public const float EndMinutes = 18 * 60;

        readonly float minutesPerSecond;

        public WorkClock(float minutesPerSecond)
        {
            if (minutesPerSecond <= 0f || float.IsNaN(minutesPerSecond) || float.IsInfinity(minutesPerSecond))
                throw new ArgumentOutOfRangeException(nameof(minutesPerSecond), "실제 1초당 게임 분은 0보다 커야 한다.");
            this.minutesPerSecond = minutesPerSecond;
            Minutes = StartMinutes;
        }

        /// <summary>하루가 끝났다(18:00에 닿았거나 지금 끝내기를 요청받음). 한 번만 나간다.</summary>
        public event Action DayEnded;

        /// <summary>지금 게임 시각(자정부터 센 분).</summary>
        public float Minutes { get; private set; }

        public bool Started { get; private set; }
        public bool DayOver { get; private set; }

        /// <summary>켜져 있으면 시간을 넣어도 흐르지 않는다.</summary>
        public bool Paused { get; set; }

        /// <summary>"오전 9:05" 형식의 지금 시각.</summary>
        public string Text => ClockText.Format(Minutes);

        /// <summary>시계가 흐르기 시작한다.</summary>
        public void Begin()
        {
            Started = true;
        }

        /// <summary>실제로 지난 초를 넣는다.</summary>
        public void Tick(float realSeconds)
        {
            if (!Started || Paused || DayOver) return;
            if (realSeconds <= 0f || float.IsNaN(realSeconds)) return;

            Minutes += realSeconds * minutesPerSecond;
            if (Minutes >= EndMinutes)
            {
                Minutes = EndMinutes;
                EndNow();
            }
        }

        /// <summary>외부에서 하루를 바로 끝낸다(조기 퇴근 등). 이미 끝났으면 아무 일도 없다.</summary>
        public void EndNow()
        {
            if (DayOver) return;
            DayOver = true;
            DayEnded?.Invoke();
        }
    }
}
