using UnityEngine;

namespace Game.Prototype
{
    // 통화가 시작될 때의 상태: 난이도와 시작 신뢰도.
    public static class OpeningRules
    {
        // 난이도는 보통으로 고정한다(날짜나 성공 횟수와 상관없음)
        public static int Tier(IScoreboard scores) => Difficulty.Current;

        public static CallState Answered(Persona p, int tier, bool crackdown)
        {
            float start = Difficulty.StartTrust(tier, p.startTrust);
            if (crackdown) start -= 5f;            // 단속 기사가 뜬 날은 다들 의심이 많음(서브 9장)
            if (p.decoy) start += 15f;                       // 역함정: 지나치게 잘 믿어 줌
            return new CallState { Persona = p, Tier = tier, Trust = Mathf.Clamp(start, 0f, 100f), Mood = p.startMood };
        }

        // 목소리를 알아보고 끊으려고 받은 통화
        public static CallState Recognized(Persona p, int tier) => new CallState { Persona = p, Tier = tier, Trust = 0f, Mood = p.startMood };
    }
}
