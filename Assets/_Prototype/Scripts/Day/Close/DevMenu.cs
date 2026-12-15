using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Game.Prototype
{
    // 개발 빌드에서도 같은 근무 상태와 이벤트를 조작한다.
    public sealed class DevMenu : MonoBehaviour
    {
        static DevMenu openMenu;
        internal static bool Visible => openMenu != null;

        GameContext context;
        WorkClock clock;
        Scoreboard scores;
        RiskMeter risk;
        Func<bool> blackout, escape, patrol;
        readonly FrontCanvas canvas = new FrontCanvas();
        RectTransform body;
        TextMeshProUGUI status, summary;
        TMP_InputField timeInput, scoreInput, riskInput, cutInput, warningsInput, strikesInput;
        bool clockWasPaused;

        internal void Init(GameContext context, WorkClock clock, Scoreboard scores, RiskMeter risk)
        {
            this.context = context;
            this.clock = clock;
            this.scores = scores;
            this.risk = risk;
        }

        internal void BindEvents(Func<bool> blackout, Func<bool> escape, Func<bool> patrol)
        {
            this.blackout = blackout;
            this.escape = escape;
            this.patrol = patrol;
        }

        void Update()
        {
            if (context == null || Keyboard.current?.f8Key.wasPressedThisFrame != true) return;
            if (openMenu == this) Close();
            else TryOpen();
        }

        internal void TryOpen()
        {
            if (!Visible && DayRecord.Booted && !FrontEnd.Blocking &&
                !context.Pause.Paused && !clock.DayOver && !context.Endings.Running)
                Open();
        }

        void OnDestroy()
        {
            if (openMenu == this) Close();
        }

        void Open()
        {
            if (!canvas.Built) Build();
            openMenu = this;
            clockWasPaused = clock.Paused;
            clock.Paused = true;
            context.Pause.Set(true);
            canvas.Root.gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(null);
            int minutes = Mathf.FloorToInt(clock.Minutes);
            timeInput.SetTextWithoutNotify($"{minutes / 60:00}:{minutes % 60:00}");
            scoreInput.SetTextWithoutNotify(scores.Player.amount.ToString());
            riskInput.SetTextWithoutNotify(DayRecord.Risk.ToString("0.##"));
            cutInput.SetTextWithoutNotify(DayRecord.Cut.ToString());
            warningsInput.SetTextWithoutNotify(DayRecord.Warnings.ToString());
            strikesInput.SetTextWithoutNotify(DayRecord.OrgStrikes.ToString());
            Refresh();
            status.text = "변경을 적용하면 게임을 종료할 때까지 자동 저장과 저장 삭제가 중지됩니다.";
        }

        void Close()
        {
            EventSystem.current?.SetSelectedGameObject(null);
            canvas.Root.gameObject.SetActive(false);
            openMenu = null;
            context.Pause.Set(false);
            clock.Paused = clockWasPaused;
        }

        void Build()
        {
            canvas.Build(transform);
            canvas.Root.name = "DeveloperMenu";
            FrontCanvas.Black(canvas.Root, 0.72f);
            body = FrontCanvas.Window(canvas.Root, "개발자 메뉴   [F8]", new Vector2(620, 455));
            summary = Label("", 0, 0, 595);
            Label("근무일 이동", 34, 0, 110);
            for (int day = 1; day <= DayRecord.LastDay; day++)
            {
                int target = day;
                Button($"{day}일차", 34, 112 + (day - 1) * 97, 92, () => JumpToDay(target));
            }

            timeInput = Field("시각 (HH:mm)", 75, 0, SetTime);
            scoreInput = Field("오늘 실적 (원)", 75, 306, () =>
                SetNumber(scoreInput, long.MaxValue - Math.Max(0, DayRecord.Total), scores.SetDebugScore));
            riskInput = Field("위험도 (0~100)", 111, 0, SetRisk);
            cutInput = Field("내 몫 (원)", 111, 306, () =>
                SetNumber(cutInput, long.MaxValue, value => DayRecord.Cut = value));
            warningsInput = Field("경고 (0~2)", 147, 0, () =>
                SetNumber(warningsInput, DayRecord.MaxWarnings, value => DayRecord.Warnings = (int)value));
            strikesInput = Field("순찰 적발 (0~2)", 147, 306, () =>
                SetNumber(strikesInput, 2, value => DayRecord.OrgStrikes = (int)value));

            Button("번호 차단 전환", 189, 0, 143, () => Apply(() =>
            {
                DayRecord.NumberBlocked = !DayRecord.NumberBlocked;
                DayRecord.NumberReports = DayRecord.NumberBlocked ? RiskMeter.BlockAfterReports : 0;
            }));
            Button("할당량만큼 실적 설정", 189, 150, 143, () => Apply(() =>
            {
                scores.SetDebugScore(scores.Quota);
                scoreInput.SetTextWithoutNotify(scores.Player.amount.ToString());
            }));
            Button("근무 평가 시작", 189, 300, 143, () => Run(clock.EndDayNow));

            Label("사무실 이벤트", 233, 0, 125);
            Button("정전", 233, 130, 150, () => RunEvent(blackout, "이미 정전 중입니다."));
            Button("동료 탈주", 233, 287, 150, () => RunEvent(escape, "남은 동료가 3명 이상이어야 합니다."));
            Button("실장 순찰", 233, 444, 150, () => RunEvent(patrol, "정전 또는 순찰 중에는 순찰을 시작할 수 없습니다."));

            Label("엔딩 재생", 273, 0, 90);
            EndingButton("검거", EndingId.Arrest, 91);
            EndingButton("처리", EndingId.Disposal, 192);
            EndingButton("탈출", EndingId.Escape, 293);
            EndingButton("신고", EndingId.Whistle, 394);
            EndingButton("충성", EndingId.Loyal, 495);

            status = Label("", 321, 0, 595);
            Button("닫기", 367, 472, 122, Close);
        }

        void JumpToDay(int day)
        {
            Run(() =>
            {
                DayRecord.Day = day;
                context.Reloader.Reload();
            });
        }

        void SetTime()
        {
            var parts = timeInput.text.Split(':');
            if (parts.Length != 2 || !int.TryParse(parts[0], out int hour) ||
                !int.TryParse(parts[1], out int minute) || hour < 0 || hour > 23 || minute < 0 || minute > 59)
            {
                status.text = "00:00~23:59 사이의 시각을 입력하세요.";
                return;
            }
            Apply(() => clock.SetDebugTime(hour * 60 + minute));
            int minutes = Mathf.FloorToInt(clock.Minutes);
            timeInput.SetTextWithoutNotify($"{minutes / 60:00}:{minutes % 60:00}");
        }

        void SetRisk()
        {
            if (!float.TryParse(riskInput.text, out float value) || float.IsNaN(value) || value < 0f || value > 100f)
            {
                status.text = "위험도는 0~100 사이의 숫자를 입력하세요.";
                return;
            }
            if (value == 100f) Run(() => risk.SetRisk(value, "개발자 메뉴"));
            else Apply(() => risk.SetRisk(value, "개발자 메뉴"));
        }

        void SetNumber(TMP_InputField input, long max, Action<long> set)
        {
            if (long.TryParse(input.text, out long value) && value >= 0 && value <= max)
                Apply(() => set(value));
            else
                status.text = $"0~{max:N0} 사이의 정수를 입력하세요.";
        }

        void Refresh()
        {
            string number = DayRecord.NumberBlocked ? "차단" : "사용 가능";
            summary.text = $"{DayRecord.Day}일차  |  {clock.ClockText}  |  할당량 {Money.Won(scores.Quota)}  |  번호 {number}";
        }

        void Apply(Action action)
        {
            DevKeys.MarkSandbox();
            action();
            Refresh();
            status.text = "적용했습니다. 이 세션은 저장되지 않습니다.";
        }

        void Run(Action action)
        {
            DevKeys.MarkSandbox();
            Close();
            action();
        }

        void RunEvent(Func<bool> start, string unavailable)
        {
            Close();
            if (start()) DevKeys.MarkSandbox();
            else
            {
                Open();
                status.text = unavailable;
            }
        }

        TMP_InputField Field(string name, float y, float x, Action apply)
        {
            Label(name, y, x, 110);
            var field = Win98.Input(body, "");
            field.characterLimit = 20;
            Place((RectTransform)field.transform, y, x + 111, 118);
            Button("적용", y, x + 235, 54, apply);
            return field;
        }

        void EndingButton(string name, string id, float x) =>
            Button(name, 273, x, 97, () => Run(() => context.Endings.Trigger(id)));

        TextMeshProUGUI Label(string text, float y, float x, float width)
        {
            var label = Win98.Label(body, text, 14, Win98.Ink, false, TextAlignmentOptions.Left);
            Place(label.rectTransform, y, x, width);
            return label;
        }

        void Button(string text, float y, float x, float width, Action action)
        {
            var button = Win98.Button(body, text, action, 14);
            Place((RectTransform)button.transform, y, x, width);
        }

        static void Place(RectTransform rect, float y, float x, float width)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, 28f);
        }
    }
}
