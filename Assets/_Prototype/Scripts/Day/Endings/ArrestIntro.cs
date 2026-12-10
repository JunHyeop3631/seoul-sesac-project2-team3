using System.Collections;
using UnityEngine;

namespace Game.Prototype
{
    // 검거 엔딩(위험도 100): TV 속보가 뜨고 시선이 TV로 가며, 문 소리와 발소리가 난다.
    public class ArrestIntro : IEndingIntro
    {
        readonly IScoreboard scores;
        readonly ITvBoard tv;
        readonly IDeskCamera view;

        public ArrestIntro(IScoreboard scores, ITvBoard tv, IDeskCamera view)
        {
            this.scores = scores;
            this.tv = tv;
            this.view = view;
        }

        public string Id => EndingId.Arrest;
        public bool RestartsAtDayOne => false;

        public IEnumerator Play()
        {
            tv?.Breaking($"[속보] 보이스피싱 콜센터 급습... 상담원 '{scores.Player.name}' 등 현장 검거");
            view?.LookAtTv();
            ProtoSfx.Play("door_heavy", 1f);
            yield return new WaitForSeconds(1.2f);
            for (int i = 0; i < 3; i++) { ProtoSfx.Play("footsteps_hard_floor", 0.9f); yield return new WaitForSeconds(0.7f); }
            yield return new WaitForSeconds(2.5f);
        }
    }
}
