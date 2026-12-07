using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 타이틀, 오프닝, 일시정지, 설정(서브 12장).
    // - 타이틀: 검은 화면에 Win98 부팅음, 모니터 속 창 모양 메뉴(새로 시작, 이어하기, 설정, 종료)
    // - 오프닝: 첫 출근 아침. 검은 화면 자막 뒤 형광등이 켜진다
    // - 일시정지: Esc. 근무 시계가 멈추고 통화 중이면 상대가 잠깐 기다린다
    // - 저장은 하루가 끝날 때만(DayCycle). 근무 중에는 저장하지 않는다
    public class FrontEnd : MonoBehaviour
    {
        public static FrontEnd I { get; private set; }
        public static bool Blocking => I != null && (I.titleOpen || I.openingRunning);

        Canvas canvas;
        RectTransform root;
        GameObject title, pauseMenu, settings;
        bool titleOpen, openingRunning, paused;

        void Awake() => I = this;

        // 자동 캡처에서 타이틀·오프닝·일시정지도 찍을 때(-qaFrontEnd)
        public static bool QaFrontEnd => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-qaFrontEnd") >= 0;
        public void QaNewGame() => NewGame();

        IEnumerator Start()
        {
            ProtoSettings.Apply();
            ApplyLook();
            if (Application.isBatchMode && !QaFrontEnd) { DayRecord.Booted = true; DayRecord.OpeningShown = true; yield break; }
            yield return null;   // 데스크톱과 폰트가 먼저 만들어지게
            BuildCanvas();
            if (!DayRecord.Booted) ShowTitle();
            else if (!DayRecord.OpeningShown && DayRecord.Day == 1) StartCoroutine(Opening());
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || canvas == null) return;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (settings != null && settings.activeSelf) { CloseSettings(); return; }
                if (titleOpen || openingRunning || Endings.Running) return;
                SetPaused(!paused);
            }
        }

        // ---------- 공통 ----------

        void BuildCanvas()
        {
            var go = new GameObject("FrontEnd", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1100;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 1f;
            root = (RectTransform)go.transform;
        }

        static Image Black(Transform parent, float alpha)
        {
            var bg = Win98.Panel(parent, "Black", null, new Color(0, 0, 0, alpha));
            bg.rectTransform.Fill();
            return bg;
        }

        // Win98 창 한 장(타이틀 바 + 본문). 본문 RectTransform 을 돌려준다.
        static RectTransform Window(Transform parent, string titleText, Vector2 size)
        {
            var win = Win98.Panel(parent, "Window", Win98.Window);
            var rt = win.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            var bar = Win98.Panel(win.transform, "Title", Win98.TitleOn);
            bar.rectTransform.TopBand(3, 22, 3, 3);
            var t = Win98.Label(bar.transform, titleText, 14, Color.white, true, TextAlignmentOptions.Left);
            t.rectTransform.Fill(6, 0, 0, 0);
            return Win98.Rect(win.transform, "Body").Fill(10, 32, 10, 10);
        }

        static Button Big(RectTransform body, string text, Action a, float y)
        {
            var b = Win98.Button(body, text, a, 16, true);
            b.GetComponent<RectTransform>().TopBand(y, 34);
            return b;
        }

        void Block(bool on)
        {
            var g = ProtoGame.I;
            if (g != null) g.Paused = on || paused;
        }

        // ---------- 타이틀 ----------

        void ShowTitle()
        {
            titleOpen = true;
            Block(true);
            title = new GameObject("Title", typeof(RectTransform));
            title.transform.SetParent(root, false);
            ((RectTransform)title.transform).Fill();
            Black(title.transform, 1f);
            ProtoSfx.Play("crt_power_on", 0.8f);

            var logo = Win98.Label(title.transform, "콜", 96, Win98.Hex(0xD0D0D0), true, TextAlignmentOptions.Center);
            var lr = logo.rectTransform;
            lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0.5f);
            lr.sizeDelta = new Vector2(600, 120);
            lr.anchoredPosition = new Vector2(0, 210);
            var sub = Win98.Label(title.transform, "보이스피싱 콜센터, 상담원 19번의 5일", 18, Win98.Hex(0x808080), false, TextAlignmentOptions.Center);
            var sr = sub.rectTransform;
            sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.5f);
            sr.sizeDelta = new Vector2(600, 30);
            sr.anchoredPosition = new Vector2(0, 140);

            var body = Window(title.transform, "C:\\CALL\\START.EXE", new Vector2(300, 220));
            body.parent.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -40);
            Big(body, "새로 시작", NewGame, 0);
            var cont = Big(body, DayRecord.HasSave ? $"이어하기 ({SavedDayText()})" : "이어하기", Continue, 42);
            cont.interactable = DayRecord.HasSave;
            Big(body, "설정", OpenSettings, 84);
            Big(body, "종료", Quit, 126);

            var note = Win98.Label(title.transform, "이 게임은 보이스피싱 수법과 피해를 다루는 허구의 이야기입니다.", 13, Win98.Hex(0x606060), false, TextAlignmentOptions.Center);
            note.rectTransform.BottomBand(16, 20);
        }

        static string SavedDayText()
        {
            try
            {
                var json = System.IO.File.ReadAllText(DayRecord.SavePath);
                int i = json.IndexOf("\"day\":", StringComparison.Ordinal);
                if (i >= 0)
                {
                    int j = i + 6, k = j;
                    while (k < json.Length && char.IsDigit(json[k])) k++;
                    return json.Substring(j, k - j) + "일차 아침";
                }
            }
            catch { }
            return "저장됨";
        }

        void NewGame()
        {
            DayRecord.DeleteSave();
            bool fresh = DayRecord.Day == 1 && ProtoGame.I != null && ProtoGame.I.Minutes <= ProtoGame.I.startMinutes + 1f;
            DayRecord.Reset();
            Watch.Entries.Clear();
            DayRecord.Booted = true;
            DayRecord.OpeningShown = false;
            CloseTitle();
            if (!fresh) { DayCycle.ReloadScene(); return; }
            StartCoroutine(Opening());
        }

        void Continue()
        {
            if (!DayRecord.Load()) return;
            DayRecord.Booted = true;
            DayRecord.OpeningShown = true;
            CloseTitle();
            DayCycle.ReloadScene();
        }

        void CloseTitle()
        {
            titleOpen = false;
            if (title) Destroy(title);
            Block(false);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- 오프닝 ----------

        IEnumerator Opening()
        {
            openingRunning = true;
            Block(true);
            var layer = new GameObject("Opening", typeof(RectTransform));
            layer.transform.SetParent(root, false);
            ((RectTransform)layer.transform).Fill();
            var black = Black(layer.transform, 1f);
            var text = Win98.Label(layer.transform, "", 24, Win98.Hex(0xC8C8C8), false, TextAlignmentOptions.Center, true);
            text.rectTransform.Fill(200, 0, 200, 0);
            text.lineSpacing = 18;

            string[] lines =
            {
                LeaderboardTv.DateText(1) + "  오전 8시 58분",
                "'고액 알바. 상담 업무. 숙식 제공.'",
                "첫 출근이다.",
            };
            bool skip = false;
            foreach (var l in lines)
            {
                text.text = l;
                text.alpha = 0f;
                for (float t = 0; t < 0.7f && !skip; t += Time.unscaledDeltaTime) { text.alpha = t / 0.7f; skip |= AnyKey(); yield return null; }
                text.alpha = 1f;
                for (float t = 0; t < 1.8f && !skip; t += Time.unscaledDeltaTime) { skip |= AnyKey(); yield return null; }
                if (skip) break;
            }
            text.text = "";
            // 형광등이 몇 번 깜빡이며 켜진다
            ProtoSfx.Play("crt_power_on", 0.7f);
            float[] flicker = { 0.55f, 1f, 0.3f, 1f, 0.15f, 0.6f, 0f };
            foreach (var a in flicker)
            {
                black.color = new Color(0, 0, 0, a);
                yield return new WaitForSecondsRealtime(skip ? 0.03f : UnityEngine.Random.Range(0.06f, 0.16f));
            }
            ProtoSfx.Play("chair_creak", 0.6f);
            Destroy(layer);
            DayRecord.OpeningShown = true;
            openingRunning = false;
            Block(false);
        }

        static bool AnyKey()
        {
            var kb = Keyboard.current;
            return (kb != null && kb.anyKey.wasPressedThisFrame) || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
        }

        // ---------- 일시정지 ----------

        public void SetPaused(bool on)
        {
            paused = on;
            Pause.Set(on);
            Block(on);
            if (on)
            {
                if (pauseMenu == null)
                {
                    pauseMenu = new GameObject("Pause", typeof(RectTransform));
                    pauseMenu.transform.SetParent(root, false);
                    ((RectTransform)pauseMenu.transform).Fill();
                    Black(pauseMenu.transform, 0.6f);
                    var body = Window(pauseMenu.transform, "일시정지", new Vector2(300, 250));
                    Big(body, "계속", () => SetPaused(false), 0);
                    Big(body, "설정", OpenSettings, 42);
                    Big(body, "처음 화면으로", ToTitle, 84);
                    Big(body, "종료", Quit, 126);
                    var n = Win98.Label(body, "근무 중에는 저장되지 않습니다. 저장은 퇴근 때 자동.", 12, Win98.Hex(0x404040), false, TextAlignmentOptions.Center, true);
                    n.rectTransform.TopBand(166, 34);
                }
                pauseMenu.SetActive(true);
                pauseMenu.transform.SetAsLastSibling();
            }
            else if (pauseMenu != null) pauseMenu.SetActive(false);
            if (!on && settings != null) settings.SetActive(false);
        }

        void ToTitle()
        {
            paused = false;
            Pause.Set(false);
            DayRecord.Booted = false;
            DayCycle.ReloadScene();
        }

        // ---------- 설정 ----------

        TextMeshProUGUI[] values;

        void OpenSettings()
        {
            if (settings == null) BuildSettings();
            settings.SetActive(true);
            settings.transform.SetAsLastSibling();
            RefreshSettings();
        }

        void CloseSettings()
        {
            PlayerPrefs.Save();
            settings.SetActive(false);
        }

        struct Row { public string name; public Action less, more; public Func<string> value; }

        Row[] rows;

        void BuildSettings()
        {
            rows = new[]
            {
                new Row { name = "전체 볼륨", value = () => Pct(ProtoSettings.Master), less = () => ProtoSettings.Master = Step(ProtoSettings.Master, -0.1f), more = () => ProtoSettings.Master = Step(ProtoSettings.Master, 0.1f) },
                new Row { name = "상대 목소리", value = () => Pct(ProtoSettings.Voice), less = () => ProtoSettings.Voice = Step(ProtoSettings.Voice, -0.1f), more = () => ProtoSettings.Voice = Step(ProtoSettings.Voice, 0.1f) },
                new Row { name = "사무실 소리", value = () => Pct(ProtoSettings.Office), less = () => ProtoSettings.Office = Step(ProtoSettings.Office, -0.1f), more = () => ProtoSettings.Office = Step(ProtoSettings.Office, 0.1f) },
                new Row { name = "자막", value = () => ProtoSettings.Subtitles ? "켬" : "끔", less = () => ProtoSettings.Subtitles = !ProtoSettings.Subtitles, more = () => ProtoSettings.Subtitles = !ProtoSettings.Subtitles },
                new Row { name = "자막 크기", value = () => new[] { "작게", "보통", "크게" }[ProtoSettings.SubtitleSize], less = () => ProtoSettings.SubtitleSize--, more = () => ProtoSettings.SubtitleSize++ },
                new Row { name = "입력 방식", value = () => ProtoSettings.VoiceInput ? "음성(마이크)" : "타이핑", less = () => ProtoSettings.VoiceInput = !ProtoSettings.VoiceInput, more = () => ProtoSettings.VoiceInput = !ProtoSettings.VoiceInput },
                new Row { name = "마우스 감도", value = () => Pct(ProtoSettings.MouseSensitivity), less = () => { ProtoSettings.MouseSensitivity -= 0.1f; ApplyLook(); }, more = () => { ProtoSettings.MouseSensitivity += 0.1f; ApplyLook(); } },
                new Row { name = "화면", value = () => ProtoSettings.Fullscreen ? "전체 화면" : "창 모드", less = () => ProtoSettings.Fullscreen = !ProtoSettings.Fullscreen, more = () => ProtoSettings.Fullscreen = !ProtoSettings.Fullscreen },
                new Row { name = "근무 시간", value = () => ProtoSettings.LongClock ? "시연 (36분)" : "정식 (12분)", less = () => ProtoSettings.LongClock = !ProtoSettings.LongClock, more = () => ProtoSettings.LongClock = !ProtoSettings.LongClock },
            };
            settings = new GameObject("Settings", typeof(RectTransform));
            settings.transform.SetParent(root, false);
            ((RectTransform)settings.transform).Fill();
            Black(settings.transform, 0.5f);
            var body = Window(settings.transform, "설정", new Vector2(420, 120 + rows.Length * 30));
            values = new TextMeshProUGUI[rows.Length];
            float y = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                var l = Win98.Label(body, r.name, 14, Win98.Ink);
                l.rectTransform.TL(0, y + 4, 120, 20);
                var less = Win98.Button(body, "◀", () => { r.less(); RefreshSettings(); });
                less.GetComponent<RectTransform>().TL(130, y, 30, 24);
                values[i] = Win98.Label(body, "", 14, Win98.Ink, true, TextAlignmentOptions.Center);
                values[i].rectTransform.TL(164, y + 4, 196, 20);
                var more = Win98.Button(body, "▶", () => { r.more(); RefreshSettings(); });
                more.GetComponent<RectTransform>().TL(364, y, 30, 24);
                y += 30;
            }
            var mic = Win98.Button(body, "마이크 설정", () => { CloseSettings(); if (paused) SetPaused(false); Win98Desktop.I?.Open("mic"); });
            mic.GetComponent<RectTransform>().TL(0, y + 8, 120, 28);
            var note = Win98.Label(body, "근무 시간은 다음 날부터 적용", 12, Win98.Hex(0x606060));
            note.rectTransform.TL(130, y + 14, 200, 20);
            var ok = Win98.Button(body, "확인", CloseSettings, 14, true);
            ok.GetComponent<RectTransform>().BottomBand(0, 28, 290, 0);
        }

        void RefreshSettings()
        {
            for (int i = 0; i < rows.Length; i++) values[i].text = rows[i].value();
        }

        static float Step(float v, float d) => Mathf.Clamp01(Mathf.Round((v + d) * 10f) / 10f);
        static string Pct(float v) => Mathf.RoundToInt(v * 100f) + "%";

        static void ApplyLook()
        {
            if (DeskView.I != null) DeskView.I.lookDegrees = 2.5f * ProtoSettings.MouseSensitivity;
        }
    }
}
