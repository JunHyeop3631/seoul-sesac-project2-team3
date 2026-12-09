using System;
using System.Collections.Generic;

namespace Game.Audio.Phone
{
    /// <summary>
    /// C5 수화기 음질. 24kHz 음성 조각을 받는 대로 이어 붙여, 전화기 너머 소리로 바꿔 내보낸다.
    /// <see cref="Push"/>는 음성을 받는 쪽이, <see cref="Fill"/>은 소리를 내보내는 쪽이 부른다.
    /// 둘이 다른 스레드여도 된다.
    /// </summary>
    public sealed class PhoneVoiceOutput
    {
        public const int SourceRate = 24000;

        readonly object gate = new object();
        readonly PcmJoiner joiner = new PcmJoiner();
        readonly TelephoneFilter filter = new TelephoneFilter(SourceRate);
        readonly List<float> scratch = new List<float>();
        readonly Queue<float> queue = new Queue<float>();
        readonly LineNoise noise;

        // 내보내는 속도가 24kHz와 다를 때 앞뒤 샘플 사이를 이어 준다.
        float from, to;
        bool fromIsVoice, toIsVoice;
        double position;
        float volume = 1f;

        public PhoneVoiceOutput(LineNoise noise)
        {
            this.noise = noise ?? throw new ArgumentNullException(nameof(noise));
        }

        /// <summary>목소리 크기. 0~1. 밖에서 넣어 준다(설정의 상대 목소리).</summary>
        public float Volume
        {
            get { lock (gate) return volume; }
            set { lock (gate) volume = Math.Clamp(value, 0f, 1f); }
        }

        /// <summary>아직 내보낼 상대 음성이 남아 있는지.</summary>
        public bool Busy
        {
            get { lock (gate) return queue.Count > 0 || fromIsVoice || toIsVoice; }
        }

        /// <summary>통화를 시작한다. AI 음성 통화면 회선 잡음을 켠다. 가짜 대화 통화에는 잡음이 없다.</summary>
        public void BeginCall(bool lineNoise)
        {
            lock (gate) Clear();
            noise.SetOn(lineNoise);
        }

        /// <summary>통화를 끝낸다. 남은 음성은 바로 비우고 회선 잡음은 서서히 사라진다.</summary>
        public void EndCall()
        {
            lock (gate) Clear();
            noise.SetOn(false);
        }

        /// <summary>남은 음성을 즉시 비운다(끼어들기).</summary>
        public void Flush()
        {
            lock (gate) Clear();
        }

        /// <summary>24kHz 16비트 PCM 조각을 넣는다.</summary>
        public void Push(byte[] pcm)
        {
            Push(pcm, 0, pcm == null ? 0 : pcm.Length);
        }

        public void Push(byte[] pcm, int offset, int count)
        {
            lock (gate)
            {
                scratch.Clear();
                joiner.Push(pcm, offset, count, scratch);
                for (int i = 0; i < scratch.Count; i++) queue.Enqueue(filter.Process(scratch[i]));
            }
        }

        /// <summary>내보낼 소리로 버퍼를 채운다. 모든 채널에 같은 소리가 들어간다.</summary>
        public void Fill(float[] buffer, int channels, int outputRate)
        {
            if (buffer == null || channels <= 0 || outputRate <= 0) return;

            double step = (double)SourceRate / outputRate;
            lock (gate)
            {
                for (int i = 0; i + channels <= buffer.Length; i += channels)
                {
                    float sample = (NextVoice(step) + noise.Next(outputRate)) * volume;
                    for (int c = 0; c < channels; c++) buffer[i + c] = sample;
                }
            }
        }

        float NextVoice(double step)
        {
            if (!fromIsVoice && !toIsVoice && queue.Count == 0) return 0f;

            float value = from + (to - from) * (float)position;
            position += step;
            while (position >= 1.0)
            {
                position -= 1.0;
                from = to;
                fromIsVoice = toIsVoice;
                if (queue.Count > 0)
                {
                    to = queue.Dequeue();
                    toIsVoice = true;
                }
                else
                {
                    to = 0f;
                    toIsVoice = false;
                }
            }
            return value;
        }

        void Clear()
        {
            queue.Clear();
            joiner.Reset();
            filter.Reset();
            from = 0f;
            to = 0f;
            fromIsVoice = false;
            toIsVoice = false;
            position = 0.0;
        }
    }
}
