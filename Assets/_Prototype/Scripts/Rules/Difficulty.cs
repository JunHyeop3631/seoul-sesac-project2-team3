namespace Game.Prototype
{
    // 통화 난이도. 지금은 보통으로 고정한다(Current). 쉬움과 어려움 값은 튜닝용으로 남겨 둔다.
    public static class Difficulty
    {
        public const int Easy = 0, Normal = 1, Hard = 2;
        public static readonly string[] Names = { "쉬움", "보통", "어려움" };
        public const int Current = Normal;

        static readonly float[] StartBonus = { 20f, 10f, 0f };   // 시작 신뢰도 보너스
        static readonly float[] GainMul = { 1.8f, 1.35f, 1f };   // 오르는 폭 배수
        static readonly float[] LossMul = { 0.5f, 0.75f, 1f };   // 깎이는 폭 배수
        static readonly float[] GateMul = { 0.65f, 0.82f, 1f };  // 단계 문턱 배수
        static readonly float[] GainCapExtra = { 5f, 0f, 0f };   // 한 턴 상한(기본 20) 위로 오르는 쪽만 더 허용하는 폭. 쉬움만 조금 더(메인 6-4)

        static int T(int tier) => tier < 0 ? 0 : tier > 2 ? 2 : tier;

        public static float StartTrust(int tier, float baseTrust) => baseTrust + StartBonus[T(tier)];
        public static float Gate(int tier, float value) => value * GateMul[T(tier)];

        // 신뢰도가 낮을 때 그럴듯한 말을 들으면 더 크게 오른다(어느 난이도든).
        public static float TrustDelta(int tier, float trust, float d)
        {
            if (d > 0f) return d * GainMul[T(tier)] * (trust < 35f ? 1.25f : 1f);
            return d * LossMul[T(tier)];
        }

        public static float MaxGain(int tier, float baseMax) => baseMax + GainCapExtra[T(tier)];

        // 한 턴의 신뢰 변화: 날값을 ±baseMax 로 자르고 난이도 배수를 곱한 뒤, 오르는 쪽은 MaxGain 까지만 둔다.
        // 게임 판정(TurnJudge)과 가짜 대화의 미리 보기(MockDialogue)가 같은 값을 쓰도록 여기 한 곳에 둔다.
        public static float TurnTrust(int tier, float trust, float raw, float baseMax)
        {
            float d = TrustDelta(tier, trust, UnityEngine.Mathf.Clamp(raw, -baseMax, baseMax));
            return UnityEngine.Mathf.Clamp(d, -baseMax, MaxGain(tier, baseMax));
        }
    }
}
