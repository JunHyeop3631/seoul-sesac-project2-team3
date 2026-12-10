namespace Game.Prototype
{
    // 초반 온보딩용 난이도. 플레이어가 송금을 성공시킨 횟수로 정한다.
    // 첫 성공 전에는 적은 말로도 빨리 넘어오고, 성공이 쌓일수록 원래 난이도로 돌아간다.
    public static class Difficulty
    {
        public const int Easy = 0, Normal = 1, Hard = 2;
        public static readonly string[] Names = { "쉬움", "보통", "어려움" };

        static readonly float[] StartBonus = { 20f, 10f, 0f };   // 시작 신뢰도 보너스
        static readonly float[] GainMul = { 1.8f, 1.35f, 1f };   // 오르는 폭 배수
        static readonly float[] LossMul = { 0.5f, 0.75f, 1f };   // 깎이는 폭 배수
        static readonly float[] GateMul = { 0.65f, 0.82f, 1f };  // 단계 문턱 배수

        public static int Current
        {
            get
            {
                int n = ProtoGame.I != null && ProtoGame.I.Context.Scores.Player != null ? ProtoGame.I.Context.Scores.Player.count : 0;
                return n <= 0 ? Easy : n <= 2 ? Normal : Hard;
            }
        }

        static int T(int tier) => tier < 0 ? 0 : tier > 2 ? 2 : tier;

        public static float StartTrust(int tier, float baseTrust) => baseTrust + StartBonus[T(tier)];
        public static float Gate(int tier, float value) => value * GateMul[T(tier)];

        // 신뢰도가 낮을 때 그럴듯한 말을 들으면 더 크게 오른다(어느 난이도든).
        public static float TrustDelta(int tier, float trust, float d)
        {
            if (d > 0f) return d * GainMul[T(tier)] * (trust < 35f ? 1.25f : 1f);
            return d * LossMul[T(tier)];
        }

        public static float MaxGain(int tier, float baseMax) => baseMax * GainMul[T(tier)];
    }
}
