using System;

namespace Game.Prototype
{
    // 실장님에게 말을 시키는 쪽.
    public interface IBossVoice
    {
        void PostLine(Func<BossLines, string[]> pick);
    }
}
