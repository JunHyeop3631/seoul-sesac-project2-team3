using System.Collections;
using UnityEngine;

namespace Game.Prototype
{
    // 처리 엔딩(미달 경고 2회, 순찰 적발 3회): 발소리가 커지고 화면이 흔들리며, 의자 소리와 문 소리가 난다. 끝나면 1일차부터 다시 한다.
    public class DisposalIntro : IEndingIntro
    {
        readonly IDeskCamera view;

        public DisposalIntro(IDeskCamera view)
        {
            this.view = view;
        }

        public string Id => EndingId.Disposal;
        public bool RestartsAtDayOne => true;

        public IEnumerator Play()
        {
            for (int i = 0; i < 3; i++) { ProtoSfx.Play("footsteps_hard_floor", 0.5f + i * 0.2f); yield return new WaitForSeconds(0.9f); }
            view?.Kick(0.6f);
            ProtoSfx.Play("chair_creak", 1f);
            yield return new WaitForSeconds(1.2f);
            ProtoSfx.Play("door_heavy", 0.8f);
            yield return new WaitForSeconds(1f);
        }
    }
}
