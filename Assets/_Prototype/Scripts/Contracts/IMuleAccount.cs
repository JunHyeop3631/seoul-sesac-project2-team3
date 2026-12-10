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
        void Deposit(string from, string victimId, long amount, float reportChance, string aftermath);
        bool Move(MuleEntry e);
    }
}
