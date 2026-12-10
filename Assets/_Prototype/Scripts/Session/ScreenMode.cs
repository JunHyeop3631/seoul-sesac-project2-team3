using UnityEngine;

namespace Game.Prototype
{
    // 모니터 화면 모드: 2일차부터 15인치 CRT(4:3, 800x600) 대신 와이드 LCD(16:9, 1067x600)를 쓴다.
    // 바꿨는지(Applied)는 씬을 다시 불러도 남는다. 실제로 바꾸는 것은 World/MonitorUpgrade 다.
    public static class ScreenMode
    {
        public const int FromDay = 2;
        public const int Width = 2134, Height = 1200;          // UI 좌표 1067x600 (uiScale 2)

        public static bool Applied { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Applied = false; }

        public static bool Due => DayRecord.Day >= FromDay;
    }
}
