using System;

namespace Game.Day
{
    /// <summary>게임 시각(분)을 "오전 9:05", "오후 6:00" 형식의 글자로 바꾼다.</summary>
    public static class ClockText
    {
        public static string Format(float minutes)
        {
            int total = (int)Math.Floor(minutes);
            int hour = ((total / 60) % 24 + 24) % 24;
            int minute = ((total % 60) + 60) % 60;
            string half = hour < 12 ? "오전" : "오후";
            int hour12 = hour % 12 == 0 ? 12 : hour % 12;
            return half + " " + hour12 + ":" + minute.ToString("00");
        }
    }
}
