namespace Game.Prototype
{
    // 기획서 6-6 요구 단계 표. 판정은 게임이 한다.
    public static class StageRules
    {
        public static readonly string[] Names = { "", "본인 확인", "상황 주입", "정보 획득", "송금 유도" };
        public const float ComplyFloor = 20f;          // AI가 송금에 응했을 때 게임이 인정하는 최소 신뢰도. 판단은 AI가 대화로 한다
        public const float TransferTrust = 64f, PanicTransferTrust = 55f;   // 보통 기준 송금 문턱 약 50

        // 난이도에 따라 문턱이 낮아진다
        public static float Transfer(int tier) => Difficulty.Gate(tier, TransferTrust);
        public static float PanicTransfer(int tier) => Difficulty.Gate(tier, PanicTransferTrust);

        public static bool CanAdvance(int stage, float trust, float mood, LineKind kind, int tier = Difficulty.Hard)
        {
            bool panic = mood < 30f && trust >= Difficulty.Gate(tier, 40f);
            switch (stage)
            {
                case 1: return trust >= Difficulty.Gate(tier, 25f) && (kind & (LineKind.Name | LineKind.Authority)) != 0;
                case 2: return trust >= Difficulty.Gate(tier, 45f) && (kind & (LineKind.Threat | LineKind.Loan | LineKind.Family)) != 0;
                case 3: return (trust >= Difficulty.Gate(tier, 60f) || panic) && (kind & (LineKind.AskInfo | LineKind.Money)) != 0;
                case 4: return (trust >= Transfer(tier) || (panic && trust >= PanicTransfer(tier))) && (kind & LineKind.Money) != 0;
            }
            return false;
        }
    }
}
