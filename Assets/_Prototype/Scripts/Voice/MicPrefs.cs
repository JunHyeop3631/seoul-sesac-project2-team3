using UnityEngine;

namespace Game.Prototype.Voice
{
    // 마이크 설정 창에서 고른 값. PlayerPrefs 에 남아서 다음 실행에도 유지된다.
    public static class MicPrefs
    {
        public const float MinGain = 1f, MaxGain = 6f;
        public static string Device
        {
            get => PlayerPrefs.GetString("mic.device", "");
            set { PlayerPrefs.SetString("mic.device", value ?? ""); PlayerPrefs.Save(); }
        }
        public static float Gain
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat("mic.gain", 1f), MinGain, MaxGain);
            set { PlayerPrefs.SetFloat("mic.gain", Mathf.Clamp(value, MinGain, MaxGain)); PlayerPrefs.Save(); }
        }
        // 0 둔감 ~ 1 민감. 0.5 가 기본값
        public static float Sensitivity
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat("mic.sens", 0.5f));
            set { PlayerPrefs.SetFloat("mic.sens", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }
        // 감도에 따라 문턱값에 곱하는 배수. 민감할수록 작아진다(0.35 ~ 2.0)
        public static float ThresholdScale => Mathf.Pow(2f, Mathf.Lerp(1f, -1.5f, Sensitivity));
    }
}
