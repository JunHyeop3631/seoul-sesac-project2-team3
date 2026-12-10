using UnityEngine.InputSystem;

namespace Game.Prototype
{
    // 개발용 키: F9 17:58 로 건너뛰기, F10 다음 날로 바로(평가 없이), F11 위험도 +20
    public class DevKeys
    {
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
            if (kb != null && kb.f9Key.wasPressedThisFrame && !ended) clock.SkipTo(17 * 60 + 58);
            if (kb != null && kb.f10Key.wasPressedThisFrame && !leaving && DayRecord.Day < DayRecord.LastDay) { DayRecord.Day++; reloader.Reload(); }
            if (kb != null && kb.f11Key.wasPressedThisFrame) risk.AddRisk(20f, "개발용");
        }
    }
}
