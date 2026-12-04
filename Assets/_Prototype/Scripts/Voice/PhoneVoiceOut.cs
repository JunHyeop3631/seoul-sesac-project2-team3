using System;
using UnityEngine;

namespace Game.Prototype.Voice
{
    // 상대 목소리를 수화기 소리로 만든다: 전화 대역(300~3400Hz), 8비트 뮤로 코덱 잡음, 살짝 찌그러짐,
    // 통화 중 내내 깔리는 회선 잡음. 받은 PCM 을 바로바로 이어 재생하므로 스트리밍 음성이 끊김 없이 나온다.
    [RequireComponent(typeof(AudioSource))]
    public class PhoneVoiceOut : MonoBehaviour
    {
        public float voiceGain = 1.6f;
        public float hissLevel = 0.0035f;
        public float humLevel = 0.0012f;

        public bool LineOpen { get; set; }
        public bool Busy { get { lock (gate) return count > 0 || tail > 0; } }
        public float Level { get; private set; }

        const int SrcRate = 24000;
        readonly object gate = new object();
        float[] ring = new float[SrcRate * 120];
        int head, count, tail;
        double frac;
        int outRate;
        float lineAmp;
        System.Random rnd = new System.Random(7);

        // 필터 상태 (2차 고역 두 번, 2차 저역 두 번)
        Biquad hp1, hp2, lp1, lp2;
        double humPhase;
        float pink;

        void Awake()
        {
            outRate = AudioSettings.outputSampleRate;
            hp1 = Biquad.HighPass(outRate, 320, 0.707);
            hp2 = Biquad.HighPass(outRate, 320, 0.707);
            lp1 = Biquad.LowPass(outRate, 3300, 0.707);
            lp2 = Biquad.LowPass(outRate, 3300, 0.707);
            var src = GetComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.loop = true;
            src.clip = AudioClip.Create("PhoneLine", outRate, 1, outRate, false);
            src.Play();
        }

        // 24kHz 16비트 모노 PCM 조각을 이어 붙인다
        public void Enqueue(byte[] pcm, int offset, int length)
        {
            lock (gate)
            {
                for (int i = offset; i + 1 < offset + length; i += 2)
                {
                    short v = (short)(pcm[i] | (pcm[i + 1] << 8));
                    if (count >= ring.Length) break;
                    ring[(head + count) % ring.Length] = v / 32768f;
                    count++;
                }
                tail = outRate / 6;
            }
        }

        public void Clear()
        {
            lock (gate) { count = 0; tail = 0; }
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            double step = SrcRate / (double)outRate;
            float peak = 0f;
            lock (gate)
            {
                for (int i = 0; i < data.Length; i += channels)
                {
                    float v = 0f;
                    if (count > 1)
                    {
                        float a = ring[head], b = ring[(head + 1) % ring.Length];
                        v = a + (b - a) * (float)frac;
                        frac += step;
                        while (frac >= 1.0 && count > 1)
                        {
                            frac -= 1.0;
                            head = (head + 1) % ring.Length;
                            count--;
                        }
                    }
                    else if (count == 1) { count = 0; }
                    else if (tail > 0) tail--;

                    // 전화 대역 + 코덱
                    float x = (float)lp2.Run(lp1.Run(hp2.Run(hp1.Run(v * voiceGain))));
                    x = (float)Math.Tanh(x * 1.4f) * 0.8f;
                    x = MuLaw(x);

                    // 회선 잡음 (통화 중에만)
                    float target = LineOpen ? 1f : 0f;
                    lineAmp += (target - lineAmp) * 0.0005f;
                    if (lineAmp > 0.0001f)
                    {
                        float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
                        pink = pink * 0.97f + white * 0.03f;
                        humPhase += 2 * Math.PI * 60.0 / outRate;
                        x += lineAmp * (pink * hissLevel * 6f + white * hissLevel * 0.4f + (float)Math.Sin(humPhase) * humLevel);
                    }
                    peak = Math.Max(peak, Math.Abs(x));
                    for (int c = 0; c < channels; c++) data[i + c] = x;
                }
            }
            Level = peak;
        }

        static float MuLaw(float x)
        {
            const float mu = 255f;
            float s = Math.Sign(x);
            float y = s * (float)(Math.Log(1 + mu * Math.Min(1f, Math.Abs(x))) / Math.Log(1 + mu));
            y = Mathf.Round(y * 127f) / 127f; // 8비트
            return s * (float)((Math.Pow(1 + mu, Math.Abs(y)) - 1) / mu);
        }

        struct Biquad
        {
            double b0, b1, b2, a1, a2, z1, z2;

            public double Run(double x)
            {
                double y = b0 * x + z1;
                z1 = b1 * x - a1 * y + z2;
                z2 = b2 * x - a2 * y;
                return y;
            }

            public static Biquad LowPass(int rate, double f, double q)
            {
                double w = 2 * Math.PI * f / rate, c = Math.Cos(w), al = Math.Sin(w) / (2 * q), a0 = 1 + al;
                return new Biquad { b0 = (1 - c) / 2 / a0, b1 = (1 - c) / a0, b2 = (1 - c) / 2 / a0, a1 = -2 * c / a0, a2 = (1 - al) / a0 };
            }

            public static Biquad HighPass(int rate, double f, double q)
            {
                double w = 2 * Math.PI * f / rate, c = Math.Cos(w), al = Math.Sin(w) / (2 * q), a0 = 1 + al;
                return new Biquad { b0 = (1 + c) / 2 / a0, b1 = -(1 + c) / a0, b2 = (1 + c) / 2 / a0, a1 = -2 * c / a0, a2 = (1 - al) / a0 };
            }
        }
    }
}
