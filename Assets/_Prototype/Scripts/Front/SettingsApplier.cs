using Game.Prototype.Voice;
using UnityEngine;

namespace Game.Prototype
{
    // 설정 값(ProtoSettings)을 소리 크기, 마이크, 시점에 반영한다.
    public class SettingsApplier
    {
        readonly IGamePause pause;
        readonly IVoiceDevices devices;
        readonly IAmbience ambience;
        readonly IDeskCamera view;

        public SettingsApplier(IGamePause pause, IVoiceDevices devices, IAmbience ambience, IDeskCamera view)
        {
            this.pause = pause;
            this.devices = devices;
            this.ambience = ambience;
            this.view = view;
        }

        // 지금 값으로 소리 크기와 마이크를 맞춘다
        public void Apply()
        {
            if (!pause.Paused) AudioListener.volume = ProtoSettings.Master;
            var cc = devices;
            if (cc != null)
            {
                cc.MicEnabled = ProtoSettings.VoiceInput;
                if (cc.VoiceOut != null)
                {
                    var src = cc.VoiceOut.GetComponent<AudioSource>();
                    if (src != null) src.volume = ProtoSettings.Voice;
                }
            }
            if (ambience != null) ambience.SetAmbientScale(ProtoSettings.Office);
        }

        // 마우스 감도를 시점이 따라 도는 폭에 맞춘다
        public void ApplyLook()
        {
            if (view != null) view.SetLookDegrees(2.5f * ProtoSettings.MouseSensitivity);
        }
    }
}
