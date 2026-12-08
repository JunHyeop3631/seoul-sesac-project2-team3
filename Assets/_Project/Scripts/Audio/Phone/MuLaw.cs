namespace Game.Audio.Phone
{
    /// <summary>8비트 뮤로(G.711 μ-law) 부호화와 복호화. 전화 코덱 잡음을 입힐 때 쓴다.</summary>
    public static class MuLaw
    {
        const int Bias = 0x84;
        const int Clip = 32635;

        public static byte Encode(float sample)
        {
            int pcm = (int)(Clamp(sample) * 32767f);
            int sign = (pcm >> 8) & 0x80;
            if (sign != 0) pcm = -pcm;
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
            int sign = u & 0x80;
            int exponent = (u >> 4) & 0x07;
            int mantissa = u & 0x0F;
            int pcm = ((mantissa << 3) + Bias) << exponent;
            pcm -= Bias;
            return (sign != 0 ? -pcm : pcm) / 32768f;
        }

        /// <summary>부호화한 뒤 바로 풀어 8비트 양자화 잡음만 남긴다.</summary>
        public static float RoundTrip(float sample) => Decode(Encode(sample));

        static float Clamp(float v) => v < -1f ? -1f : v > 1f ? 1f : v;
    }
}
