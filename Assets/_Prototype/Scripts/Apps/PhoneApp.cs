using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 상담 전화 프로그램: 번호 입력, 다이얼, 통화 기록, 말하기, 상대 반응 분석(신뢰도, 기분, 단계).
    public class PhoneApp : ProtoApp
    {
        readonly ICallLine calls;
        readonly IVoiceLinkStatus voice;
        readonly IKidnapClock kidnap;
        readonly IEvidenceCollector evidence;
        readonly INotifier notifier;
        readonly IDayPlan plan;

        public PhoneApp(ICallLine calls, IVoiceLinkStatus voice, IKidnapClock kidnap, IEvidenceCollector evidence, INotifier notifier, IDayPlan plan)
        {
            this.calls = calls;
            this.voice = voice;
            this.kidnap = kidnap;
            this.evidence = evidence;
            this.notifier = notifier;
            this.plan = plan;
        }

        public override string Id => "phone";
        public override string Title => "상담 전화";
        public override string IconKey => "phone";
        public override Vector2 DefaultSize => new Vector2(384, 476);
        public override Vector2 DefaultPosition => new Vector2(400, 20);

        static readonly Color TrustColor = Win98.Hex(0x1F5FBF);
        static readonly Color MoodColor = Win98.Hex(0xC0502A);
        static readonly Color Lcd = Win98.Hex(0x0E1A12);
        static readonly Color LcdText = Win98.Hex(0x7CF08A);

        TMP_InputField number, say;
        TextMeshProUGUI status, who, stage, trustValue, moodValue, waiting;
        RectTransform trustFill, moodFill, log;
        ScrollRect logScroll;
        Button callButton, hangButton, sayButton, copyButton;
        TextMeshProUGUI cap;
        Persona lastPersona;
        RectTransform logBox, sayBox;
        const float SayMin = 24f, SayMax = 84f;
        bool scrollPending;
        float waitDots;

        public override void Build(RectTransform body)
        {
            // 번호 표시창 (어두운 액정)
            var lcd = Win98.Panel(body, "Lcd", Win98.Field, Lcd);
            lcd.rectTransform.TL(0, 0, 132, 26);
            number = Win98.Input(lcd.transform, "번호 입력", false, 14);
            var nrt = number.GetComponent<RectTransform>();
            nrt.Fill(1, 1, 1, 1);
            number.GetComponent<Image>().color = Lcd;
            number.textComponent.color = LcdText;
            number.placeholder.GetComponent<TextMeshProUGUI>().color = Win98.Hex(0x3A6A44);
            number.GetComponent<Win98Caret>().color = LcdText;
            number.characterLimit = 13;
            number.onSubmit.AddListener(_ => Dial());

            // 다이얼 버튼
            string keys = "123456789*0#";
            for (int i = 0; i < 12; i++)
            {
                char k = keys[i];
                int cx = i % 3, cy = i / 3;
                var b = Win98.Button(body, k.ToString(), () => Press(k), 14, true);
                b.GetComponent<RectTransform>().TL(cx * 44, 32 + cy * 30, 40, 26);
            }
            callButton = Win98.Button(body, "통화", Dial, Win98.Size, true);
            callButton.GetComponent<RectTransform>().TL(0, 154, 62, 26);
            callButton.GetComponentInChildren<TextMeshProUGUI>().color = Win98.Hex(0x006400);
            hangButton = Win98.Button(body, "끊기", () => calls.HangUp(), Win98.Size, true);
            hangButton.GetComponent<RectTransform>().TL(70, 154, 62, 26);
            hangButton.GetComponentInChildren<TextMeshProUGUI>().color = Win98.Hex(0xA00000);

            // 반응 분석 묶음
            var box = Win98.Panel(body, "Analysis", Win98.Thin);
            box.rectTransform.TL(140, 0, 236, 180);
            cap = Win98.Label(box.transform, "통화 상태", Win98.Size, Win98.Shadow);
            cap.rectTransform.TL(8, 6, 220, 14);
            status = Win98.Label(box.transform, "대기 중", 14, Win98.Ink, true);
            status.rectTransform.TL(8, 22, 220, 18);
            who = Win98.Label(box.transform, "", Win98.Size, Win98.Ink);
            who.rectTransform.TL(8, 44, 220, 14);
            stage = Win98.Label(box.transform, "", Win98.Size, Win98.Navy, true);
            stage.rectTransform.TL(8, 62, 220, 14);

            Gauge(box.transform, "신뢰도", 88, TrustColor, out trustFill, out trustValue);
            Gauge(box.transform, "기분", 114, MoodColor, out moodFill, out moodValue);

            waiting = Win98.Label(box.transform, "", Win98.Size, Win98.Shadow);
            waiting.rectTransform.TL(8, 150, 220, 14);

            // 통화 기록 사본(서브 6장 내부고발 증거). 2일차부터, 통화가 끝난 뒤에만
            copyButton = Win98.Button(box.transform, "기록 사본", CopyRecord);
            copyButton.GetComponent<RectTransform>().TL(150, 4, 80, 18);
            copyButton.gameObject.SetActive(false);

            // 통화 기록
            log = Win98.ScrollList(body, out logScroll, Win98.Field, 3, 5);
            logBox = (RectTransform)log.parent.parent;
            logBox.Fill(0, 188, 0, 30);

            // 길게 적으면 줄을 바꿔 위로 늘어난다. Enter 는 보내기
            say = Win98.Input(body, "할 말을 적고 Enter", true);
            say.lineType = TMP_InputField.LineType.MultiLineSubmit;
            sayBox = say.GetComponent<RectTransform>();
            sayBox.anchorMin = new Vector2(0, 0); sayBox.anchorMax = new Vector2(1, 0); sayBox.pivot = new Vector2(0, 0);
            sayBox.offsetMin = new Vector2(0, 0); sayBox.offsetMax = new Vector2(-74, SayMin);
            say.onSubmit.AddListener(_ => Speak());
            sayButton = Win98.Button(body, "말하기", Speak, Win98.Size, true);
            var brt = sayButton.GetComponent<RectTransform>();
            brt.anchorMin = brt.anchorMax = new Vector2(1, 0); brt.pivot = new Vector2(1, 0);
            brt.sizeDelta = new Vector2(70, 24); brt.anchoredPosition = Vector2.zero;

            SetGauges(0, 0, false);
            Refresh(CallPhase.Idle);

            CallEvents.PhaseChanged += Refresh;
            CallEvents.Line += OnLine;
            CallEvents.StateChanged += OnState;
            CallEvents.StageChanged += OnStage;
            CallEvents.HungUp += OnHungUp;
            CallEvents.TransferPromised += OnTransfer;
            CallEvents.InfoRevealed += OnInfo;
            CallEvents.SchemeChanged += OnScheme;
            CallEvents.HoldChanged += OnHold;
            say.onValueChanged.AddListener(v => calls.PlayerComposing = !string.IsNullOrWhiteSpace(v));
        }

        public override void Dispose()
        {
            CallEvents.PhaseChanged -= Refresh;
            CallEvents.Line -= OnLine;
            CallEvents.StateChanged -= OnState;
            CallEvents.StageChanged -= OnStage;
            CallEvents.HungUp -= OnHungUp;
            CallEvents.TransferPromised -= OnTransfer;
            CallEvents.InfoRevealed -= OnInfo;
            CallEvents.SchemeChanged -= OnScheme;
            CallEvents.HoldChanged -= OnHold;
        }

        static void Gauge(Transform parent, string name, float y, Color c, out RectTransform fill, out TextMeshProUGUI value)
        {
            var l = Win98.Label(parent, name);
            l.rectTransform.TL(8, y + 2, 50, 14);
            var g = Win98.Gauge(parent, c, out fill);
            g.raycastTarget = false;
            g.rectTransform.TL(58, y, 136, 18);
            value = Win98.Label(parent, "", Win98.Size, Win98.Ink, true, TextAlignmentOptions.Right);
            value.rectTransform.TL(196, y + 2, 32, 14);
        }

        public void SetNumber(string n)
        {
            number.text = Format(ProtoDatabase.Digits(n));
            if (Desktop != null && Window.Visible) number.MoveTextEnd(false);
        }

        static string Format(string d)
        {
            if (d.Length <= 3) return d;
            if (d.Length <= 7) return d.Substring(0, 3) + "-" + d.Substring(3);
            return d.Substring(0, 3) + "-" + d.Substring(3, 4) + "-" + d.Substring(7, Mathf.Min(4, d.Length - 7));
        }

        void Press(char k)
        {
            CallEvents.RaiseKey(k);
            if (calls.Phase == CallPhase.InCall) return;
            if (k == '*' || k == '#') return;
            var d = ProtoDatabase.Digits(number.text) + k;
            if (d.Length > 11) return;
            number.text = Format(d);
        }

        void Dial()
        {
            if (string.IsNullOrWhiteSpace(number.text)) return;
            calls.Dial(number.text);
        }

        // 자동 캡처용: 입력칸에 글을 넣고 커서를 맨 끝에 둔다
        public void DebugType(string text)
        {
            say.text = text;
            say.ActivateInputField();
            say.MoveTextEnd(false);
        }

        void Speak()
        {
            var text = say.text;
            if (calls.Speak(text))
            {
                say.text = "";
                calls.PlayerComposing = false;
            }
            say.ActivateInputField();
        }

        // ---------- 이벤트 ----------

        void Refresh(CallPhase p)
        {
            var cc = calls;
            bool live = p == CallPhase.Ringing || p == CallPhase.InCall;
            callButton.interactable = !live;
            hangButton.interactable = live;
            say.interactable = p == CallPhase.InCall;
            sayButton.interactable = p == CallPhase.InCall;
            switch (p)
            {
                case CallPhase.Idle:
                    status.text = "대기 중";
                    break;
                case CallPhase.Ringing:
                    copyButton.gameObject.SetActive(false);
                    ClearLog();
                    status.text = "연결 중...";
                    who.text = number.text;
                    stage.text = "";
                    SetGauges(0, 0, false);
                    AddLine(false, $"[{number.text} 연결 중]");
                    break;
                case CallPhase.InCall:
                    stage.text = "";
                    var s = cc != null ? cc.State : null;
                    who.text = s != null ? $"{s.Persona.name} ({s.Persona.age}세, {s.Persona.job})" : "";
                    lastPersona = s != null ? s.Persona : null;
                    say.ActivateInputField();
                    RequestAttention();
                    break;
            }
        }

        void OnLine(bool player, string text) => AddLine(player, text);

        void OnState(float trust, float mood) => SetGauges(trust, mood, true);

        // 단계 표시는 플레이어 말에서 판정한 수법을 따라감. 판정 전이거나 대본이 없는 신분이면 비워 둠(기획서 메인 6-3).
        void OnStage(int s) => ShowStage();

        void OnScheme(string scheme) => ShowStage();

        void ShowStage()
        {
            var st = calls != null ? calls.State : null;
            if (st == null || !SchemeRules.HasScript(st.Scheme, plan.Scripts())) { stage.text = ""; return; }
            int s = st.Stage;
            if (s >= 1 && s < StageRules.Names.Length) stage.text = $"{s}단계  {StageRules.Names[s]}";
        }

        void OnHold(bool on)
        {
            say.interactable = !on && calls.Phase == CallPhase.InCall;
            sayButton.interactable = say.interactable;
        }

        void OnHungUp(string reason)
        {
            if (lastPersona != null && DayRecord.Day >= 2 && !DayRecord.Evidence.Contains("call_" + lastPersona.id))
                copyButton.gameObject.SetActive(true);
            status.text = "통화 종료";
            waiting.text = reason;
            AddLine(false, $"[통화 종료: {reason}]");
        }

        void CopyRecord()
        {
            copyButton.gameObject.SetActive(false);
            if (lastPersona == null) return;
            if (evidence.Collect("call_" + lastPersona.id, $"{DayRecord.Day}일차 {lastPersona.name} 통화 기록 사본"))
                notifier.ShowBalloon("전화", "통화 기록 사본을 몰래 저장했다.");
        }

        void OnTransfer(string code, long amount)
        {
            AddLine(false, $"[입금 대기 {Money.Won(amount)}. 승인번호를 송금 확인 창에 입력]");
        }

        void OnInfo(string info) => AddLine(false, $"[확인된 정보: {info}]");

        void SetGauges(float trust, float mood, bool show)
        {
            Win98.SetGauge(trustFill, show ? trust / 100f : 0f);
            Win98.SetGauge(moodFill, show ? mood / 100f : 0f);
            trustValue.text = show ? Mathf.RoundToInt(trust).ToString() : "-";
            moodValue.text = show ? Mathf.RoundToInt(mood).ToString() : "-";
        }

        void ClearLog()
        {
            for (int i = log.childCount - 1; i >= 0; i--)
            {
                var c = log.GetChild(i).gameObject;
                c.SetActive(false);
                Object.Destroy(c);
            }
        }

        void AddLine(bool player, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            bool system = !player && text.StartsWith("[");
            string who = player ? "나" : (calls != null && calls.State != null ? calls.State.Persona.name : "상대");
            string body = system ? text : $"<b>{who}</b>  {text}";
            var color = system ? Win98.Shadow : player ? Win98.Navy : Win98.Ink;
            var t = Win98.Label(log, body, Win98.Size, color, false, TextAlignmentOptions.TopLeft, true);
            t.lineSpacing = 6;
            scrollPending = true;
        }

        // 적은 글 줄 수에 맞춰 입력칸 높이를 바꾸고, 통화 기록은 그만큼 위로 줄인다
        void FitSay()
        {
            var tc = say.textComponent;
            float w = tc.rectTransform.rect.width;
            if (w <= 0f) return;
            float need = string.IsNullOrEmpty(say.text) ? 0f : tc.GetPreferredValues(say.text, w, 10000f).y;
            float h = Mathf.Clamp(Mathf.Ceil(need) + 8f, SayMin, SayMax);
            if (Mathf.Abs(sayBox.offsetMax.y - h) < 0.5f) return;
            sayBox.offsetMax = new Vector2(sayBox.offsetMax.x, h);
            logBox.offsetMin = new Vector2(logBox.offsetMin.x, h + 6f);
            scrollPending = true;
        }

        public override void Tick()
        {
            FitSay();
            if (scrollPending)
            {
                scrollPending = false;
                Canvas.ForceUpdateCanvases();
                logScroll.verticalNormalizedPosition = 0f;
            }
            var cc = calls;
            if (cc == null) return;
            cap.text = DayRecord.NumberBlocked ? "통화 상태   <color=#B00000>발신 번호 차단됨</color>" : $"통화 상태   발신 {CallerId.Current}";
            if (cc.Phase == CallPhase.InCall)
            {
                int sec = Mathf.FloorToInt(cc.CallSeconds);
                status.text = $"통화 중 {sec / 60:00}:{sec % 60:00}";
                // 납치·협박형 제한 시간(서브 2장)
                if (kidnap != null && kidnap.Running)
                    status.text += $"   <color=#B00000>남은 시간 {Mathf.CeilToInt(kidnap.Left)}초</color>";
                var vs = voice.VoiceStatus;
                if (cc.State != null && cc.State.OnHold) waiting.text = "상대가 자리를 비움";
                else if (vs != null)
                {
                    waiting.text = voice.LastLatency > 0f ? $"{vs}   응답 {voice.LastLatency:0.0}초" : vs;
                }
                else if (cc.Busy)
                {
                    waitDots += Time.unscaledDeltaTime * 3f;
                    waiting.text = "상대가 말하는 중" + new string('.', 1 + (int)waitDots % 3);
                }
                else waiting.text = "";
            }
        }
    }
}
