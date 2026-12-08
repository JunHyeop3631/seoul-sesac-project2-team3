using System.Collections.Generic;

namespace Game.Records
{
    /// <summary>A8 "진행" 묶음.</summary>
    public sealed class ProgressRecord
    {
        public const int FirstDay = 1;
        public const int LastDay = 5;
        public const int MaxWarnings = 2;

        int day = FirstDay;
        int warnings;

        /// <summary>며칠째인지(1~5).</summary>
        public int Day { get => day; set => day = value < FirstDay ? FirstDay : value > LastDay ? LastDay : value; }

        /// <summary>경고 수(0~2).</summary>
        public int Warnings { get => warnings; set => warnings = value < 0 ? 0 : value > MaxWarnings ? MaxWarnings : value; }

        /// <summary>지난 날들의 누적 실적(원).</summary>
        public long PastEarnings { get; set; }

        /// <summary>송금한 피해자(인물 id).</summary>
        public HashSet<string> PaidVictims { get; } = new HashSet<string>();

        /// <summary>처분되거나 탈주한 동료의 자리 번호(0~6).</summary>
        public HashSet<int> RemovedSeats { get; } = new HashSet<int>();

        /// <summary>방금 끝난 날의 달성 여부. 저장하지 않는다.</summary>
        public bool LastDayMetQuota { get; set; }

        public void Reset()
        {
            Day = FirstDay;
            Warnings = 0;
            PastEarnings = 0;
            PaidVictims.Clear();
            RemovedSeats.Clear();
            LastDayMetQuota = false;
        }
    }
}
