using UnityEngine;

namespace Game.Audio.Phone
{
    /// <summary>
    /// 수화기 음성을 AudioSource로 내보낸다. 소리를 만드는 일은 <see cref="PhoneVoiceOutput"/>이 한다.
    /// AudioSource에는 클립을 넣지 않는다.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class PhoneVoiceSpeaker : MonoBehaviour
    {
        PhoneVoiceOutput output;
        int outputRate;

        public PhoneVoiceOutput Output => output ??= new PhoneVoiceOutput(new LineNoise(new System.Random()));

        void Awake()
        {
            _ = Output;
            outputRate = AudioSettings.outputSampleRate;
        }

        void OnEnable()
        {
            AudioSettings.OnAudioConfigurationChanged += OnAudioConfigurationChanged;
            var source = GetComponent<AudioSource>();
            if (!source.isPlaying) source.Play();
        }

        void OnDisable()
        {
            AudioSettings.OnAudioConfigurationChanged -= OnAudioConfigurationChanged;
        }

        void OnAudioConfigurationChanged(bool deviceWasChanged)
        {
            outputRate = AudioSettings.outputSampleRate;
        }

        // 오디오 스레드에서 불린다.
        void OnAudioFilterRead(float[] data, int channels)
        {
            PhoneVoiceOutput current = output;
            int rate = outputRate;
            if (current == null || rate <= 0) return;
            current.Fill(data, channels, rate);
        }
    }
}
