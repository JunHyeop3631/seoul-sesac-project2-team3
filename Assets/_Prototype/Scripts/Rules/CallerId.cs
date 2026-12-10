namespace Game.Prototype
{
    // 내 발신 번호. 번호를 바꿀 때마다(상점) 다른 번호가 나온다.
    public static class CallerId
    {
        public static string Current => "070-" + (4410 + DayRecord.NumberIndex * 37).ToString("0000") + "-" + (2219 + DayRecord.NumberIndex * 113).ToString("0000");
    }
}
