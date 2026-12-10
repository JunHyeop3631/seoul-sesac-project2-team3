using System;
using TMPro;
using UnityEngine;

namespace Game.Prototype
{
    // 설정 화면(서브 12장): 한 줄에 값 하나, ◀ ▶ 로 바꾼다. 줄을 더할 때는 rows 에 한 줄을 넣는다.
    public class SettingsPanel
    {
        readonly FrontCanvas canvas;
        readonly SettingsApplier applier;
        readonly IAppLauncher launcher;
        readonly Action resume;   // 일시정지 중이면 푼다(마이크 설정 창으로 갈 때)
        GameObject settings;

        public SettingsPanel(FrontCanvas canvas, SettingsApplier applier, IAppLauncher launcher, Action resume)
        {
            this.canvas = canvas;
            this.applier = applier;
            this.launcher = launcher;
            this.resume = resume;
        }

        public bool IsOpen => settings != null && settings.activeSelf;

        TextMeshProUGUI[] values;

        public void Open()
        {
            if (settings == null) BuildSettings();
            settings.SetActive(true);
            settings.transform.SetAsLastSibling();
            RefreshSettings();
        }

        // 바뀐 값을 저장하고 닫는다
        public void Close()
        {
            PlayerPrefs.Save();
            settings.SetActive(false);
        }

        // 저장하지 않고 가린다(일시정지를 풀 때)
        public void Hide()
        {
            if (settings != null) settings.SetActive(false);
        }

        struct Row { public string name; public Action less, more; public Func<string> value; }

        Row[] rows;

        void BuildSettings()
        {
            rows = new[]
            {
                new Row { name = "전체 볼륨", value = () => Pct(ProtoSettings.Master), less = () => { ProtoSettings.Master = Step(ProtoSettings.Master, -0.1f); applier.Apply(); }, more = () => { ProtoSettings.Master = Step(ProtoSettings.Master, 0.1f); applier.Apply(); } },
                new Row { name = "상대 목소리", value = () => Pct(ProtoSettings.Voice), less = () => { ProtoSettings.Voice = Step(ProtoSettings.Voice, -0.1f); applier.Apply(); }, more = () => { ProtoSettings.Voice = Step(ProtoSettings.Voice, 0.1f); applier.Apply(); } },
                new Row { name = "사무실 소리", value = () => Pct(ProtoSettings.Office), less = () => { ProtoSettings.Office = Step(ProtoSettings.Office, -0.1f); applier.Apply(); }, more = () => { ProtoSettings.Office = Step(ProtoSettings.Office, 0.1f); applier.Apply(); } },
                new Row { name = "자막", value = () => ProtoSettings.Subtitles ? "켬" : "끔", less = () => ProtoSettings.Subtitles = !ProtoSettings.Subtitles, more = () => ProtoSettings.Subtitles = !ProtoSettings.Subtitles },
                new Row { name = "자막 크기", value = () => new[] { "작게", "보통", "크게" }[ProtoSettings.SubtitleSize], less = () => ProtoSettings.SubtitleSize--, more = () => ProtoSettings.SubtitleSize++ },
                new Row { name = "입력 방식", value = () => ProtoSettings.VoiceInput ? "음성(마이크)" : "타이핑", less = () => { ProtoSettings.VoiceInput = !ProtoSettings.VoiceInput; applier.Apply(); }, more = () => { ProtoSettings.VoiceInput = !ProtoSettings.VoiceInput; applier.Apply(); } },
                new Row { name = "마우스 감도", value = () => Pct(ProtoSettings.MouseSensitivity), less = () => { ProtoSettings.MouseSensitivity -= 0.1f; applier.ApplyLook(); }, more = () => { ProtoSettings.MouseSensitivity += 0.1f; applier.ApplyLook(); } },
                new Row { name = "화면", value = () => ProtoSettings.Fullscreen ? "전체 화면" : "창 모드", less = () => ProtoSettings.Fullscreen = !ProtoSettings.Fullscreen, more = () => ProtoSettings.Fullscreen = !ProtoSettings.Fullscreen },
                new Row { name = "근무 시간", value = () => ProtoSettings.LongClock ? "시연 (36분)" : "정식 (12분)", less = () => ProtoSettings.LongClock = !ProtoSettings.LongClock, more = () => ProtoSettings.LongClock = !ProtoSettings.LongClock },
            };
            settings = new GameObject("Settings", typeof(RectTransform));
            settings.transform.SetParent(canvas.Root, false);
            ((RectTransform)settings.transform).Fill();
            FrontCanvas.Black(settings.transform, 0.5f);
            var body = FrontCanvas.Window(settings.transform, "설정", new Vector2(420, 120 + rows.Length * 30));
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
            var mic = Win98.Button(body, "마이크 설정", () => { Close(); resume(); launcher?.Open("mic"); });
            mic.GetComponent<RectTransform>().TL(0, y + 8, 120, 28);
            var note = Win98.Label(body, "근무 시간은 다음 날부터 적용", 12, Win98.Hex(0x606060));
            note.rectTransform.TL(130, y + 14, 200, 20);
            var ok = Win98.Button(body, "확인", Close, 14, true);
            ok.GetComponent<RectTransform>().BottomBand(0, 28, 290, 0);
        }

        void RefreshSettings()
        {
            for (int i = 0; i < rows.Length; i++) values[i].text = rows[i].value();
        }

        static float Step(float v, float d) => Mathf.Clamp01(Mathf.Round((v + d) * 10f) / 10f);
        static string Pct(float v) => Mathf.RoundToInt(v * 100f) + "%";
    }
}
