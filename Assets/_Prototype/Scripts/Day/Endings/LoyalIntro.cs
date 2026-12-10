using System.Collections;
using UnityEngine;

namespace Game.Prototype
{
    // 충성 엔딩(5일차 선택): 알림 소리가 한 번 난다.
    public class LoyalIntro : IEndingIntro
    {
        public string Id => EndingId.Loyal;
        public bool RestartsAtDayOne => false;

        public IEnumerator Play()
        {
            ProtoSfx.Play("notify", 0.6f);
            yield return new WaitForSeconds(1f);
        }
    }
}
