using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Prototype.Voice
{
    // 마이크를 계속 열어 두고 말소리를 감지한다. 버튼 없이 실제 통화처럼 말하고 멈추면 한 마디가 끝난다.
    // 상대 목소리가 스피커에서 나오는 동안에는 더 큰 소리만 말로 친다(스피커 소리가 다시 들어가는 걸 막음).
    // 마이크 설정 창에서 고른 값. PlayerPrefs 에 남아서 다음 실행에도 유지된다.
    public static class MicPrefs
    {
        public const float MinGain = 1f, MaxGain = 6f;
        public static string Device
        {
            get => PlayerPrefs.GetString("mic.device", "");
            set { PlayerPrefs.SetString("mic.device", value ?? ""); PlayerPrefs.Save(); }
        }
        public static float Gain
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat("mic.gain", 1f), MinGain, MaxGain);
            set { PlayerPrefs.SetFloat("mic.gain", Mathf.Clamp(value, MinGain, MaxGain)); PlayerPrefs.Save(); }
        }
        // 0 둔감 ~ 1 민감. 0.5 가 기본값
        public static float Sensitivity
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat("mic.sens", 0.5f));
            set { PlayerPrefs.SetFloat("mic.sens", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }
        // 감도에 따라 문턱값에 곱하는 배수. 민감할수록 작아진다(0.35 ~ 2.0)
        public static float ThresholdScale => Mathf.Pow(2f, Mathf.Lerp(1f, -1.5f, Sensitivity));
    }

    public class MicVad : MonoBehaviour
    {
        public float minThreshold = 0.012f;    // 이보다 작은 소리는 말로 보지 않음 (RMS)
        public float noiseRatio = 3.2f;         // 주변 소음 대비 몇 배여야 말인지
        public float playbackThreshold = 0.06f; // 상대가 말하는 동안 말로 치는 최소 크기
        public float startTime = 0.08f;         // 이만큼 이어져야 말 시작
        public float endSilence = 0.8f;         // 이만큼 조용하면 한 마디 끝
        public float minUtterance = 0.35f;      // 이보다 짧으면 기침이나 잡음으로 보고 버림
        public float maxUtterance = 20f;
        public float preRoll = 0.3f;

        public bool Listening { get; set; }
        public bool AllowBargeIn { get; set; } = true;
        public Func<bool> OutputBusy;           // 상대 목소리가 나오는 중인지

        public int Rate { get; private set; }
        public bool Speaking { get; private set; }
        public float Level { get; private set; }
        public string Device { get; private set; }
        public string Error { get; private set; }
        public bool Running => clip != null;
        public float Threshold { get; private set; } = 0.012f; // 지금 말로 치는 최소 크기

        public event Action SpeechStarted;
        public event Action<float[], int> SpeechEnded; // 한 마디 전체(마이크 샘플레이트)
        public event Action SpeechCancelled;

        AudioClip clip;
        int readPos;
        float[] tmp = new float[0];
        float noise = 0.006f;
        int frame;                 // 20ms 단위 샘플 수
        readonly List<float> pending = new List<float>();
        readonly Queue<float[]> pre = new Queue<float[]>();
        readonly List<float> utter = new List<float>();
        float loudFor, quietFor, spokenFor;

        public bool Begin()
        {
            if (clip != null) return true;
            if (Microphone.devices.Length == 0) { Error = "마이크가 없음"; return false; }
            Device = PickDevice();
            if (Device == null) { Error = "마이크가 없음"; return false; }
            Microphone.GetDeviceCaps(Device, out int min, out int max);
            Rate = (max == 0 || (min <= 48000 && 48000 <= max)) ? 48000 : max;
            clip = Microphone.Start(Device, true, 2, Rate);
            if (clip == null) { Error = "마이크를 열 수 없음"; return false; }
            Rate = clip.frequency;
            frame = Rate / 50;
            readPos = 0;
            Error = null;
            return true;
        }

        // 설정에 이름 일부가 있으면 그 장치, 없으면 캡처 카드나 가상 장치를 건너뛴 첫 마이크
        public bool Restart()
        {
            Stop();
            return Begin();
        }

        public static string AutoDevice()
        {
            var devs = Microphone.devices;
            if (devs.Length == 0) return null;
            string[] skip = { "HDMI", "Elgato", "Steam", "Virtual", "VB-Audio", "Cable", "Capture" };
            foreach (var d in devs)
            {
                bool bad = false;
                foreach (var k in skip) if (d.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) { bad = true; break; }
                if (!bad) return d;
            }
            return devs[0];
        }

        static string PickDevice()
        {
            var devs = Microphone.devices;
            var chosen = MicPrefs.Device;
            if (chosen.Length > 0)
                foreach (var d in devs) if (d == chosen) return d;
            var want = AiSettings.Str("micDevice", "");
            if (want.Length > 0)
                foreach (var d in devs) if (d.IndexOf(want, StringComparison.OrdinalIgnoreCase) >= 0) return d;
            return AutoDevice();
        }

        public void Stop()
        {
            if (clip != null) Microphone.End(Device);
            clip = null;
            Level = 0f;
            Reset();
        }

        void Reset()
        {
            Speaking = false;
            pending.Clear(); pre.Clear(); utter.Clear();
            loudFor = quietFor = spokenFor = 0f;
        }

        void OnDisable() => Stop();

        void Update()
        {
            if (clip == null) return;
            int pos = Microphone.GetPosition(Device);
            if (pos < 0 || pos == readPos) return;
            int count = pos > readPos ? pos - readPos : clip.samples - readPos + pos;
            if (tmp.Length < count) tmp = new float[count];
            if (pos > readPos) clip.GetData(tmp, readPos);
            else
            {
                var a = new float[clip.samples - readPos];
                clip.GetData(a, readPos);
                var b = new float[pos];
                if (pos > 0) clip.GetData(b, 0);
                Array.Copy(a, tmp, a.Length);
                Array.Copy(b, 0, tmp, a.Length, b.Length);
            }
            readPos = pos;
            for (int i = 0; i < count; i++) pending.Add(tmp[i]);
            while (pending.Count >= frame)
            {
                var f = pending.GetRange(0, frame).ToArray();
                pending.RemoveRange(0, frame);
                Process(f);
            }
        }

        void Process(float[] f)
        {
            float gain = MicPrefs.Gain;
            if (gain != 1f) for (int i = 0; i < f.Length; i++) f[i] = Mathf.Clamp(f[i] * gain, -1f, 1f);
            double sum = 0;
            for (int i = 0; i < f.Length; i++) sum += f[i] * f[i];
            float rms = (float)Math.Sqrt(sum / f.Length);
            Level = Mathf.Lerp(Level, rms, 0.5f);
            float dt = f.Length / (float)Rate;

            bool busy = OutputBusy != null && OutputBusy();
            float scale = MicPrefs.ThresholdScale;
            float th = Mathf.Max(minThreshold * scale, noise * noiseRatio * Mathf.Lerp(1f, scale, 0.5f));
            Threshold = th;
            if (busy) th = AllowBargeIn ? Mathf.Max(th, playbackThreshold) : float.MaxValue;
            bool loud = rms > th;

            if (!Speaking)
            {
                // 조용할 때만 주변 소음을 천천히 따라간다
                if (!loud && !busy) noise = Mathf.Lerp(noise, rms, 0.02f);
                pre.Enqueue(f);
                while (pre.Count * dt > preRoll) pre.Dequeue();
                loudFor = loud ? loudFor + dt : 0f;
                if (Listening && loudFor >= startTime)
                {
                    Speaking = true;
                    utter.Clear();
                    foreach (var p in pre) utter.AddRange(p);
                    pre.Clear();
                    quietFor = 0f;
                    spokenFor = loudFor;
                    SpeechStarted?.Invoke();
                }
                return;
            }

            utter.AddRange(f);
            if (rms > th * 0.6f) { quietFor = 0f; spokenFor += dt; }
            else quietFor += dt;

            if (!Listening) { Speaking = false; utter.Clear(); SpeechCancelled?.Invoke(); return; }
            if (quietFor >= endSilence || utter.Count / (float)Rate >= maxUtterance)
            {
                Speaking = false;
                var all = utter.ToArray();
                utter.Clear();
                if (spokenFor < minUtterance) SpeechCancelled?.Invoke();
                else SpeechEnded?.Invoke(TrimTail(all), Rate);
            }
        }

        float[] TrimTail(float[] a)
        {
            // 끝의 무음은 대부분 잘라 낸다 (0.2초만 남김)
            int cut = Mathf.Max(0, (int)((quietFor - 0.2f) * Rate));
            if (cut <= 0 || cut >= a.Length) return a;
            var r = new float[a.Length - cut];
            Array.Copy(a, r, r.Length);
            return r;
        }

        // ---------- 변환 도우미 ----------

        public static float[] Resample(float[] src, int srcRate, int dstRate)
        {
            if (srcRate == dstRate) return src;
            int n = (int)((long)src.Length * dstRate / srcRate);
            var dst = new float[n];
            double step = srcRate / (double)dstRate;
            for (int i = 0; i < n; i++)
            {
                double p = i * step;
                int k = (int)p;
                float t = (float)(p - k);
                float a = src[Math.Min(k, src.Length - 1)], b = src[Math.Min(k + 1, src.Length - 1)];
                dst[i] = a + (b - a) * t;
            }
            return dst;
        }

        public static byte[] ToPcm16(float[] s)
        {
            var b = new byte[s.Length * 2];
            for (int i = 0; i < s.Length; i++)
            {
                short v = (short)Mathf.Clamp(Mathf.RoundToInt(s[i] * 32767f), -32768, 32767);
                b[i * 2] = (byte)(v & 0xff);
                b[i * 2 + 1] = (byte)((v >> 8) & 0xff);
            }
            return b;
        }

        public static byte[] ToWav(float[] s, int rate)
        {
            var pcm = ToPcm16(s);
            var ms = new System.IO.MemoryStream();
            var w = new System.IO.BinaryWriter(ms);
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + pcm.Length);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            w.Write(pcm.Length);
            w.Write(pcm);
            w.Flush();
            return ms.ToArray();
        }
    }
}
