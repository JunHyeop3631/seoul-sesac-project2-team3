using System.Collections;
using UnityEngine;

namespace Game.Prototype
{
    // TV 대형 성공(서브 8장): 동료가 크게 한 건 하면 실장님이 "다들 봤지?" 하며 할당량을 올린다. 하루 한 번.
    public class BigSuccessRaise : OfficeEvent
    {
        readonly MonoBehaviour runner;
        readonly IScoreboard scores;
        readonly IBossVoice boss;
        readonly ITvBoard tv;
        bool quotaRaisedToday;

        public BigSuccessRaise(MonoBehaviour runner, IScoreboard scores, IBossVoice boss, ITvBoard tv)
        {
            this.runner = runner;
            this.scores = scores;
            this.boss = boss;
            this.tv = tv;
        }

        public override void Begin() => scores.Success += OnSuccess;

        public override void End() => scores.Success -= OnSuccess;

        void OnSuccess(Agent a, long amount)
        {
            if (a.isPlayer || amount < 30_000_000 || DayRecord.Day < 2 || quotaRaisedToday) return;
            quotaRaisedToday = true;
            runner.StartCoroutine(RaiseLater());
        }

        IEnumerator RaiseLater()
        {
            yield return new WaitForSeconds(4f);
            scores.RaiseQuota(5_000_000);
            boss?.PostLine(b => b.quotaUp);
            tv?.Notice("공지", "금일 할당량 500만 원 인상");
        }
    }
}
