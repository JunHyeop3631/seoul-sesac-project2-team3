using System.Collections.Generic;
using UnityEngine;

namespace Game.Prototype
{
    // 실장님이 보고 있는 내 화면 기록(서브 4장 감시 로그, 1984 테마).
    // 근무 내내 쌓이고, 휴지통 마지막 파일을 찾으면 '감시 로그' 앱으로 열어 볼 수 있다.
    public static class Watch
    {
        public static readonly List<string> Entries = new List<string>();

        public static void Log(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            string time = ProtoGame.I != null ? ProtoGame.I.Context.Clock.ClockText : "";
            Entries.Add($"{DayRecord.Day}일차 {time}  상담원 19번  {text}");
            if (Entries.Count > 400) Entries.RemoveAt(0);
            Changed?.Invoke();
        }

        public static event System.Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Entries.Clear(); Changed = null; }
    }
}
