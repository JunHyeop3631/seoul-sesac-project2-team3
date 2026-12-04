using System;
using System.Collections;
using System.Threading.Tasks;
using Game.Prototype.Voice;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Prototype
{
    public enum CallPhase { Idle, Ringing, InCall, Ended }

    // 기획서 10장 계약 3: 통화 이벤트. UI, 사운드, 실장님, TV는 이 이벤트만 듣는다.
    public static class CallEvents
    {
        public static event Action<CallPhase> PhaseChanged;
        public static event Action<bool, string> Line;          // (플레이어 여부, 문장). 시스템 안내는 Line(false, "[...]")
        public static event Action<float, float> StateChanged;  // 신뢰도, 기분
        public static event Action<int> StageChanged;
        public static event Action<string> InfoRevealed;
        public static event Action<string> HungUp;              // 이유
        public static event Action<string, long> TransferPromised; // 승인번호, 금액
        public static event Action Waiting;                     // 상대가 말하는 중
        public static event Action<char> KeyPressed;            // 다이얼 버튼

        internal static void RaisePhase(CallPhase p) => PhaseChanged?.Invoke(p);
        internal static void RaiseLine(bool player, string t) => Line?.Invoke(player, t);
        internal static void RaiseState(float t, float m) => StateChanged?.Invoke(t, m);
        internal static void RaiseStage(int s) => StageChanged?.Invoke(s);
        internal static void RaiseInfo(string s) => InfoRevealed?.Invoke(s);
        internal static void RaiseHungUp(string r) => HungUp?.Invoke(r);
        internal static void RaiseTransfer(string c, long a) => TransferPromised?.Invoke(c, a);
        internal static void RaiseWaiting() => Waiting?.Invoke();
        public static void RaiseKey(char c) => KeyPressed?.Invoke(c);

        // 도메인 리로드를 끈 설정에서도 이전 플레이의 구독자가 남지 않게 한다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            PhaseChanged = null; Line = null; StateChanged = null; StageChanged = null; InfoRevealed = null;
            HungUp = null; TransferPromised = null; Waiting = null; KeyPressed = null;
        }
    }

    public class CallController : MonoBehaviour, IVoiceEvents
    {
        public static CallController I { get; private set; }

        public float maxDelta = 20f;           // 한 턴 증감 상한
        public Vector2 ringSeconds = new Vector2(2.2f, 4.0f);

        public CallPhase Phase { get; private set; }
        public CallState State { get; private set; }
        public bool Busy { get; private set; }   // 상대가 말하는 중
        public float CallSeconds { get; private set; }
        public IDialogueModule Module = new MockDialogue();

        // 실시간 음성 통화 (A Claude+ElevenLabs, B OpenAI, C Gemini). Mock 이면 기존 글자 대화.
        public VoiceMode Mode;
        public bool micEnabled = true;   // 자동 점검 때는 끔
        public bool Live => pipe != null;
        public float LastLatency { get; private set; }
        public string VoiceStatus
        {
            get
            {
                if (pipe == null || Phase != CallPhase.InCall) return null;
                if (mic != null && mic.Speaking) return "듣는 중";
                if (voiceOut != null && voiceOut.Busy) return "상대가 말하는 중";
                if (Busy) return "상대가 생각하는 중";
                return mic != null && mic.Error != null ? mic.Error : "말씀하세요";
            }
        }
        public float MicLevel => mic != null ? mic.Level : 0f;
        public PhoneVoiceOut VoiceOut => voiceOut;
        public MicVad Mic => mic;
        // 통화 중이라 마이크를 쓰고 있는지 (설정 창이 마음대로 끄면 안 됨)
        public bool MicInUse => pipe != null && Phase == CallPhase.InCall;

        VoicePipeline pipe;
        MicVad mic;
        PhoneVoiceOut voiceOut;
        (float[] samples, int rate)? queuedAudio;
        bool hangingUp;

        void Awake()
        {
            I = this;
            // 다른 창을 보고 있어도 통화와 음성 처리가 멈추지 않게 한다
            Application.runInBackground = true;
            Mode = AiSettings.DefaultMode;
            MainThread.Ensure();
            var go = new GameObject("PhoneVoice");
            go.transform.SetParent(transform, false);
            go.AddComponent<AudioSource>();
            voiceOut = go.AddComponent<PhoneVoiceOut>();
            mic = go.AddComponent<MicVad>();
            mic.OutputBusy = () => voiceOut.Busy;
            mic.SpeechStarted += OnMicStart;
            mic.SpeechEnded += OnMicEnd;
        }

        void OnDestroy() => ClosePipe();

        void Update()
        {
            if (Phase == CallPhase.InCall) CallSeconds += Time.deltaTime;
        }


        void SetPhase(CallPhase p)
        {
            Phase = p;
            CallEvents.RaisePhase(p);
        }

        public void Dial(string number)
        {
            if (Phase == CallPhase.Ringing || Phase == CallPhase.InCall) return;
            StopAllCoroutines();
            var digits = ProtoDatabase.Digits(number);
            var p = ProtoGame.I.Db.FindByPhone(digits);
            StartCoroutine(RingRoutine(p, digits));
        }

        IEnumerator RingRoutine(Persona p, string digits)
        {
            State = null;
            CallSeconds = 0f;
            SetPhase(CallPhase.Ringing);
            if (p == null)
            {
                yield return new WaitForSeconds(1.2f);
                CallEvents.RaiseLine(false, "[지금 거신 번호는 없는 번호입니다]");
                End("없는 번호");
                yield break;
            }
            if (!p.answers)
            {
                yield return new WaitForSeconds(9f);
                CallEvents.RaiseLine(false, "[연결이 되지 않아 음성사서함으로 넘어갑니다]");
                End("받지 않음");
                yield break;
            }
            // 신호가 가는 동안 AI 쪽 연결을 미리 열어 둔다
            Task connect = null;
            if (Mode != VoiceMode.Mock)
            {
                if (!AiSettings.HasKeys(Mode))
                    CallEvents.RaiseLine(false, $"[AI 키 없음({AiSettings.MissingKeys(Mode)}). {AiSettings.KeysHint} 파일을 만들면 AI 통화가 됨. 지금은 가짜 모드로 받음]");
                else
                {
                    pipe = VoicePipeline.Create(Mode, p, this, voiceOut);
                    connect = pipe.Connect();
                }
            }
            float until = Time.time + Random.Range(ringSeconds.x, ringSeconds.y);
            while (Time.time < until || (connect != null && !connect.IsCompleted && Time.time < until + 8f)) yield return null;
            if (connect != null && (!connect.IsCompleted || connect.IsFaulted))
            {
                var why = connect.IsFaulted ? connect.Exception.GetBaseException().Message : "시간 초과";
                Debug.LogWarning($"[Voice] 연결 실패: {why}");
                CallEvents.RaiseLine(false, $"[{AiSettings.ModeLabel(Mode)} 연결 실패, 가짜 모드로 받음: {why}]");
                ClosePipe();
            }

            int tier = Difficulty.Current;
            State = new CallState { Persona = p, Tier = tier, Trust = Mathf.Clamp(Difficulty.StartTrust(tier, p.startTrust), 0f, 100f), Mood = p.startMood };
            hangingUp = false;
            queuedAudio = null;
            SetPhase(CallPhase.InCall);
            CallEvents.RaiseStage(State.Stage);
            CallEvents.RaiseState(State.Trust, State.Mood);
            if (pipe == null)
            {
                Say(false, Module.Greeting(State));
                yield break;
            }
            voiceOut.LineOpen = true;
            Busy = true;
            pipe.Answer(Module.Greeting(State));
            mic.AllowBargeIn = AiSettings.Bool("bargeIn", true);
            mic.Listening = true;
            if (micEnabled && !mic.Begin()) CallEvents.RaiseLine(false, $"[{mic.Error}. 글자로 말할 수 있음]");
        }

        // ---------- 실시간 음성 ----------

        TurnContext Snapshot()
        {
            var s = State;
            if (s.Stage == 4 && string.IsNullOrEmpty(s.PendingCode))
                s.PendingCode = Random.Range(1000, 10000).ToString();
            var c = new TurnContext { Persona = s.Persona, Trust = s.Trust, Mood = s.Mood, Stage = s.Stage, Code = s.PendingCode, Tier = s.Tier, TransferGate = StageRules.Transfer(s.Tier) };
            c.Log.AddRange(s.Log);
            return c;
        }

        void OnMicStart()
        {
            // 상대가 말하는 도중에 끼어들면 상대 목소리를 멈춘다
            if (pipe != null && voiceOut.Busy && !hangingUp) pipe.Interrupt();
        }

        void OnMicEnd(float[] samples, int rate)
        {
            if (pipe == null || Phase != CallPhase.InCall || hangingUp) return;
            if (Busy) { queuedAudio = (samples, rate); return; }
            Busy = true;
            CallEvents.RaiseWaiting();
            pipe.PlayerAudio(samples, rate, Snapshot());
        }

        public void OnPlayerHeard(string text)
        {
            if (pipe == null || Phase != CallPhase.InCall) return;
            if (string.IsNullOrWhiteSpace(text)) { Busy = false; RunQueued(); return; }
            Say(true, text.Trim());
        }

        public void OnVictimSaid(string text)
        {
            if (pipe == null || Phase != CallPhase.InCall || string.IsNullOrWhiteSpace(text)) return;
            Say(false, text);
            // 첫마디는 판정이 없으므로 여기서 차례를 넘긴다
            if (State.Turns == 0 && State.Log.Count == 1) Busy = false;
        }

        public void OnVerdict(string playerLine, VictimReply reply)
        {
            if (pipe == null || Phase != CallPhase.InCall) return;
            Busy = false;
            if (!string.IsNullOrWhiteSpace(playerLine)) Apply(State, playerLine, reply, false);
            if (Phase == CallPhase.InCall && !hangingUp) RunQueued();
        }

        public void OnVoiceError(string message)
        {
            if (Phase != CallPhase.InCall && Phase != CallPhase.Ringing) return;
            CallEvents.RaiseLine(false, $"[연결 문제: {message}]");
            Busy = false;
        }

        public void OnLatency(float seconds) => LastLatency = seconds;

        void RunQueued()
        {
            if (queuedAudio == null || Busy) return;
            var q = queuedAudio.Value;
            queuedAudio = null;
            OnMicEnd(q.samples, q.rate);
        }

        IEnumerator HangUpAfterSpeech()
        {
            hangingUp = true;
            mic.Listening = false;
            float t = 0f;
            while (voiceOut.Busy && t < 15f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.3f);
            End("상대가 끊음");
        }

        void ClosePipe()
        {
            pipe?.Close();
            pipe = null;
            if (mic != null) { mic.Listening = false; mic.Stop(); }
            if (voiceOut != null) { voiceOut.Clear(); voiceOut.LineOpen = false; }
        }

        void Say(bool player, string text)
        {
            State?.Log.Add((player, text));
            CallEvents.RaiseLine(player, text);
        }

        public bool Speak(string line)
        {
            line = line?.Trim();
            if (Phase != CallPhase.InCall || Busy || hangingUp || string.IsNullOrEmpty(line)) return false;
            if (pipe != null)
            {
                var ctx = Snapshot();
                Say(true, line);
                Busy = true;
                CallEvents.RaiseWaiting();
                pipe.PlayerText(line, ctx);
                return true;
            }
            Say(true, line);
            StartCoroutine(RespondRoutine(line));
            return true;
        }

        IEnumerator RespondRoutine(string line)
        {
            Busy = true;
            CallEvents.RaiseWaiting();
            var s = State;
            if (s.Stage == 4 && string.IsNullOrEmpty(s.PendingCode))
                s.PendingCode = Random.Range(1000, 10000).ToString();

            VictimReply reply = default;
            bool got = false;
            yield return Module.Respond(s, line, r => { reply = r; got = true; });
            Busy = false;
            if (!got || Phase != CallPhase.InCall || State != s) yield break;
            Apply(s, line, reply);
        }

        void Apply(CallState s, string line, VictimReply r, bool speak = true)
        {
            s.Turns++;
            s.LastPlayerLine = line;

            // 게임이 수치를 검증한다: 찾지 않은 단서는 인정하지 않고, 증감 폭을 자른다.
            float dT = r.TrustDelta;
            if (r.UsedClues != null && r.UsedClues.Length > 0)
            {
                int found = 0;
                foreach (var id in r.UsedClues)
                {
                    if (ProtoGame.I.Clues.Contains(id)) { s.UsedClues.Add(id); found++; }
                }
                if (found < r.UsedClues.Length)
                    dT -= r.ClueBonus * (r.UsedClues.Length - found) / r.UsedClues.Length;
            }
            dT = Difficulty.TrustDelta(s.Tier, s.Trust, Mathf.Clamp(dT, -maxDelta, maxDelta));
            dT = Mathf.Clamp(dT, -maxDelta, Difficulty.MaxGain(s.Tier, maxDelta) * 1.25f);
            float dM = Mathf.Clamp(r.MoodDelta, -maxDelta, maxDelta);
            s.Trust = Mathf.Clamp(s.Trust + dT, 0f, 100f);
            s.Mood = Mathf.Clamp(s.Mood + dM, 0f, 100f);

            if (speak) Say(false, r.Text);
            CallEvents.RaiseState(s.Trust, s.Mood);

            if (r.Action == VictimAction.HangUp)
            {
                if (pipe != null) StartCoroutine(HangUpAfterSpeech());
                else End("상대가 끊음");
                return;
            }

            var kind = LineClassifier.Classify(line, s.Persona);
            if (s.Stage == 4)
            {
                // 송금은 모듈이 응했다고 하고, 게임 규칙도 통과해야 인정한다.
                bool gate = s.Trust >= StageRules.Transfer(s.Tier) || (s.Panic && s.Trust >= StageRules.PanicTransfer(s.Tier));
                if (r.Action == VictimAction.Comply && gate && !string.IsNullOrEmpty(s.PendingCode) && ProtoGame.I.Pending == null)
                {
                    ProtoGame.I.Pending = new ProtoGame.PendingTransfer { code = s.PendingCode, amount = s.Persona.amount, victim = s.Persona };
                    CallEvents.RaiseTransfer(s.PendingCode, s.Persona.amount);
                }
            }
            else if (StageRules.CanAdvance(s.Stage, s.Trust, s.Mood, kind, s.Tier))
            {
                if (s.Stage == 3) CallEvents.RaiseInfo($"{s.Persona.bank} 계좌 보유");
                s.Stage++;
                CallEvents.RaiseStage(s.Stage);
            }
        }

        public void HangUp()
        {
            if (Phase == CallPhase.Ringing || Phase == CallPhase.InCall)
            {
                StopAllCoroutines();
                Busy = false;
                End("내가 끊음");
            }
        }

        void End(string reason)
        {
            ClosePipe();
            hangingUp = false;
            Busy = false;
            SetPhase(CallPhase.Ended);
            CallEvents.RaiseHungUp(reason);
        }
    }
}
