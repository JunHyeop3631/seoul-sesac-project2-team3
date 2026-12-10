using System;

namespace Game.Prototype
{
    // 근무 시계. 읽는 쪽과 멈추는 쪽이 보는 조각.
    public interface IWorkClock
    {
        float StartMinutes { get; }
        float Minutes { get; }
        bool DayOver { get; }
        // 정전 같은 이벤트 동안 동료 실적과 근무 시계를 잠깐 멈춘다
        bool Paused { get; set; }
        string ClockText { get; }
        // 18시가 됨. 진행 중인 통화는 마저 끝냄
        event Action DayEnded;
        void SkipTo(float minutes);
        void EndDayNow();
    }
}
