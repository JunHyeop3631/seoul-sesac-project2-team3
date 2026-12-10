using System.Collections;
using UnityEngine;

namespace Game.Prototype
{
    // 내부고발 엔딩(5일차 선택): 알림 소리가 한 번 난다.
    public class WhistleIntro : IEndingIntro
    {
        public string Id => EndingId.Whistle;
        public bool RestartsAtDayOne => false;

        public IEnumerator Play()
        {
            ProtoSfx.Play("notify", 0.8f);
            yield return new WaitForSeconds(1.5f);
        }
    }
}
