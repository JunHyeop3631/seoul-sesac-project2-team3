using Game.Prototype.Voice;
using UnityEngine;

namespace Game.Prototype
{
    // 일시정지 상태(Esc). 근무 시계가 멈추고, 통화 중이면 상대가 잠깐 기다리는 것으로 처리한다.
    public class GamePause : IGamePause
    {
        readonly ICallStatus calls;
        readonly IVoiceLinkStatus voice;
        readonly IVoiceDevices devices;

        public GamePause(ICallStatus calls, IVoiceLinkStatus voice, IVoiceDevices devices)
        {
            this.calls = calls;
            this.voice = voice;
            this.devices = devices;
        }

        public bool Paused { get; private set; }

        public void Set(bool on)
        {
            if (Paused == on) return;
            Paused = on;
            Time.timeScale = on ? 0f : 1f;
            AudioListener.pause = on;
            var mic = devices != null ? devices.Mic : null;
            if (mic != null && voice.Live && calls.Phase == CallPhase.InCall && calls.State != null && !calls.State.OnHold)
                mic.Listening = !on;
        }

        // 도메인 리로드를 끈 설정에서 멈춘 채로 플레이를 끝냈어도 다음 플레이가 멈춘 채 시작하지 않게 한다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() { Time.timeScale = 1f; AudioListener.pause = false; }
    }
}
