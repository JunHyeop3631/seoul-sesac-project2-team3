using System;

namespace Game.Prototype
{
    // 하루가 끝날 때의 평가 규칙.
    public static class DayEvaluation
    {
        // 오늘이 순위표 최하위를 처분하는 날인지
        public static bool IsCullDay(int[] cullDays) => Array.IndexOf(cullDays, DayRecord.Day) >= 0;

        // 할당량 달성 여부를 기록하고 경고와 초과 일수를 센다. 달성했으면 true
        public static bool Settle(long amount, long quota)
        {
            bool met = amount >= quota;
            DayRecord.LastMet = met;
            if (!met) DayRecord.Warnings++;
            if (amount >= quota * 12 / 10) DayRecord.OverDays++;   // 충성 엔딩 조건(서브 6장)
            return met;
        }

        // 상위권 특권(서브 8장)을 받는 순위인지
        public static bool TopRank(IScoreboard scores) => scores.Ranked().IndexOf(scores.Player) < 3;

        // 경고가 다 차서 처분되는지
        public static bool Disposed => DayRecord.Warnings >= DayRecord.MaxWarnings;

        // 5일차 퇴근 뒤 마지막 선택(서브 1장)으로 가는 날인지
        public static bool LastDay => DayRecord.Day >= DayRecord.LastDay;

        // 하루가 끝날 때: 누적 실적이 졸업 금액의 절반을 넘으면 금액이 오른다
        public static bool CheckGraduation(long cumulative)
        {
            if (cumulative <= DayRecord.Graduation / 2) return false;
            DayRecord.Graduation += 500_000_000;
            DayRecord.GradRaises++;
            return true;
        }
    }
}
