namespace Game.Records
{
    /// <summary>A8 "내 몫과 상점" 묶음.</summary>
    public sealed class WalletRecord
    {
        /// <summary>졸업 금액의 처음 값: 10억 원.</summary>
        public const long InitialGraduationGoal = 1_000_000_000;

        /// <summary>내 몫(원).</summary>
        public long MyCut { get; set; }

        /// <summary>졸업 금액(원).</summary>
        public long GraduationGoal { get; set; } = InitialGraduationGoal;

        /// <summary>졸업 금액이 오른 횟수.</summary>
        public int GraduationRaises { get; set; }

        /// <summary>오늘의 고급 유출 DB. 저장하지 않는다.</summary>
        public bool PremiumDbToday { get; set; }

        /// <summary>내일의 고급 유출 DB.</summary>
        public bool PremiumDbTomorrow { get; set; }

        /// <summary>목소리 변조기 업그레이드 단계.</summary>
        public int VoiceChangerLevel { get; set; }

        /// <summary>성의를 썼는지.</summary>
        public bool SincerityUsed { get; set; }

        /// <summary>내일 할당량 인상분(원).</summary>
        public long QuotaRaiseTomorrow { get; set; }

        public void Reset()
        {
            MyCut = 0;
            GraduationGoal = InitialGraduationGoal;
            GraduationRaises = 0;
            PremiumDbToday = false;
            PremiumDbTomorrow = false;
            VoiceChangerLevel = 0;
            SincerityUsed = false;
            QuotaRaiseTomorrow = 0;
        }
    }
}
