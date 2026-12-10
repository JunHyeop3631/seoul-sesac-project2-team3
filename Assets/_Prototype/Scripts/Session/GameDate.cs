using UnityEngine;

namespace Game.Prototype
{
    // 게임 속 날짜 표기. 1일차는 12월 4일 목요일.
    public static class GameDate
    {
        public static string Text(int day)
        {
            string[] dow = { "목", "금", "토", "일", "월", "화", "수" };
            int d = 3 + Mathf.Max(1, day);
            return $"12월 {d}일 {dow[(day - 1) % 7]}요일";
        }
    }
}
