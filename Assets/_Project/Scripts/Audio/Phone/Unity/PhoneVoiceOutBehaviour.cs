using UnityEngine;

namespace Game.Audio.Phone.Unity
{
    /// <summary>
    /// C5. PhoneVoiceOutput을 Unity 오디오에 잇는 얇은 어댑터. 규칙은 없고 소리만 낸다.
    /// 같은 오브젝트의 AudioSource를 재생 상태로 두고, OnAudioFilterRead에서 샘플을 채운다.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class PhoneVoiceOutBehaviour : MonoBehaviour
    {
        int outputRate;

        /// <summary>음성을 넣고 비우는 쪽이 쓰는 출력. Awake 뒤에 쓸 수 있다.</summary>
        public PhoneVoiceOutput Output { get; private set; }

        void Awake()
        {
            outputRate = AudioSettings.outputSampleRate;
            Output = new PhoneVoiceOutput(new LineNoise(new System.Random()));

            var source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.Play();
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            var output = Output;
            if (output == null) return;
            output.Fill(data, channels, outputRate);
        }
    }
}
