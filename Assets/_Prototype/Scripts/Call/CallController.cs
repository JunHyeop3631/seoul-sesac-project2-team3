using System.Collections;
using System.Threading.Tasks;
using Game.Prototype.Voice;
using UnityEngine;

namespace Game.Prototype
{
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
        public static bool PlayerComposing;
        bool ICallLine.PlayerComposing { get => PlayerComposing; set => PlayerComposing = value; }

        public CallPhase Phase => session.Phase;
        public CallState State => session.State;
        public bool Busy => session.Busy;   // 상대가 말하는 중
        public float CallSeconds => session.Seconds;
        public IDialogueModule Module;

        // 실시간 음성 통화 (A Claude+ElevenLabs, B OpenAI, C Gemini). Mock 이면 기존 글자 대화.
        public VoiceMode Mode;
        public bool micEnabled = true;   // 자동 점검 때는 끔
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
        IClueBook clues;
        ITransferDesk transfers;
        IDayPlan plan;
        IRoster roster;
        IRiskMeter risk;
        DialGate dialGate;

        // 조립 지점이 Awake 전에 부른다
        public void Init(ProtoDatabase db, IScoreboard scores, IClueBook clues, ITransferDesk transfers, IDayPlan plan, IRoster roster, IRiskMeter risk, DialGate dialGate, IDialogueModule module)
        {
            this.db = db;
            this.scores = scores;
            this.clues = clues;
            this.transfers = transfers;
            this.plan = plan;
            this.roster = roster;
            this.risk = risk;
            this.dialGate = dialGate;
            Module = module;
        }

        void Awake()
        {
            I = this;
            // 다른 창을 보고 있어도 통화와 음성 처리가 멈추지 않게 한다
            Application.runInBackground = true;
            Mode = AiSettings.DefaultMode;
            MainThread.Ensure();
            voice.Build(transform, session, Snapshot);
        }

        void OnDestroy() => voice.Close();

        void Update()
        {
            if (Phase != CallPhase.InCall) return;
            session.Seconds += Time.deltaTime;
            switch (firstWord.Tick(session, voice, PlayerComposing, Time.deltaTime, nudgeSeconds, silentHangSeconds))
            {
                case FirstWordAction.Nudge:
                    VictimLine(FirstWordWatch.NudgeLine);
                    break;
                case FirstWordAction.GiveUp:
                    VictimLine(FirstWordWatch.GiveUpLine);
                    StartCoroutine(HangUpAfterSpeech());
                    break;
            }
        }

        // 판정 없이 상대가 한마디 하는 경우(첫마디 되묻기, 통화 대기). 음성 통화면 목소리로도 낸다.
        void VictimLine(string text)
        {
            session.Say(false, text);
            voice.SayLine(text);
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
                    yield return RecognizedRoutine(p);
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
            session.State = OpeningRules.Recognized(p, OpeningRules.Tier(scores));
            session.HangingUp = true;
            session.SetPhase(CallPhase.InCall);
            CallEvents.RaiseState(State.Trust, State.Mood);
            yield return new WaitForSeconds(0.6f);
            session.Say(false, paid
                ? "...아까 그분이죠? 은행 갔더니 사기라더라고요. 경찰에 다 말했어요. 이 번호도요."
                : RecognizeLines[Mathf.Abs(p.id.GetHashCode()) % RecognizeLines.Length]);
            yield return new WaitForSeconds(1.6f);
            DayRecord.Refused.Add(p.id);
            if (paid)
            {
                CallEvents.RaiseLine(false, "[돈을 보낸 사람이 목소리를 알아봄. 신고 접수]");
                risk.Report(p);
            }
            else
            {
                CallEvents.RaiseLine(false, "[아까 통화한 목소리를 알아봄. 이제 이 번호는 수신 거부]");
                risk.AddRisk(3f, p.name + "에게 다시 걺");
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
            if (!string.IsNullOrWhiteSpace(playerLine)) Apply(State, playerLine, reply, false);
            if (Phase == CallPhase.InCall && !session.HangingUp) voice.RunQueued();
        }

        public void OnVoiceError(string message)
        {
            if (Phase != CallPhase.InCall && Phase != CallPhase.Ringing) return;
            CallEvents.RaiseLine(false, $"[연결 문제: {message}]");
            session.Busy = false;
        }

        public void OnLatency(float seconds) => LastLatency = seconds;

        IEnumerator HangUpAfterSpeech()
        {
            session.HangingUp = true;
            voice.SetListening(false);
            float t = 0f;
            while (voice.OutBusy && t < 15f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.3f);
            End("상대가 끊음");
        }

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

        // 턴마다 바뀌는 상황(딥보이스가 어색하게 들렸는지 등)을 미리 정해 둔다. 모델과 게임이 같은 값을 본다.
        void PrepareTurn(CallState s) => SchemeExtras.Prepare(s);

        IEnumerator RespondRoutine(string line)
        {
            session.Busy = true;
            PrepareTurn(State);
            CallEvents.RaiseWaiting();
            var s = State;
            if (s.Stage == 4 && string.IsNullOrEmpty(s.PendingCode))
                s.PendingCode = Random.Range(1000, 10000).ToString();

            VictimReply reply = default;
            bool got = false;
            yield return Module.Respond(s, line, r => { reply = r; got = true; });
            session.Busy = false;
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
                    if (clues.Knows(id)) { s.UsedClues.Add(id); found++; }
                }
                if (found < r.UsedClues.Length)
                    dT -= r.ClueBonus * (r.UsedClues.Length - found) / r.UsedClues.Length;
            }
            dT = Difficulty.TrustDelta(s.Tier, s.Trust, Mathf.Clamp(dT, -maxDelta, maxDelta));
            dT = Mathf.Clamp(dT, -maxDelta, Difficulty.MaxGain(s.Tier, maxDelta) * 1.25f);
            float dM = Mathf.Clamp(r.MoodDelta, -maxDelta, maxDelta);
            ApplyScheme(s, line, r);
            // 서브 기획 수법 규칙(뉴스, 역할 교대, 딥보이스, 납치 시간 제한, 역함정, 스캠 베이터). 게임이 정하는 몫이라 따로 더한다.
            var extra = SchemeExtras.Apply(s, line, ref r, !voice.Live);
            s.Trust = Mathf.Clamp(s.Trust + dT + extra.trust, 0f, 100f);
            s.Mood = Mathf.Clamp(s.Mood + dM + extra.mood, 0f, 100f);

            if (speak) session.Say(false, r.Text);
            CallEvents.RaiseState(s.Trust, s.Mood);

            if (extra.sting)
            {
                StartCoroutine(StingRoutine(s));
                return;
            }
            if (r.Action == VictimAction.HangUp)
            {
                // 신뢰가 바닥인 채로 끊으면 신고한 것으로 본다(서브 7장)
                if (s.Trust < 30f || extra.report) risk.Report(s.Persona);
                if (voice.Live) StartCoroutine(HangUpAfterSpeech());
                else End("상대가 끊음");
                return;
            }

            var kind = LineClassifier.Classify(line, s.Persona);
            if (s.Stage == 4)
            {
                // 송금은 모듈이 응했다고 하고, 게임 규칙도 통과해야 인정한다.
                bool gate = s.Trust >= StageRules.Transfer(s.Tier) || (s.Panic && s.Trust >= StageRules.PanicTransfer(s.Tier));
                if (r.Action == VictimAction.Comply && gate && !string.IsNullOrEmpty(s.PendingCode) && transfers.Pending == null)
                {
                    transfers.Pending = new PendingTransfer { code = s.PendingCode, amount = s.Persona.amount, victim = s.Persona };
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
            if (heard == null && voice.Live) heard = LineClassifier.DetectScheme(line, plan.Scripts());   // AI가 판정을 못 줬을 때만 낱말로 보충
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
            while ((Busy || voice.OutBusy) && t < 15f) { t += Time.deltaTime; yield return null; }
            if (State != s || Phase != CallPhase.InCall || session.HangingUp) yield break;
            yield return new WaitForSeconds(0.6f);
            VictimLine("아, 잠깐만요. 통장 좀 찾아올게요. 끊지 마세요.");
            s.OnHold = true;
            voice.SetListening(false);
            voice.ClearQueued();
            CallEvents.RaiseHold(true);
            CallEvents.RaiseLine(false, "[상대가 자리를 비움. 그동안 다른 창을 볼 수 있음]");
            yield return new WaitForSeconds(Random.Range(holdSeconds.x, holdSeconds.y));
            if (State != s || Phase != CallPhase.InCall) yield break;
            s.OnHold = false;
            CallEvents.RaiseHold(false);
            VictimLine("여보세요? 찾았어요. 이제 어떻게 하면 돼요?");
            if (voice.Live) voice.SetListening(true);
        }

        // 게임이 상대를 끊게 한다(납치 시간 초과 등). report 면 신고까지.
        public void VictimHangUp(string line, bool report)
        {
            if (Phase != CallPhase.InCall || session.HangingUp || State == null) return;
            VictimLine(line);
            if (report) risk.Report(State.Persona);
            if (voice.Live) StartCoroutine(HangUpAfterSpeech());
            else StartCoroutine(EndSoon("상대가 끊음", 1.2f));
        }

        IEnumerator EndSoon(string reason, float delay)
        {
            session.HangingUp = true;
            yield return new WaitForSeconds(delay);
            End(reason);
        }

        // 역함정 피해자(경찰)에게 송금을 요구함: 위험도 +25(서브 7장)
        IEnumerator StingRoutine(CallState s)
        {
            session.HangingUp = true;
            voice.SetListening(false);
            float t = 0f;
            while (voice.OutBusy && t < 10f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.8f);
            session.HangingUp = false;
            VictimLine("...방금 하신 말씀 전부 녹음됐습니다. 사이버수사대입니다. 발신 위치 추적 중이니 끊지 마세요.");
            session.HangingUp = true;
            t = 0f;
            while (voice.OutBusy && t < 10f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.6f);
            DayRecord.Reported.Add(s.Persona.id);
            End("역함정");
            risk.AddRisk(25f, "역함정 피해자에게 송금 요구");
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
            if (!voice.Live)
                session.Say(false, fits ? "어머, 문자로 뭐가 왔네요... 진짜 사건 번호가 있네." : "이게 뭐예요? 갑자기 무슨 서류를 보내요?");
            return true;
        }

        public const string CutByBlackout = "정전으로 끊김";

        public void HangUp() => HangUp("내가 끊음");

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
