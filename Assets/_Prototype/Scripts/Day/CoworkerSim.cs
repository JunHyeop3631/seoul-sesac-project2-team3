using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Prototype
{
    // 동료 실적: 정해진 간격마다 동료 한 명이 한 건을 올린다.
    public class CoworkerSim : ICoworkerSim
    {
        readonly IScoreboard scores;
        readonly Vector2 interval;
        float next;

        public bool Active { get; set; }

        public CoworkerSim(IScoreboard scores, Vector2 interval, bool active)
        {
            this.scores = scores;
            this.interval = interval;
            Active = active;
            next = Random.Range(interval.x * 0.4f, interval.y * 0.5f);
            // 동료가 한 명도 남지 않으면 멈춘다. 순위표를 듣는 다른 쪽보다 먼저 반영되도록 여기서 가장 먼저 건다
            scores.AgentRemoved += _ => { if (scores.CoworkersLeft == 0) Active = false; };
        }

        public void Tick(float deltaTime)
        {
            if (!Active) return;
            next -= deltaTime;
            if (next <= 0f)
            {
                next = Random.Range(interval.x, interval.y);
                CoworkerSuccess();
            }
        }

        public void CoworkerSuccess(long amount = 0)
        {
            var pool = scores.Coworkers();
            if (pool.Count == 0) return;
            var a = pool[Random.Range(0, pool.Count)];
            if (amount <= 0)
            {
                long[] amounts = { 3_000_000, 4_500_000, 8_000_000, 12_000_000, 18_000_000, 32_000_000 };
                amount = amounts[Random.Range(0, amounts.Length)];
            }
            scores.AddSuccess(a, amount);
        }
    }
}
