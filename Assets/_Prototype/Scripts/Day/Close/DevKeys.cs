using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Prototype
{
    // 개발용 키: F9 17:58 로 건너뛰기, F10 다음 날로 바로(평가 없이), F11 위험도 +20
    public class DevKeys
    {
        public static bool SandboxActive { get; private set; }
        public static void MarkSandbox() => SandboxActive = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSandbox() => SandboxActive = false;

        readonly IWorkClock clock;
        readonly IRiskMeter risk;
        readonly ISceneReloader reloader;

        public DevKeys(IWorkClock clock, IRiskMeter risk, ISceneReloader reloader)
        {
            this.clock = clock;
            this.risk = risk;
            this.reloader = reloader;
        }

        // ended: 퇴근 절차가 시작됐는지. leaving: 씬을 떠나는 중인지
        public void Tick(bool ended, bool leaving)
        {
            var kb = Keyboard.current;
            if (kb == null || !DayRecord.Booted || FrontEnd.Blocking || DevMenu.Visible) return;
            if (kb.f9Key.wasPressedThisFrame && !ended) { MarkSandbox(); clock.SkipTo(17 * 60 + 58); }
            if (kb.f10Key.wasPressedThisFrame && !leaving && DayRecord.Day < DayRecord.LastDay)
            {
                MarkSandbox();
                DayRecord.Day++;
                reloader.Reload();
                return;
            }
            if (kb.f11Key.wasPressedThisFrame) { MarkSandbox(); risk.AddRisk(20f, "개발용"); }
        }
    }
}
