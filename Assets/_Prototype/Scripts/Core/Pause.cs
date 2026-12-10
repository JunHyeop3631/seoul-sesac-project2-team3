using UnityEngine;

namespace Game.Prototype
{
    // 일시정지 상태(Esc). 근무 시계가 멈추고, 통화 중이면 상대가 잠깐 기다리는 것으로 처리한다.
    public static class Pause
    {
        public static bool Paused { get; private set; }

        public static void Set(bool on)
        {
            if (Paused == on) return;
            Paused = on;
            Time.timeScale = on ? 0f : 1f;
            AudioListener.pause = on;
            var mic = CallController.I != null ? CallController.I.Mic : null;
            if (mic != null && CallController.I.Live && CallController.I.Phase == CallPhase.InCall && CallController.I.State != null && !CallController.I.State.OnHold)
                mic.Listening = !on;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() { Paused = false; Time.timeScale = 1f; AudioListener.pause = false; }
    }
}
