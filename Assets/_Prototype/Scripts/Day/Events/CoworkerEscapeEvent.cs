using UnityEngine;

namespace Game.Prototype
{
    // 동료 탈주(서브 9장): 동료 하나가 사라지고 다음 날 할당량이 오른다.
    public class CoworkerEscapeEvent : OfficeEvent
    {
        readonly IWorkClock clock;
        readonly IDayPlan plan;
        readonly IScoreboard scores;
        readonly ICoworkerSeats seats;
        readonly OfficeBroadcast broadcast;
        float escapeAt = -1f;   // 탈주 시각(게임 분). 없으면 -1

        public CoworkerEscapeEvent(IWorkClock clock, IDayPlan plan, IScoreboard scores, ICoworkerSeats seats, OfficeBroadcast broadcast)
        {
            this.clock = clock;
            this.plan = plan;
            this.scores = scores;
            this.seats = seats;
            this.broadcast = broadcast;
        }

        public override void Begin()
        {
            if (plan.HasEvent("escape")) escapeAt = Random.Range(12 * 60f, 15 * 60f);
        }

        public override void Tick()
        {
            if (escapeAt > 0f && clock.Minutes >= escapeAt)
            {
                escapeAt = -1f;
                TryStart();
            }
        }

        internal bool TryStart()
        {
            var pool = scores.Coworkers();
            if (pool.Count < 3) return false;
            escapeAt = -1f;
            var ranked = scores.Ranked();
            ranked.RemoveAll(a => a.isPlayer);
            var gone = ranked[Random.Range(0, ranked.Count - 1)];   // 꼴찌는 남겨 둔다(정리 대상)
            seats.HideSeat(gone.name);
            scores.RemoveAgent(gone);
            DayRecord.QuotaBonusTomorrow += plan.BaseQuota / 10;
            broadcast.Broadcast($"{gone.name} 자리 비었음. 찾는 중. 다들 자리 지킬 것.");
            ProtoSfx.Play("door_heavy", 0.6f);
            Watch.Log($"동료 {gone.name} 이탈");
            return true;
        }
    }
}
