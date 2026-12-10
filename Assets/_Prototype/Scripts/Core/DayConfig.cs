using System;

namespace Game.Prototype
{
    // 날짜별 진행(서브 1장 표)
    [Serializable]
    public class DayConfig
    {
        public int day;
        public long quota;
        public string[] unlocks;     // 이 날 열리는 앱 id
        public string[] unlockNote;  // 실장님 안내
        public string[] news;        // 오늘의 뉴스(TV 자막, 뉴스 앱)
        public NewsItem[] headlines; // 오늘의 뉴스 중 대본에 녹이면 보너스가 붙는 것(서브 2장)
        public bool crackdown;       // 단속 기사가 뜬 날: 피해자들 의심이 높음(서브 9장)
        public string[] events;      // 이 날 일어나는 이벤트: blackout, escape, mail, patrol
    }
}
