using System;

namespace Game.Audio.Phone
{
    /// <summary>
    /// C5. 받은 음성을 전화기 너머 소리로 만든다.
    /// 전화 대역(320~3,300Hz)만 남기고, 살짝 찌그러뜨리고, 8비트 뮤로 코덱 잡음을 입힌다.
    /// </summary>
    public sealed class TelephoneFilter
    {
        public const float LowCutHz = 320f;
        public const float HighCutHz = 3300f;

        /// <summary>찌그러뜨리는 세기. 1이면 거의 그대로, 클수록 더 찌그러진다.</summary>
        public const float Drive = 1.6f;

        readonly Biquad highPass;
        readonly Biquad lowPass;
        readonly float driveNorm;

        public TelephoneFilter(float sampleRate)
        {
            highPass = Biquad.HighPass(LowCutHz, sampleRate);
            lowPass = Biquad.LowPass(HighCutHz, sampleRate);
            driveNorm = (float)Math.Tanh(Drive);
        }

        public float Process(float x)
        {
            float band = lowPass.Process(highPass.Process(x));
            float distorted = (float)Math.Tanh(Drive * band) / driveNorm;
            return MuLaw.RoundTrip(distorted);
        }

        public void Reset()
        {
            highPass.Reset();
            lowPass.Reset();
        }
    }
}
