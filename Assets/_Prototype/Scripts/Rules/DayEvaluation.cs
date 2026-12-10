namespace Game.Prototype
{
    // 하루가 끝날 때의 평가 규칙.
    public static class DayEvaluation
    {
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
