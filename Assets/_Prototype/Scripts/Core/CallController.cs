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
        public static event Action<string> SchemeChanged;       // 플레이어 말에서 판정한 수법이 정해지거나 바뀜
        public static event Action<bool> HoldChanged;           // 통화 대기 시작(true)과 끝(false)

        internal static void RaisePhase(CallPhase p) => PhaseChanged?.Invoke(p);
        internal static void RaiseLine(bool player, string t) => Line?.Invoke(player, t);
        internal static void RaiseState(float t, float m) => StateChanged?.Invoke(t, m);
        internal static void RaiseStage(int s) => StageChanged?.Invoke(s);
        internal static void RaiseInfo(string s) => InfoRevealed?.Invoke(s);
        internal static void RaiseHungUp(string r) => HungUp?.Invoke(r);
        internal static void RaiseTransfer(string c, long a) => TransferPromised?.Invoke(c, a);
        internal static void RaiseWaiting() => Waiting?.Invoke();
        public static void RaiseKey(char c) => KeyPressed?.Invoke(c);
        internal static void RaiseScheme(string s) => SchemeChanged?.Invoke(s);
        internal static void RaiseHold(bool on) => HoldChanged?.Invoke(on);

        // 도메인 리로드를 끈 설정에서도 이전 플레이의 구독자가 남지 않게 한다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics()
        {
            PhaseChanged = null; Line = null; StateChanged = null; StageChanged = null; InfoRevealed = null;
            HungUp = null; TransferPromised = null; Waiting = null; KeyPressed = null;
            SchemeChanged = null; HoldChanged = null;
        }
    }

    public class CallController : MonoBehaviour, IVoiceEvents
    {
        public static CallController I { get; private set; }

        public float maxDelta = 20f;           // 한 턴 증감 상한
        public Vector2 ringSeconds = new Vector2(2.2f, 4.0f);

        [Header("첫마디 판정 (기획서 6-4)")]
        public float nudgeSeconds = 7f;        // 상대 첫마디 뒤 이만큼 아무 말이 없으면 "여보세요?"
        public float silentHangSeconds = 14f;  // 이만큼 지나면 "뭐야" 하고 끊음
        [Header("통화 대기 (기획서 6-4)")]
        public Vector2 holdSeconds = new Vector2(15f, 22f);

        // 플레이어가 입력칸에 글을 적고 있는지. 적는 동안은 첫마디 침묵으로 치지 않는다.
        public static bool PlayerComposing;
        float silent;
        bool nudged;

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
        readonly System.Collections.Generic.Dictionary<string, int> dialCounts = new System.Collections.Generic.Dictionary<string, int>();

        // 딥보이스 앱이 고른 목소리(서브 2장 가족 사칭). 통화마다 따로 고르지 않고 지금 켜 둔 것을 쓴다.
        public static string DeepVoiceFor;        // 페르소나 id
        public static string DeepVoiceQuality;    // low | mid | high
        public static int VoicePreset;            // 목소리 변조기 프리셋(0 원래 목소리)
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
            if (Phase != CallPhase.InCall) return;
            CallSeconds += Time.deltaTime;
            FirstWordWatch();
        }

        // 기획서 6-4 첫마디 판정: 상대가 "여보세요?" 한 뒤 아무 말이 없으면 되묻고, 그래도 없으면 끊는다.
        void FirstWordWatch()
        {
            var s = State;
            if (s == null || s.PlayerSpoke || hangingUp || s.OnHold) return;
            bool waitingForMe = !Busy && (voiceOut == null || !voiceOut.Busy) && (mic == null || !mic.Speaking) && !PlayerComposing;
            if (!waitingForMe) return;
            silent += Time.deltaTime;
            if (!nudged && silent >= nudgeSeconds)
            {
                nudged = true;
                VictimLine("여보세요? 말씀하세요.");
            }
            else if (silent >= silentHangSeconds)
            {
                VictimLine("...뭐야, 장난전화야?");
                StartCoroutine(HangUpAfterSpeech());
            }
        }

        // 판정 없이 상대가 한마디 하는 경우(첫마디 되묻기, 통화 대기). 음성 통화면 목소리로도 낸다.
        void VictimLine(string text)
        {
            Say(false, text);
            if (pipe != null) pipe.SayLine(text);
        }


        void SetPhase(CallPhase p)
        {
            Phase = p;
            CallEvents.RaisePhase(p);
        }

        public void Dial(string number)
        {
            if (Phase == CallPhase.Ringing || Phase == CallPhase.InCall) return;
            if (ProtoGame.I != null && ProtoGame.I.DayOver)
            {
                CallEvents.RaiseLine(false, "[퇴근 시간이 지나 전화를 걸 수 없음]");
                return;
            }
            if (EventDirector.I != null && EventDirector.I.Blackout)
            {
                CallEvents.RaiseLine(false, "[정전. 전화가 먹통이다]");
                return;
            }
            if (DayRecord.NumberBlocked)
            {
                CallEvents.RaiseLine(false, "[발신 번호가 신고 누적으로 차단됨. 퇴근 뒤 실장님에게 새 번호를 받아야 함]");
                ProtoSfx.Play("error", 0.6f);
                return;
            }
            StopAllCoroutines();
            var digits = ProtoDatabase.Digits(number);
            var p = ProtoGame.I.Db.FindByPhone(digits);
            // 서브 7장: 같은 번호로 하루 10통을 넘기면 통마다 위험도 +2
            dialCounts.TryGetValue(digits, out int n);
            dialCounts[digits] = ++n;
            if (n > 10) Campaign.AddRisk(2f, "같은 번호로 너무 많이 걺");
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
            if (p == ProtoGame.I.Db.predecessor)
            {
                // 전임자 번호(서브 5장): 아무도 받지 않는다
                yield return new WaitForSeconds(6f);
                CallEvents.RaiseLine(false, "[전원이 꺼져 있어 음성사서함으로 연결됩니다... 사서함이 가득 찼습니다]");
                Watch.Log("전임자 번호로 발신");
                End("받지 않음");
                yield break;
            }
            if (p.day > DayRecord.Day || (p.decoy && !Campaign.OnRoster(p)))
            {
                yield return new WaitForSeconds(9f);
                CallEvents.RaiseLine(false, "[연결이 되지 않아 음성사서함으로 넘어갑니다]");
                End("받지 않음");
                yield break;
            }
            if (p.needsSms && !DayRecord.SmsClicked.Contains(p.id))
            {
                yield return new WaitForSeconds(9f);
                CallEvents.RaiseLine(false, "[모르는 번호는 받지 않는 사람. 문자 링크를 누른 사람에게만 걸어야 함]");
                End("받지 않음");
                yield break;
            }
            if (DayRecord.Refused.Contains(p.id) && !DayRecord.Reported.Contains(p.id))
            {
                // 알아보고 끊은 사람은 이 번호를 수신 거부해 두었다
                yield return new WaitForSeconds(1.5f);
                CallEvents.RaiseLine(false, "[상대가 이 번호를 수신 거부함. 연결되지 않음]");
                ProtoSfx.Play("error", 0.5f);
                End("수신 거부");
                yield break;
            }
            if (p.answers && !DayRecord.Reported.Contains(p.id) && (DayRecord.Paid.Contains(p.id) || DayRecord.Contacted.Contains(p.id)))
            {
                yield return RecognizedRoutine(p);
                yield break;
            }
            if (!p.answers || DayRecord.Paid.Contains(p.id) || DayRecord.Reported.Contains(p.id))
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
            float start = Difficulty.StartTrust(tier, p.startTrust);
            if (Campaign.Crackdown) start -= 5f;            // 단속 기사가 뜬 날은 다들 의심이 많음(서브 9장)
            if (p.decoy) start += 15f;                       // 역함정: 지나치게 잘 믿어 줌
            State = new CallState { Persona = p, Tier = tier, Trust = Mathf.Clamp(start, 0f, 100f), Mood = p.startMood };
            hangingUp = false;
            queuedAudio = null;
            silent = 0f;
            nudged = false;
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

        // 같은 사람에게 다시 걸었다: 아까 그 목소리를 알아보고 끊는다. 돈을 보낸 사람은 그사이 사기임을 알고 신고한다.
        static readonly string[] RecognizeLines =
        {
            "아까 전화하신 분 맞죠? 목소리 다 기억나요. 다시는 전화하지 마세요.",
            "또 그쪽이에요? 아까 그 얘기면 됐어요. 끊을게요.",
            "방금 그 번호네. 우리 애가 이런 전화 오면 그냥 끊으랬어요.",
        };

        IEnumerator RecognizedRoutine(Persona p)
        {
            yield return new WaitForSeconds(Random.Range(ringSeconds.x, ringSeconds.y));
            bool paid = DayRecord.Paid.Contains(p.id);
            State = new CallState { Persona = p, Tier = Difficulty.Current, Trust = 0f, Mood = p.startMood };
            hangingUp = true;
            SetPhase(CallPhase.InCall);
            CallEvents.RaiseState(State.Trust, State.Mood);
            yield return new WaitForSeconds(0.6f);
            Say(false, paid
                ? "...아까 그분이죠? 은행 갔더니 사기라더라고요. 경찰에 다 말했어요. 이 번호도요."
                : RecognizeLines[Mathf.Abs(p.id.GetHashCode()) % RecognizeLines.Length]);
            yield return new WaitForSeconds(1.6f);
            DayRecord.Refused.Add(p.id);
            if (paid)
            {
                CallEvents.RaiseLine(false, "[돈을 보낸 사람이 목소리를 알아봄. 신고 접수]");
                Campaign.Report(p);
            }
            else
            {
                CallEvents.RaiseLine(false, "[아까 통화한 목소리를 알아봄. 이제 이 번호는 수신 거부]");
                Campaign.AddRisk(3f, p.name + "에게 다시 걺");
            }
            Watch.Log($"{p.name}에게 다시 걸었다가 들킴");
            yield return new WaitForSeconds(0.8f);
            End("상대가 알아봄");
        }

        // ---------- 실시간 음성 ----------

        TurnContext Snapshot()
        {
            var s = State;
            if (s.Stage == 4 && string.IsNullOrEmpty(s.PendingCode))
                s.PendingCode = Random.Range(1000, 10000).ToString();
            PrepareTurn(s);
            var c = new TurnContext { Persona = s.Persona, Trust = s.Trust, Mood = s.Mood, Stage = s.Stage, Code = s.PendingCode, Tier = s.Tier, TransferGate = StageRules.Transfer(s.Tier), Scheme = s.Scheme };
            c.Log.AddRange(s.Log);
            c.Notes = SchemeExtras.Notes(s);
            s.DocJustSent = false;
            return c;
        }

        void OnMicStart()
        {
            // 상대가 말하는 도중에 끼어들면 상대 목소리를 멈춘다
            if (pipe != null && voiceOut.Busy && !hangingUp) pipe.Interrupt();
        }

        void OnMicEnd(float[] samples, int rate)
        {
            if (pipe == null || Phase != CallPhase.InCall || hangingUp || (State != null && State.OnHold)) return;
            if (Busy) { queuedAudio = (samples, rate); return; }
            Busy = true;
            CallEvents.RaiseWaiting();
            pipe.PlayerAudio(samples, rate, Snapshot());
        }

        public void OnPlayerHeard(string text)
        {
            if (pipe == null || Phase != CallPhase.InCall) return;
            if (string.IsNullOrWhiteSpace(text)) { Busy = false; RunQueued(); return; }
            State.PlayerSpoke = true;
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
            if (State.OnHold) return false;
            State.PlayerSpoke = true;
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

        // 턴마다 바뀌는 상황(딥보이스가 어색하게 들렸는지 등)을 미리 정해 둔다. 모델과 게임이 같은 값을 본다.
        void PrepareTurn(CallState s) => SchemeExtras.Prepare(s);

        IEnumerator RespondRoutine(string line)
        {
            Busy = true;
            PrepareTurn(State);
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
            ApplyScheme(s, line, r);
            // 서브 기획 수법 규칙(뉴스, 역할 교대, 딥보이스, 납치 시간 제한, 역함정, 스캠 베이터). 게임이 정하는 몫이라 따로 더한다.
            var extra = SchemeExtras.Apply(s, line, ref r, pipe == null);
            s.Trust = Mathf.Clamp(s.Trust + dT + extra.trust, 0f, 100f);
            s.Mood = Mathf.Clamp(s.Mood + dM + extra.mood, 0f, 100f);

            if (speak) Say(false, r.Text);
            CallEvents.RaiseState(s.Trust, s.Mood);

            if (extra.sting)
            {
                StartCoroutine(StingRoutine(s));
                return;
            }
            if (r.Action == VictimAction.HangUp)
            {
                // 신뢰가 바닥인 채로 끊으면 신고한 것으로 본다(서브 7장)
                if (s.Trust < 30f || extra.report) Campaign.Report(s.Persona);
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
                // 정보 획득이 끝나면 상대가 통장을 찾으러 잠깐 자리를 비운다(한 통화에 한 번)
                if (s.Stage == 4 && !s.Held) StartCoroutine(HoldRoutine(s));
            }
        }

        // 기획서 메인 6-3, 6-10: 플레이어 말에서 수법을 판정하고, 처음 판정될 때 그 사람에게 안 맞으면 신뢰를 깎는다.
        void ApplyScheme(CallState s, string line, VictimReply r)
        {
            string heard = SchemeRules.Normalize(r.Scheme);
            if (heard == null && pipe != null) heard = LineClassifier.DetectScheme(line);   // AI가 판정을 못 줬을 때만 낱말로 보충
            if (heard == null || heard == s.Scheme) return;
            // 카드 배송 사칭은 정해진 순서대로 신분이 바뀌는 수법이라, 수사관으로 넘어가도 같은 수법으로 본다(서브 2장)
            if (s.Scheme == SchemeRules.Card && (heard == SchemeRules.Prosecutor || heard == SchemeRules.Other)) return;
            bool first = s.Scheme == null;
            s.Scheme = heard;
            if (first && heard != SchemeRules.Other && !string.IsNullOrEmpty(s.Persona.scheme) && heard != s.Persona.scheme)
            {
                s.Trust = Mathf.Clamp(s.Trust - SchemeRules.MismatchPenalty, 0f, 100f);
                Debug.Log($"[Proto] {s.Persona.name}: 안 맞는 수법({heard}) 판정, 신뢰 -{SchemeRules.MismatchPenalty}");
            }
            CallEvents.RaiseScheme(heard);
        }

        // 기획서 6-4 통화 대기: 상대가 "통장 찾아볼게요" 하고 자리를 비우는 동안 플레이어는 조사나 메모를 할 수 있다.
        IEnumerator HoldRoutine(CallState s)
        {
            s.Held = true;
            // 상대 대답(음성)이 끝날 때까지 기다린다
            float t = 0f;
            while ((Busy || (voiceOut != null && voiceOut.Busy)) && t < 15f) { t += Time.deltaTime; yield return null; }
            if (State != s || Phase != CallPhase.InCall || hangingUp) yield break;
            yield return new WaitForSeconds(0.6f);
            VictimLine("아, 잠깐만요. 통장 좀 찾아올게요. 끊지 마세요.");
            s.OnHold = true;
            if (mic != null) mic.Listening = false;
            queuedAudio = null;
            CallEvents.RaiseHold(true);
            CallEvents.RaiseLine(false, "[상대가 자리를 비움. 그동안 다른 창을 볼 수 있음]");
            yield return new WaitForSeconds(Random.Range(holdSeconds.x, holdSeconds.y));
            if (State != s || Phase != CallPhase.InCall) yield break;
            s.OnHold = false;
            CallEvents.RaiseHold(false);
            VictimLine("여보세요? 찾았어요. 이제 어떻게 하면 돼요?");
            if (mic != null && pipe != null) mic.Listening = true;
        }

        // 게임이 상대를 끊게 한다(납치 시간 초과 등). report 면 신고까지.
        public void VictimHangUp(string line, bool report)
        {
            if (Phase != CallPhase.InCall || hangingUp || State == null) return;
            VictimLine(line);
            if (report) Campaign.Report(State.Persona);
            if (pipe != null) StartCoroutine(HangUpAfterSpeech());
            else StartCoroutine(EndSoon("상대가 끊음", 1.2f));
        }

        IEnumerator EndSoon(string reason, float delay)
        {
            hangingUp = true;
            yield return new WaitForSeconds(delay);
            End(reason);
        }

        // 역함정 피해자(경찰)에게 송금을 요구함: 위험도 +25(서브 7장)
        IEnumerator StingRoutine(CallState s)
        {
            hangingUp = true;
            if (mic != null) mic.Listening = false;
            float t = 0f;
            while (voiceOut != null && voiceOut.Busy && t < 10f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.8f);
            hangingUp = false;
            VictimLine("...방금 하신 말씀 전부 녹음됐습니다. 사이버수사대입니다. 발신 위치 추적 중이니 끊지 마세요.");
            hangingUp = true;
            t = 0f;
            while (voiceOut != null && voiceOut.Busy && t < 10f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.6f);
            DayRecord.Reported.Add(s.Persona.id);
            End("역함정");
            Campaign.AddRisk(25f, "역함정 피해자에게 송금 요구");
        }

        // 공문 생성기(서브 4장, 4일차): 통화 중 상대 휴대폰으로 가짜 공문을 보낸다. 한 통화에 한 번.
        public bool SendDocument()
        {
            var s = State;
            if (Phase != CallPhase.InCall || s == null || s.DocSent) return false;
            s.DocSent = true;
            s.DocJustSent = true;
            bool fits = s.Stage >= 2 && (s.Scheme == SchemeRules.Prosecutor || s.Scheme == SchemeRules.Card || s.Scheme == SchemeRules.Refund);
            float d = fits ? 10f : -3f;
            s.Trust = Mathf.Clamp(s.Trust + d, 0f, 100f);
            CallEvents.RaiseLine(false, fits ? "[공문을 상대 휴대폰으로 보냄. 신뢰 +10]" : "[공문을 보냈지만 지금 하는 얘기와 맞지 않음]");
            CallEvents.RaiseState(s.Trust, s.Mood);
            if (pipe == null)
                Say(false, fits ? "어머, 문자로 뭐가 왔네요... 진짜 사건 번호가 있네." : "이게 뭐예요? 갑자기 무슨 서류를 보내요?");
            return true;
        }

        public const string CutByBlackout = "정전으로 끊김";

        public void HangUp() => HangUp("내가 끊음");

        public void HangUp(string reason)
        {
            if (Phase == CallPhase.Ringing || Phase == CallPhase.InCall)
            {
                StopAllCoroutines();
                Busy = false;
                End(reason);
            }
        }

        void End(string reason)
        {
            // 수법을 한 마디라도 들은 사람은 기억한다(정전으로 끊긴 통화는 다시 걸 수 있게 뺀다)
            if (State != null && State.Persona != null && State.PlayerSpoke && reason != CutByBlackout)
                DayRecord.Contacted.Add(State.Persona.id);
            ClosePipe();
            hangingUp = false;
            Busy = false;
            SetPhase(CallPhase.Ended);
            CallEvents.RaiseHungUp(reason);
        }
    }
}
