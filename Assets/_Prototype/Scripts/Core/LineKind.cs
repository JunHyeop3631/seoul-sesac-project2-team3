using System;

namespace Game.Prototype
{
    [Flags]
    public enum LineKind
    {
        None = 0,
        Name = 1,
        Authority = 2,
        Threat = 4,
        Loan = 8,
        AskInfo = 16,
        Money = 32,
        Reassure = 64,
        Rude = 128,
        Family = 256,     // 가족 호칭으로 자기를 밝힘(가족 사칭)
    }
}
