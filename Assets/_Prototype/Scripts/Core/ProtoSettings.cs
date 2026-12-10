using UnityEngine;

namespace Game.Prototype
{
    // 설정(서브 12장): 볼륨, 자막, 입력 방식, 마우스 감도, 화면 모드, 근무 시계 길이. PlayerPrefs 에 남는다.
    public static class ProtoSettings
    {
        const string P = "sogang2.";

        public static float Master { get => PlayerPrefs.GetFloat(P + "master", 1f); set { PlayerPrefs.SetFloat(P + "master", value); Apply(); } }
        public static float Voice { get => PlayerPrefs.GetFloat(P + "voice", 1f); set { PlayerPrefs.SetFloat(P + "voice", value); Apply(); } }
        public static float Office { get => PlayerPrefs.GetFloat(P + "office", 1f); set { PlayerPrefs.SetFloat(P + "office", value); Apply(); } }
        public static bool Subtitles { get => PlayerPrefs.GetInt(P + "subs", 1) == 1; set => PlayerPrefs.SetInt(P + "subs", value ? 1 : 0); }
        public static int SubtitleSize { get => PlayerPrefs.GetInt(P + "subsize", 1); set => PlayerPrefs.SetInt(P + "subsize", Mathf.Clamp(value, 0, 2)); }
        public static bool VoiceInput { get => PlayerPrefs.GetInt(P + "voicein", 1) == 1; set { PlayerPrefs.SetInt(P + "voicein", value ? 1 : 0); Apply(); } }
        public static float MouseSensitivity { get => PlayerPrefs.GetFloat(P + "mouse", 1f); set => PlayerPrefs.SetFloat(P + "mouse", Mathf.Clamp(value, 0f, 2f)); }
        public static bool Fullscreen { get => PlayerPrefs.GetInt(P + "full", Screen.fullScreen ? 1 : 0) == 1; set { PlayerPrefs.SetInt(P + "full", value ? 1 : 0); Screen.fullScreen = value; } }

        // 근무 시계: 시연용은 실제 4초가 게임 1분(36분), 정식은 9시간을 실제 12분으로 줄임(서브 1장)
        public static bool LongClock { get => PlayerPrefs.GetInt(P + "longclock", 1) == 1; set => PlayerPrefs.SetInt(P + "longclock", value ? 1 : 0); }
        public static float MinutesPerSecond => LongClock ? 0.25f : 0.75f;

        public static readonly float[] SubtitleSizes = { 26f, 34f, 44f };

        // 지금 값으로 소리 크기와 마이크를 맞춘다
        public static void Apply()
        {
            if (!Pause.Paused) AudioListener.volume = Master;
            var cc = CallController.I;
            if (cc != null)
            {
                cc.micEnabled = VoiceInput;
                if (cc.VoiceOut != null)
                {
                    var src = cc.VoiceOut.GetComponent<AudioSource>();
                    if (src != null) src.volume = Voice;
                }
            }
            if (ProtoAudio.I != null) ProtoAudio.I.SetAmbientScale(Office);
        }
    }
}
