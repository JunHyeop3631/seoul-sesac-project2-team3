using System.Collections.Generic;

namespace Game.Records
{
    /// <summary>A8 "위험과 단속" 묶음. 값을 올리고 내리는 규칙은 위험도(A12)와 신고(A13)가 갖는다.</summary>
    public sealed class RiskRecord
    {
        public const int MinRisk = 0;
        public const int MaxRisk = 100;

        int risk;

        /// <summary>위험도(0~100).</summary>
        public int Risk { get => risk; set => risk = value < MinRisk ? MinRisk : value > MaxRisk ? MaxRisk : value; }

        /// <summary>신고한 사람.</summary>
        public HashSet<string> Reporters { get; } = new HashSet<string>();

        /// <summary>통화한 사람.</summary>
        public HashSet<string> Contacted { get; } = new HashSet<string>();

        /// <summary>수신 거부한 사람.</summary>
        public HashSet<string> Rejecters { get; } = new HashSet<string>();

        /// <summary>지금 번호에 쌓인 신고 수.</summary>
        public int ReportsOnNumber { get; set; }

        /// <summary>몇 번째 번호인지(처음 0).</summary>
        public int NumberIndex { get; set; }

        /// <summary>번호가 차단됐는지.</summary>
        public bool NumberBlocked { get; set; }

        /// <summary>위험도를 "주의"(40 미만), "경고"(40 이상), "위험"(70 이상)으로 준다.</summary>
        public string RiskWord => RiskWords.For(Risk);

        public void Reset()
        {
            Risk = MinRisk;
            Reporters.Clear();
            Contacted.Clear();
            Rejecters.Clear();
            ReportsOnNumber = 0;
            NumberIndex = 0;
            NumberBlocked = false;
        }
    }

    /// <summary>위험도 값을 글자로 바꾼다.</summary>
    public static class RiskWords
    {
        public static string For(int risk)
        {
            if (risk >= 70) return "위험";
            if (risk >= 40) return "경고";
            return "주의";
        }
    }
}
