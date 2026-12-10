using System;
using System.Collections.Generic;

namespace Game.Prototype
{
    // 대포통장(서브 4장).
    public interface IMuleAccount
    {
        bool Active { get; }
        float LingerMinutes { get; }
        IReadOnlyList<MuleEntry> Entries { get; }
        long Waiting { get; }
        event Action Changed;
        // 통장에 새 돈이 들어옴
        event Action Deposited;
        void Deposit(string from, string victimId, long amount, float reportChance, string aftermath);
        bool Move(MuleEntry e);
        // 퇴근: 옮기지 않은 돈은 밤사이 지급정지로 묶인다. 묶인 금액을 돌려준다
        long FreezeLeftovers();
    }
}
