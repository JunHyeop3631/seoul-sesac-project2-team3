using System;

namespace Game.Prototype
{
    // 실장님에게 말을 시키는 쪽.
    public interface IBossVoice
    {
        void PostLine(Func<BossLines, string[]> pick);
        // 최하위 처분 직전
        void Cull();
        // 퇴근 평가
        void DayEnd(bool met, int warnings);
    }
}
