using System.Collections;
using System.Threading.Tasks;
using Game.Prototype.Voice;
using UnityEngine;

namespace Game.Prototype
{
    // 통화의 주인: 씬 설정값, 바깥에서 부르는 창구, 상태 기계(걸기 -> 신호 -> 통화 -> 끊김).
    // 통화 코루틴은 전부 여기서 돌린다. Dial과 HangUp의 StopAllCoroutines가 한 번에 끊는다.
    public class CallController : MonoBehaviour, IVoiceEvents, ICallLine, IVoiceLinkStatus, IVoiceDevices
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
        public bool PlayerComposing { get; set; }

        public CallPhase Phase => session.Phase;
        public CallState State => session.State;
        public bool Busy => session.Busy;   // 상대가 말하는 중
        public float CallSeconds => session.Seconds;
        public IDialogueModule Module;

        // 실시간 음성 통화 (A Claude+ElevenLabs, B OpenAI, C Gemini). Mock 이면 기존 글자 대화.
        public VoiceMode Mode;
        public bool micEnabled = true;   // 자동 점검 때는 끔
        bool IVoiceDevices.MicEnabled { get => micEnabled; set => micEnabled = value; }
        public bool Live => voice.Live;
        public float LastLatency { get; private set; }
        public string VoiceStatus => voice.Status;
        public float MicLevel => voice.MicLevel;
        public PhoneVoiceOut VoiceOut => voice.Out;
        public MicVad Mic => voice.Mic;
        public bool MicInUse => voice.InUse;

        readonly CallSession session = new CallSession();
        readonly VoiceLink voice = new VoiceLink();
        readonly FirstWordWatch firstWord = new FirstWordWatch();
        ProtoDatabase db;
        IScoreboard scores;
        IDayPlan plan;
        IRoster roster;
        IRiskMeter risk;
        DialGate dialGate;
        TurnJudge judge;
        TurnSnapshot snapshot;
        VoicePipelineTable pipelines;
        CallScenes scenes;

        // 조립 지점이 Awake 전에 부른다
        public void Init(ProtoDatabase db, IScoreboard scores, IDayPlan plan, IRoster roster, IRiskMeter risk, DialGate dialGate, TurnJudge judge, TurnSnapshot snapshot, VoicePipelineTable pipelines, IDialogueModule module)
        {
            this.db = db;
            this.scores = scores;
            this.plan = plan;
            this.roster = roster;
            this.risk = risk;
            this.dialGate = dialGate;
            this.judge = judge;
            this.snapshot = snapshot;
            this.pipelines = pipelines;
            scenes = new CallScenes(session, voice, scores, risk, End);
            Module = module;
        }

        void Awake()
        {
            I = this;
            // 다른 창을 보고 있어도 통화와 음성 처리가 멈추지 않게 한다
            Application.runInBackground = true;
            Mode = AiSettings.DefaultMode;
            MainThread.Ensure();
            voice.Build(transform, session, Snapshot, pipelines);
        }

        void OnDestroy() => voice.Close();

        void Update()
        {
            if (Phase != CallPhase.InCall) return;
            session.Seconds += Time.deltaTime;
            switch (firstWord.Tick(session, voice, PlayerComposing, Time.deltaTime, nudgeSeconds, silentHangSeconds))
            {
                case FirstWordAction.Nudge:
                    scenes.VictimLine(FirstWordWatch.NudgeLine);
                    break;
                case FirstWordAction.GiveUp:
                    scenes.VictimLine(FirstWordWatch.GiveUpLine);
                    StartCoroutine(scenes.HangUpAfterSpeech());
                    break;
            }
        }

        public void Dial(string number)
        {
            if (Phase == CallPhase.Ringing || Phase == CallPhase.InCall) return;
            if (!dialGate.CanDial()) return;
            StopAllCoroutines();
            var digits = ProtoDatabase.Digits(number);
            var p = db.FindByPhone(digits);
            dialGate.Count(digits);
            StartCoroutine(RingRoutine(p, digits));
        }

        IEnumerator RingRoutine(Persona p, string digits)
        {
            session.State = null;
            session.Seconds = 0f;
            session.SetPhase(CallPhase.Ringing);
            switch (PickupRules.Decide(p, db.predecessor, roster))
            {
                case PickupKind.NoSuchNumber:
                    yield return new WaitForSeconds(1.2f);
                    CallEvents.RaiseLine(false, "[지금 거신 번호는 없는 번호입니다]");
                    End("없는 번호");
                    yield break;
                case PickupKind.Predecessor:
                    yield return new WaitForSeconds(6f);
                    CallEvents.RaiseLine(false, "[전원이 꺼져 있어 음성사서함으로 연결됩니다... 사서함이 가득 찼습니다]");
                    Watch.Log("전임자 번호로 발신");
                    End("받지 않음");
                    yield break;
                case PickupKind.NoAnswer:
                    yield return new WaitForSeconds(9f);
                    CallEvents.RaiseLine(false, "[연결이 되지 않아 음성사서함으로 넘어갑니다]");
                    End("받지 않음");
                    yield break;
                case PickupKind.NeedsSms:
                    yield return new WaitForSeconds(9f);
                    CallEvents.RaiseLine(false, "[모르는 번호는 받지 않는 사람. 문자 링크를 누른 사람에게만 걸어야 함]");
                    End("받지 않음");
                    yield break;
                case PickupKind.Refused:
                    yield return new WaitForSeconds(1.5f);
                    CallEvents.RaiseLine(false, "[상대가 이 번호를 수신 거부함. 연결되지 않음]");
                    ProtoSfx.Play("error", 0.5f);
                    End("수신 거부");
                    yield break;
                case PickupKind.Recognized:
                    yield return scenes.Recognized(p, ringSeconds);
                    yield break;
            }
            // 신호가 가는 동안 AI 쪽 연결을 미리 열어 둔다
            Task connect = voice.Open(Mode, p, this);
            float until = Time.time + Random.Range(ringSeconds.x, ringSeconds.y);
            while (Time.time < until || (connect != null && !connect.IsCompleted && Time.time < until + 8f)) yield return null;
            voice.DropIfFailed(connect, Mode);

            session.State = OpeningRules.Answered(p, OpeningRules.Tier(scores), plan.Crackdown);
            session.HangingUp = false;
            voice.ClearQueued();
            firstWord.Reset();
            session.SetPhase(CallPhase.InCall);
            CallEvents.RaiseStage(State.Stage);
            CallEvents.RaiseState(State.Trust, State.Mood);
            if (!voice.Live)
            {
                session.Say(false, Module.Greeting(State));
                yield break;
            }
            session.Busy = true;
            voice.Answer(Module.Greeting(State), micEnabled);
        }

        // ---------- 실시간 음성 ----------

        TurnContext Snapshot() => snapshot.Take(State);

        public void OnPlayerHeard(string text)
        {
            if (!voice.Live || Phase != CallPhase.InCall) return;
            if (string.IsNullOrWhiteSpace(text)) { session.Busy = false; voice.RunQueued(); return; }
            State.PlayerSpoke = true;
            session.Say(true, text.Trim());
        }

        public void OnVictimSaid(string text)
        {
            if (!voice.Live || Phase != CallPhase.InCall || string.IsNullOrWhiteSpace(text)) return;
            session.Say(false, text);
            // 첫마디는 판정이 없으므로 여기서 차례를 넘긴다
            if (State.Turns == 0 && State.Log.Count == 1) session.Busy = false;
        }

        public void OnVerdict(string playerLine, VictimReply reply)
        {
            if (!voice.Live || Phase != CallPhase.InCall) return;
            session.Busy = false;
            if (!string.IsNullOrWhiteSpace(playerLine)) Apply(playerLine, reply, false);
            if (Phase == CallPhase.InCall && !session.HangingUp) voice.RunQueued();
        }

        public void OnVoiceError(string message)
        {
            if (Phase != CallPhase.InCall && Phase != CallPhase.Ringing) return;
            CallEvents.RaiseLine(false, $"[연결 문제: {message}]");
            session.Busy = false;
        }

        public void OnLatency(float seconds) => LastLatency = seconds;

        public bool Speak(string line)
        {
            line = line?.Trim();
            if (Phase != CallPhase.InCall || Busy || session.HangingUp || string.IsNullOrEmpty(line)) return false;
            if (State.OnHold) return false;
            State.PlayerSpoke = true;
            if (voice.Live)
            {
                var ctx = Snapshot();
                session.Say(true, line);
                session.Busy = true;
                CallEvents.RaiseWaiting();
                voice.PlayerText(line, ctx);
                return true;
            }
            session.Say(true, line);
            StartCoroutine(RespondRoutine(line));
            return true;
        }

        IEnumerator RespondRoutine(string line)
        {
            session.Busy = true;
            VoiceSlipRule.Prepare(State);
            CallEvents.RaiseWaiting();
            var s = State;
            TurnSnapshot.EnsureCode(s);

            VictimReply reply = default;
            bool got = false;
            yield return Module.Respond(s, line, r => { reply = r; got = true; });
            session.Busy = false;
            if (!got || Phase != CallPhase.InCall || State != s) yield break;
            Apply(line, reply);
        }

        // 판정을 반영하고, 그 결과로 이어지는 연출을 돌린다
        void Apply(string line, VictimReply r, bool speak = true)
        {
            var s = State;
            switch (judge.Apply(session, line, r, maxDelta, voice.Live, speak))
            {
                case TurnOutcome.Sting:
                    StartCoroutine(scenes.Sting(s));
                    break;
                case TurnOutcome.VictimHangsUp:
                    if (voice.Live) StartCoroutine(scenes.HangUpAfterSpeech());
                    else End("상대가 끊음");
                    break;
                case TurnOutcome.Hold:
                    StartCoroutine(scenes.Hold(s, holdSeconds));
                    break;
            }
        }

        // 게임이 상대를 끊게 한다(납치 시간 초과 등). report 면 신고까지.
        public void VictimHangUp(string line, bool report)
        {
            if (Phase != CallPhase.InCall || session.HangingUp || State == null) return;
            scenes.VictimLine(line);
            if (report) risk.Report(State.Persona);
            if (voice.Live) StartCoroutine(scenes.HangUpAfterSpeech());
            else StartCoroutine(scenes.EndSoon("상대가 끊음", 1.2f));
        }

        public bool SendDocument() => DocumentSend.Send(session, voice.Live);

        public const string CutByBlackout = "정전으로 끊김";

        public void HangUp() => HangUp("내가 끊음");

        public void HangUpByBlackout() => HangUp(CutByBlackout);

        public void HangUp(string reason)
        {
            if (Phase == CallPhase.Ringing || Phase == CallPhase.InCall)
            {
                StopAllCoroutines();
                session.Busy = false;
                End(reason);
            }
        }

        void End(string reason)
        {
            // 수법을 한 마디라도 들은 사람은 기억한다(정전으로 끊긴 통화는 다시 걸 수 있게 뺀다)
            if (State != null && State.Persona != null && State.PlayerSpoke && reason != CutByBlackout)
                DayRecord.Contacted.Add(State.Persona.id);
            voice.Close();
            session.HangingUp = false;
            session.Busy = false;
            session.SetPhase(CallPhase.Ended);
            CallEvents.RaiseHungUp(reason);
        }
    }
}
