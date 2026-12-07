using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace Game.Prototype
{
    // 어디서든 효과음을 부르는 짧은 입구
    public static class ProtoSfx
    {
        public static void Click() => Play("click", 0.5f);
        public static void Play(string key, float volume = 1f) { if (ProtoAudio.I != null) ProtoAudio.I.Play(key, volume); }
        public static void PlayAt(string key, Vector3 pos, float volume = 1f) { if (ProtoAudio.I != null) ProtoAudio.I.PlayAt(key, pos, volume); }
    }

    // 사운드 연결. 클립은 씬 빌더가 Audio 폴더를 훑어 이름(키)과 함께 넣어 둔다.
    // 키 규칙: 파일 이름에서 확장자를 뺀 것. 'type_01', 'type_02' 처럼 번호가 붙으면 'type' 으로 불러 무작위로 고른다.
    public class ProtoAudio : MonoBehaviour
    {
        public static ProtoAudio I { get; private set; }

        [Serializable]
        public class Entry
        {
            public string key;
            public AudioClip clip;
            public float volume = 1f;
        }

        public List<Entry> clips = new List<Entry>();

        [Header("소리 나는 위치")]
        public Transform phone;
        public Transform tv;
        public Transform computer;
        public Transform[] coworkerSpots;

        [Header("배경 루프")]
        public string[] ambientLoops = { "office_murmur_loop", "fluorescent_hum_loop", "room_tone_loop", "keyboard_distant_loop" };
        public float[] ambientVolumes = { 0.32f, 0.10f, 0.22f, 0.16f };

        readonly Dictionary<string, List<Entry>> map = new Dictionary<string, List<Entry>>();
        AudioSource ui, ringSource;
        readonly List<AudioSource> pool = new List<AudioSource>();
        readonly List<(AudioSource src, float baseVolume)> ambient = new List<(AudioSource, float)>();
        float ambientScale = 1f, ambientDuck = 1f;

        // 설정의 사무실 소리 볼륨(서브 12장)
        public void SetAmbientScale(float k) { ambientScale = Mathf.Clamp01(k); RefreshAmbient(); }

        // 정전처럼 사무실 소리를 잠깐 죽인다
        public void DuckAmbient(float k) { ambientDuck = Mathf.Clamp01(k); RefreshAmbient(); }

        void RefreshAmbient()
        {
            foreach (var (src, v) in ambient) if (src != null) src.volume = v * ambientScale * ambientDuck;
        }

        // 효과음 파일이 없을 때 쓰는 짧은 합성음(사내 방송 차임 등)
        public void PlayClip(AudioClip clip, float volume = 1f)
        {
            if (clip != null) ui.PlayOneShot(clip, volume);
        }
        bool typingHooked;

        void Awake()
        {
            I = this;
            foreach (var e in clips)
            {
                if (e.clip == null || string.IsNullOrEmpty(e.key)) continue;
                Index(e.key.ToLowerInvariant(), e);
                var stem = Stem(e.key.ToLowerInvariant());
                if (stem != e.key.ToLowerInvariant()) Index(stem, e);
            }
            ui = gameObject.AddComponent<AudioSource>();
            ui.playOnAwake = false;
            ui.spatialBlend = 0f;

            ringSource = NewSource(phone, true);
            ringSource.loop = true;

            for (int i = 0; i < ambientLoops.Length; i++)
            {
                var c = Find(ambientLoops[i]);
                if (c == null) continue;
                Transform anchor = null;
                var s = NewSource(anchor, anchor != null);
                s.clip = c.clip;
                s.loop = true;
                s.volume = (i < ambientVolumes.Length ? ambientVolumes[i] : 0.3f) * c.volume;
                s.time = Random.Range(0f, Mathf.Max(0f, c.clip.length - 0.1f));
                s.Play();
                ambient.Add((s, s.volume));
            }
        }

        void Index(string k, Entry e)
        {
            if (!map.TryGetValue(k, out var list)) map[k] = list = new List<Entry>();
            list.Add(e);
        }

        // 'type_03' -> 'type', 'dtmf_5' 는 그대로 둔다(숫자 하나가 의미를 가짐)
        static string Stem(string k)
        {
            if (k.StartsWith("dtmf")) return k;
            int i = k.Length;
            while (i > 0 && char.IsDigit(k[i - 1])) i--;
            while (i > 0 && (k[i - 1] == '_' || k[i - 1] == '-')) i--;
            return i > 0 ? k.Substring(0, i) : k;
        }

        AudioSource NewSource(Transform anchor, bool spatial)
        {
            var go = new GameObject("Audio");
            go.transform.SetParent(anchor != null ? anchor : transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = spatial ? 1f : 0f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 0.5f;
            s.maxDistance = 12f;
            s.dopplerLevel = 0f;
            return s;
        }

        Entry Find(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (!map.TryGetValue(key.ToLowerInvariant(), out var list) || list.Count == 0) return null;
            return list[Random.Range(0, list.Count)];
        }

        public bool Has(string key) => Find(key) != null;

        public void Play(string key, float volume = 1f)
        {
            var e = Find(key);
            if (e == null) return;
            ui.pitch = Random.Range(0.96f, 1.04f);
            ui.PlayOneShot(e.clip, volume * e.volume);
        }

        public void PlayAt(string key, Vector3 pos, float volume = 1f)
        {
            var e = Find(key);
            if (e == null) return;
            AudioSource s = null;
            foreach (var p in pool) if (!p.isPlaying) { s = p; break; }
            if (s == null) { s = NewSource(null, true); pool.Add(s); }
            s.transform.position = pos;
            s.pitch = Random.Range(0.97f, 1.03f);
            s.PlayOneShot(e.clip, volume * e.volume);
        }

        void PlayOn(Transform anchor, string key, float volume)
        {
            if (anchor != null) PlayAt(key, anchor.position, volume);
            else Play(key, volume);
        }

        void OnEnable()
        {
            CallEvents.PhaseChanged += OnPhase;
            CallEvents.KeyPressed += OnKey;
            CallEvents.Line += OnLine;
            CallEvents.TransferPromised += OnTransfer;
            CallEvents.HungUp += OnHungUp;
        }

        void OnDisable()
        {
            CallEvents.PhaseChanged -= OnPhase;
            CallEvents.KeyPressed -= OnKey;
            CallEvents.Line -= OnLine;
            CallEvents.TransferPromised -= OnTransfer;
            CallEvents.HungUp -= OnHungUp;
            if (BossScript.I != null) BossScript.I.Posted -= OnBoss;
            if (ProtoGame.I != null) ProtoGame.I.Success -= OnSuccess;
            if (typingHooked && Keyboard.current != null) Keyboard.current.onTextInput -= OnText;
        }

        void Start()
        {
            if (BossScript.I != null) BossScript.I.Posted += OnBoss;
            if (ProtoGame.I != null) ProtoGame.I.Success += OnSuccess;
            if (Keyboard.current != null) { Keyboard.current.onTextInput += OnText; typingHooked = true; }
            PlayOn(computer, "crt_power_on", 0.35f);
        }

        float nextOffice;

        void Update()
        {
            // 동료 자리에서 가끔 들리는 자판, 종이 소리
            if (Time.time > nextOffice && coworkerSpots != null && coworkerSpots.Length > 0)
            {
                nextOffice = Time.time + Random.Range(4f, 11f);
                var spot = coworkerSpots[Random.Range(0, coworkerSpots.Length)];
                if (spot) PlayAt(Random.value < 0.8f ? "typing_burst" : "paper_shuffle", spot.position, 0.35f);
            }

            // 실제 마우스 버튼을 누를 때 책상 위 마우스 딸깍 소리
            var m = MonitorScreen.I != null ? MonitorScreen.I.RealMouse() : Mouse.current;
            if (m != null && m.leftButton.wasPressedThisFrame && MonitorScreen.I != null && MonitorScreen.I.Hovering)
                Play("click", 0.3f);
        }

        void OnText(char c)
        {
            // 한 글자짜리 자판 소리 파일이 없어서 지금은 소리를 내지 않는다(합성음 금지).
            if (!Win98Desktop.Typing) return;
            if (Has("key_press")) PlayOn(computer, "key_press", 0.4f);
        }

        void OnPhase(CallPhase p)
        {
            switch (p)
            {
                case CallPhase.Ringing:
                    var ring = Find("ringback");
                    if (ring != null) { ringSource.clip = ring.clip; ringSource.volume = 0.5f * ring.volume; ringSource.Play(); }
                    break;
                case CallPhase.InCall:
                    ringSource.Stop();
                    PlayOn(phone, "pickup", 0.8f);
                    break;
                case CallPhase.Ended:
                case CallPhase.Idle:
                    ringSource.Stop();
                    break;
            }
        }

        void OnHungUp(string reason)
        {
            if (reason == "받지 않음") return;
            Play("hangup_busy", 0.5f);
        }

        void OnKey(char c)
        {
            string key = c == '*' ? "dtmf_star" : c == '#' ? "dtmf_hash" : "dtmf_" + c;
            Play(key, 0.35f);
        }

        void OnLine(bool player, string text)
        {
            if (!player && !text.StartsWith("[") && Has("line_click")) Play("line_click", 0.25f);
        }

        void OnTransfer(string code, long amount) => Play("notify", 0.6f);

        void OnBoss(BossScript.Message m)
        {
            if (m.fromBoss) Play("notify", 0.6f);
        }

        void OnSuccess(ProtoGame.Agent a, long amount)
        {
            PlayOn(tv, "tv_alert", a.isPlayer ? 1f : 0.8f);
        }
    }
}
