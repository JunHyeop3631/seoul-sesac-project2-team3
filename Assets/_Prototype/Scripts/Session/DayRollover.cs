namespace Game.Prototype
{
    // 하루가 시작될 때 전날 주문한 장비와 문자 클릭, 할당량 인상을 오늘로 옮긴다
    public static class DayRollover
    {
        // 돌려주는 값: 전날 동료 탈주로 오늘 할당량에 더해지는 몫
        public static long Apply()
        {
            DayRecord.PremiumDb = DayRecord.PremiumDbTomorrow;
            DayRecord.PremiumDbTomorrow = false;
            DayRecord.SmsLeadsToday = DayRecord.SmsLeadsTomorrow;
            DayRecord.SmsLeadsTomorrow = 0;
            long quotaBonus = DayRecord.QuotaBonusTomorrow;
            DayRecord.QuotaBonusTomorrow = 0;
            return quotaBonus;
        }
    }
}
