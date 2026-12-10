using System.Collections;
using UnityEngine;

namespace Game.Prototype
{
    // 탈출 엔딩(5일차 선택): 의자 소리와 발소리가 난다.
    public class EscapeIntro : IEndingIntro
    {
        public string Id => EndingId.Escape;
        public bool RestartsAtDayOne => false;

        public IEnumerator Play()
        {
            ProtoSfx.Play("chair_creak", 0.8f);
            yield return new WaitForSeconds(0.8f);
            ProtoSfx.Play("footsteps_hard_floor", 0.6f);
            yield return new WaitForSeconds(1.2f);
        }
    }
}
