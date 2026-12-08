using System;

namespace Game.Audio.Phone
{
    /// <summary>
    /// C5. 회선 잡음(쉿 소리와 60Hz 험). 켜면 서서히 깔리고, 끄면 서서히 사라진다.
    /// 무작위 수는 밖에서 받아 테스트에서 고정할 수 있다.
    /// </summary>
    public sealed class LineNoise
    {
        public const float HumHz = 60f;
        public const float DefaultHissLevel = 0.004f;
        public const float DefaultHumLevel = 0.003f;
        public const float DefaultFadeSeconds = 1.5f;

        readonly Random random;
        readonly float hissLevel;
        readonly float humLevel;
        readonly float fadeSeconds;

        double humPhase;
        float level;
        float target;

        public LineNoise(Random random, float hissLevel = DefaultHissLevel, float humLevel = DefaultHumLevel,
            float fadeSeconds = DefaultFadeSeconds)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            this.hissLevel = hissLevel;
            this.humLevel = humLevel;
            this.fadeSeconds = fadeSeconds > 0f ? fadeSeconds : DefaultFadeSeconds;
        }

        /// <summary>지금 섞이는 정도(0~1).</summary>
        public float Level => level;

        public bool On => target > 0f;

        /// <summary>잡음을 서서히 켜거나 끈다.</summary>
        public void SetOn(bool on) => target = on ? 1f : 0f;

        /// <summary>샘플 하나를 만든다. sampleRate는 출력 샘플 속도.</summary>
        public float Next(float sampleRate)
        {
            float step = 1f / (fadeSeconds * sampleRate);
            if (level < target) level = Math.Min(target, level + step);
            else if (level > target) level = Math.Max(target, level - step);

            if (level <= 0f) return 0f;

            humPhase += 2 * Math.PI * HumHz / sampleRate;
            if (humPhase > 2 * Math.PI) humPhase -= 2 * Math.PI;

            float hiss = (float)(random.NextDouble() * 2 - 1) * hissLevel;
            float hum = (float)Math.Sin(humPhase) * humLevel;
            return (hiss + hum) * level;
        }
    }
}
