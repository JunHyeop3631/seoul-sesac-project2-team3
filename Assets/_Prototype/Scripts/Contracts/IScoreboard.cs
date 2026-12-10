using System;
using System.Collections.Generic;

namespace Game.Prototype
{
    // 실적, 순위, 할당량.
    public interface IScoreboard
    {
        IReadOnlyList<Agent> Agents { get; }
        Agent Player { get; }
        long Quota { get; }
        long QuotaBonus { get; }
        int CoworkersLeft { get; }
        // 성공 1건. TV, 실장님, 사운드가 듣는다.
        event Action<Agent, long> Success;
        // 최하위 처분으로 순위표에서 빠짐
        event Action<Agent> AgentRemoved;
        void RaiseQuota(long add);
        void AddSuccess(Agent a, long amount);
        void RemoveAgent(Agent a);
        List<Agent> Coworkers();
        List<Agent> Ranked();
    }
}
