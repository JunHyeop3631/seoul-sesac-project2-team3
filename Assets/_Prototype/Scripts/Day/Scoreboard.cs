using System;
using System.Collections.Generic;

namespace Game.Prototype
{
    // 실적과 순위: 플레이어와 동료의 금액, 성공 횟수, 오늘 할당량.
    public class Scoreboard : IScoreboard
    {
        readonly List<Agent> agents = new List<Agent>();
        readonly IDayPlan plan;

        public IReadOnlyList<Agent> Agents => agents;
        public Agent Player { get; }
        // 날짜별 할당량(서브 1장) + 전날 동료 탈주로 오른 몫 + 오늘 대형 성공 뒤 인상분(서브 9장)
        public long Quota => plan.BaseQuota + QuotaBonus + QuotaRaised;
        public long QuotaBonus { get; }
        public long QuotaRaised { get; private set; }

        public event Action<Agent, long> Success;
        public event Action Changed;
        public event Action<Agent> AgentRemoved;

        public Scoreboard(ProtoDatabase db, long quotaBonus, IDayPlan plan)
        {
            this.plan = plan;
            QuotaBonus = quotaBonus;
            Player = new Agent { name = string.IsNullOrEmpty(db.playerName) ? "19번" : db.playerName, isPlayer = true };
            agents.Add(Player);
            if (db.coworkers != null)
                foreach (var c in db.coworkers)
                    if (!DayRecord.Removed.Contains(c.name)) agents.Add(new Agent { name = c.name, amount = c.amount });
        }

        public void RaiseQuota(long add) { QuotaRaised += add; Changed?.Invoke(); }

        internal void SetDebugScore(long amount)
        {
            Player.amount = amount;
            Changed?.Invoke();
        }

        public void AddSuccess(Agent a, long amount)
        {
            a.amount += amount;
            a.count++;
            if (a.isPlayer) DayRecord.Cut += amount / 10;   // 내 몫(서브 10장)
            Success?.Invoke(a, amount);
            Changed?.Invoke();
        }

        public void RemoveAgent(Agent a)
        {
            if (a == null || !agents.Remove(a)) return;
            if (!a.isPlayer) DayRecord.Removed.Add(a.name);
            AgentRemoved?.Invoke(a);
            Changed?.Invoke();
        }

        public int CoworkersLeft => Coworkers().Count;

        public List<Agent> Coworkers() => agents.FindAll(x => !x.isPlayer);

        public List<Agent> Ranked()
        {
            var list = new List<Agent>(agents);
            list.Sort((x, y) => y.amount.CompareTo(x.amount));
            return list;
        }
    }
}
