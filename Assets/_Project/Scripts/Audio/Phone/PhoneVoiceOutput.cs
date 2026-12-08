using System;
using System.Collections.Generic;

namespace Game.Audio.Phone
{
    /// <summary>
    /// C5. 수화기 음질. 받은 음성 조각을 이어 붙여 전화기 소리로 바꾸고, 출력 속도에 맞춰 내준다.
    /// 재생 장치를 모른다. Unity 쪽 어댑터가 Fill을 오디오 스레드에서 부른다.
    /// Push·Flush·EndCall은 다른 스레드에서 불러도 된다.
    /// </summary>
    public sealed class PhoneVoiceOutput
    {
        public const int DefaultSourceRate = 24000;

        readonly object gate = new object();
        readonly int sourceRate;
        readonly PcmJoiner joiner = new PcmJoiner();
        readonly TelephoneFilter filter;
        readonly LineNoise noise;
        readonly Queue<float> pending = new Queue<float>();
        readonly List<float> scratch = new List<float>();

        // 선형 보간 상태
        bool primed;
        float prev;
        float next;
        double frac;

        float volume = 1f;

        public PhoneVoiceOutput(LineNoise noise, int sourceRate = DefaultSourceRate)
        {
            if (sourceRate <= 0) throw new ArgumentOutOfRangeException(nameof(sourceRate));
            this.noise = noise ?? throw new ArgumentNullException(nameof(noise));
            this.sourceRate = sourceRate;
            filter = new TelephoneFilter(sourceRate);
        }

        /// <summary>상대 음성이 나오는 중인지.</summary>
        public bool Busy
        {
            get { lock (gate) return pending.Count > 0 || primed; }
        }

        /// <summary>상대 목소리 크기(0~1). 설정(A22)이 넣어 준다.</summary>
        public float Volume
        {
            get { lock (gate) return volume; }
            set { lock (gate) volume = value < 0f ? 0f : value > 1f ? 1f : value; }
        }

        /// <summary>새 통화가 시작됐다. AI 음성 통화면 회선 잡음을 서서히 깐다.</summary>
        public void BeginCall(bool lineNoise)
        {
            lock (gate)
            {
                ClearVoice();
                noise.SetOn(lineNoise);
            }
        }

        /// <summary>받은 음성 조각(24kHz, 16비트 PCM)을 넣는다.</summary>
        public void Push(byte[] chunk)
        {
            if (chunk == null || chunk.Length == 0) return;
            lock (gate)
            {
                scratch.Clear();
                joiner.Push(chunk, scratch);
                foreach (var s in scratch) pending.Enqueue(filter.Process(s));
            }
        }

        /// <summary>남은 음성을 바로 비운다(끼어들기).</summary>
        public void Flush()
        {
            lock (gate) ClearVoice();
        }

        /// <summary>통화가 끝났다. 남은 음성을 비우고 회선 잡음을 서서히 끈다.</summary>
        public void EndCall()
        {
            lock (gate)
            {
                ClearVoice();
                noise.SetOn(false);
            }
        }

        /// <summary>출력 버퍼를 채운다. data는 채널이 섞인(interleaved) 배열이다.</summary>
        public void Fill(float[] data, int channels, int outputRate)
        {
            if (data == null || channels <= 0 || outputRate <= 0) return;
            double step = (double)sourceRate / outputRate;

            lock (gate)
            {
                for (int i = 0; i + channels - 1 < data.Length; i += channels)
                {
                    float voice = NextVoice(step) * volume;
                    float sample = voice + noise.Next(outputRate);
                    for (int c = 0; c < channels; c++) data[i + c] = sample;
                }
            }
        }

        float NextVoice(double step)
        {
            if (!primed)
            {
                if (pending.Count == 0) return 0f;
                prev = 0f;
                next = pending.Dequeue();
                frac = 0;
                primed = true;
            }

            float value = prev + (next - prev) * (float)frac;
            frac += step;
            while (frac >= 1.0)
            {
                frac -= 1.0;
                prev = next;
                if (pending.Count > 0)
                {
                    next = pending.Dequeue();
                }
                else
                {
                    primed = false; // 다 나왔다
                    break;
                }
            }
            return value;
        }

        void ClearVoice()
        {
            pending.Clear();
            joiner.Reset();
            filter.Reset();
            primed = false;
            frac = 0;
        }
    }
}
