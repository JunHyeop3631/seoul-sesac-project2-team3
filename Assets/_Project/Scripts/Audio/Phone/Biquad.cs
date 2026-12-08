using System;

namespace Game.Audio.Phone
{
    /// <summary>2차 IIR 필터 하나(RBJ 쿡북 계수). 고역 통과와 저역 통과만 쓴다.</summary>
    public sealed class Biquad
    {
        readonly float b0, b1, b2, a1, a2;
        float x1, x2, y1, y2;

        Biquad(double b0, double b1, double b2, double a0, double a1, double a2)
        {
            this.b0 = (float)(b0 / a0);
            this.b1 = (float)(b1 / a0);
            this.b2 = (float)(b2 / a0);
            this.a1 = (float)(a1 / a0);
            this.a2 = (float)(a2 / a0);
        }

        public static Biquad HighPass(float cutoffHz, float sampleRate, float q = 0.7071f)
        {
            Coefficients(cutoffHz, sampleRate, q, out var cos, out var alpha);
            return new Biquad((1 + cos) / 2, -(1 + cos), (1 + cos) / 2, 1 + alpha, -2 * cos, 1 - alpha);
        }

        public static Biquad LowPass(float cutoffHz, float sampleRate, float q = 0.7071f)
        {
            Coefficients(cutoffHz, sampleRate, q, out var cos, out var alpha);
            return new Biquad((1 - cos) / 2, 1 - cos, (1 - cos) / 2, 1 + alpha, -2 * cos, 1 - alpha);
        }

        public float Process(float x)
        {
            float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x;
            y2 = y1; y1 = y;
            return y;
        }

        public void Reset() => x1 = x2 = y1 = y2 = 0f;

        static void Coefficients(float cutoffHz, float sampleRate, float q, out double cos, out double alpha)
        {
            if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));
            if (cutoffHz <= 0 || cutoffHz >= sampleRate / 2) throw new ArgumentOutOfRangeException(nameof(cutoffHz));
            double w0 = 2 * Math.PI * cutoffHz / sampleRate;
            cos = Math.Cos(w0);
            alpha = Math.Sin(w0) / (2 * q);
        }
    }
}
