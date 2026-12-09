using System;
using System.Collections.Generic;

namespace Game.Audio.Phone
{
    /// <summary>
    /// 16비트 리틀엔디언 PCM 바이트를 샘플로 바꾼다.
    /// 조각이 홀수 바이트로 끊겨 와도 남은 한 바이트를 다음 조각과 이어 샘플이 어긋나지 않게 한다.
    /// </summary>
    public sealed class PcmJoiner
    {
        byte leftover;

        public bool HasLeftover { get; private set; }

        public void Push(byte[] data, List<float> into)
        {
            Push(data, 0, data == null ? 0 : data.Length, into);
        }

        public void Push(byte[] data, int offset, int count, List<float> into)
        {
            if (into == null) throw new ArgumentNullException(nameof(into));
            if (data == null || count <= 0) return;
            if (offset < 0 || offset + count > data.Length) throw new ArgumentOutOfRangeException(nameof(count));

            int i = offset;
            int end = offset + count;
            if (HasLeftover)
            {
                into.Add(ToSample(leftover, data[i++]));
                HasLeftover = false;
            }
            for (; i + 1 < end; i += 2)
            {
                into.Add(ToSample(data[i], data[i + 1]));
            }
            if (i < end)
            {
                leftover = data[i];
                HasLeftover = true;
            }
        }

        public void Reset()
        {
            HasLeftover = false;
        }

        static float ToSample(byte low, byte high)
        {
            return (short)(low | (high << 8)) / 32768f;
        }
    }

    /// <summary>2차 필터 하나.</summary>
    public sealed class Biquad
    {
        readonly float b0, b1, b2, a1, a2;
        float z1, z2;

        Biquad(double b0, double b1, double b2, double a0, double a1, double a2)
        {
            this.b0 = (float)(b0 / a0);
            this.b1 = (float)(b1 / a0);
            this.b2 = (float)(b2 / a0);
            this.a1 = (float)(a1 / a0);
            this.a2 = (float)(a2 / a0);
        }

        public static Biquad LowPass(float sampleRate, float cutoffHz, float q)
        {
            double w = 2.0 * Math.PI * cutoffHz / sampleRate;
            double cos = Math.Cos(w);
            double alpha = Math.Sin(w) / (2.0 * q);
            return new Biquad((1 - cos) / 2, 1 - cos, (1 - cos) / 2, 1 + alpha, -2 * cos, 1 - alpha);
        }

        public static Biquad HighPass(float sampleRate, float cutoffHz, float q)
        {
            double w = 2.0 * Math.PI * cutoffHz / sampleRate;
            double cos = Math.Cos(w);
            double alpha = Math.Sin(w) / (2.0 * q);
            return new Biquad((1 + cos) / 2, -(1 + cos), (1 + cos) / 2, 1 + alpha, -2 * cos, 1 - alpha);
        }

        public float Process(float x)
        {
            float y = b0 * x + z1;
            z1 = b1 * x - a1 * y + z2;
            z2 = b2 * x - a2 * y;
            return y;
        }

        public void Reset()
        {
            z1 = 0f;
            z2 = 0f;
        }
    }

    /// <summary>8비트 뮤로(G.711) 코덱. 한 번 거치면 전화 특유의 거친 잡음이 붙는다.</summary>
    public static class MuLaw
    {
        const int Bias = 0x84;
        const int Clip = 32635;

        public static byte Encode(float sample)
        {
            int pcm = (int)(Math.Clamp(sample, -1f, 1f) * 32767f);
            int sign = pcm < 0 ? 0x80 : 0;
            if (pcm < 0) pcm = -pcm;
            if (pcm > Clip) pcm = Clip;
            pcm += Bias;

            int exponent = 7;
            for (int mask = 0x4000; (pcm & mask) == 0 && exponent > 0; mask >>= 1) exponent--;
            int mantissa = (pcm >> (exponent + 3)) & 0x0F;
            return (byte)~(sign | (exponent << 4) | mantissa);
        }

        public static float Decode(byte code)
        {
            int u = ~code & 0xFF;
            int exponent = (u >> 4) & 0x07;
            int mantissa = u & 0x0F;
            int magnitude = (((mantissa << 3) + Bias) << exponent) - Bias;
            return ((u & 0x80) != 0 ? -magnitude : magnitude) / 32768f;
        }

        public static float RoundTrip(float sample)
        {
            return Decode(Encode(sample));
        }
    }

    /// <summary>
    /// 전화기 너머 소리로 만든다. 전화 대역(320~3,300Hz)만 남기고, 살짝 찌그러뜨리고,
    /// 8비트 뮤로 코덱 잡음을 입힌다.
    /// </summary>
    public sealed class TelephoneFilter
    {
        public const float LowHz = 320f;
        public const float HighHz = 3300f;

        // 4차 버터워스를 2차 두 개로 나눈 값.
        const float Q1 = 0.5412f;
        const float Q2 = 1.3066f;
        const float Drive = 1.2f;

        static readonly float DriveScale = 1f / (float)Math.Tanh(Drive);

        readonly Biquad high1, high2, low1, low2;

        public TelephoneFilter(float sampleRate)
        {
            if (!(sampleRate > HighHz * 2f)) throw new ArgumentOutOfRangeException(nameof(sampleRate));
            high1 = Biquad.HighPass(sampleRate, LowHz, Q1);
            high2 = Biquad.HighPass(sampleRate, LowHz, Q2);
            low1 = Biquad.LowPass(sampleRate, HighHz, Q1);
            low2 = Biquad.LowPass(sampleRate, HighHz, Q2);
        }

        public float Process(float x)
        {
            float y = low2.Process(low1.Process(high2.Process(high1.Process(x))));
            y = (float)Math.Tanh(y * Drive) * DriveScale;
            return MuLaw.RoundTrip(y);
        }

        public void Reset()
        {
            high1.Reset();
            high2.Reset();
            low1.Reset();
            low2.Reset();
        }
    }

    /// <summary>
    /// 회선 잡음. 쉿 소리와 60Hz 험이다. 켜면 서서히 깔리고 끄면 서서히 사라진다.
    /// <see cref="SetOn"/>은 어느 스레드에서 불러도 되고, <see cref="Next"/>는 소리를 채우는 쪽만 부른다.
    /// </summary>
    public sealed class LineNoise
    {
        const float HissGain = 0.010f;
        const float HumGain = 0.006f;
        const double HumHz = 60.0;

        readonly Random random;
        readonly float fadeSeconds;
        volatile bool on;
        float hiss;
        double humPhase;

        public LineNoise(Random random, float fadeSeconds = 1.5f)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            if (!(fadeSeconds > 0f)) throw new ArgumentOutOfRangeException(nameof(fadeSeconds));
            this.fadeSeconds = fadeSeconds;
        }

        public bool On => on;

        /// <summary>지금 크기. 0(없음)~1(다 깔림).</summary>
        public float Level { get; private set; }

        public void SetOn(bool value)
        {
            on = value;
        }

        /// <summary>다음 샘플 하나.</summary>
        public float Next(int sampleRate)
        {
            float step = 1f / (fadeSeconds * sampleRate);
            Level = on ? Math.Min(1f, Level + step) : Math.Max(0f, Level - step);
            if (Level <= 0f) return 0f;

            float white = (float)(random.NextDouble() * 2.0 - 1.0);
            hiss += (white - hiss) * 0.5f;

            humPhase += 2.0 * Math.PI * HumHz / sampleRate;
            if (humPhase > 2.0 * Math.PI) humPhase -= 2.0 * Math.PI;
            float hum = (float)(Math.Sin(humPhase) + 0.4 * Math.Sin(2.0 * humPhase));

            return (hiss * HissGain + hum * HumGain) * Level;
        }
    }
}
