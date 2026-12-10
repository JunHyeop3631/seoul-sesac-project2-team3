using System.Collections.Generic;
using Game.Prototype.Voice;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 마이크 설정: 입력 장치, 증폭, 감도. 창이 열려 있는 동안 마이크를 켜서 입력 크기를 보여 준다.
    public class MicApp : ProtoApp
    {
        readonly IVoiceDevices devices;

        public MicApp(IVoiceDevices devices)
        {
            this.devices = devices;
        }

        public override string Id => "mic";
        public override string Title => "마이크 설정";
        public override string IconKey => "mic";
        public override Vector2 DefaultSize => new Vector2(330, 318);
        public override Vector2 DefaultPosition => new Vector2(120, 60);

        static readonly Color LevelColor = Win98.Hex(0x1F8F3F);

        RectTransform deviceList, levelFill, marker, gainFill, sensFill;
        Image levelImage;
        TextMeshProUGUI levelText, gainValue, sensValue, current;
        readonly List<(string device, Image bg, TextMeshProUGUI label)> rows = new List<(string, Image, TextMeshProUGUI)>();
        int deviceCount = -1;

        MicVad Mic => devices != null ? devices.Mic : null;

        public override void Build(RectTransform body)
        {
            var cap = Win98.Label(body, "입력 장치", Win98.Size, Win98.Ink, true);
            cap.rectTransform.TL(0, 0, 200, 14);
            deviceList = Win98.ScrollList(body, out _, Win98.Field, 1, 3);
            ((RectTransform)deviceList.parent.parent).TL(0, 18, 314, 96);
            current = Win98.Label(body, "", Win98.Size, Win98.Shadow);
            current.rectTransform.TL(0, 118, 314, 14);

            var lc = Win98.Label(body, "입력 크기", Win98.Size, Win98.Ink, true);
            lc.rectTransform.TL(0, 142, 80, 14);
            levelImage = Win98.Gauge(body, LevelColor, out levelFill);
            levelImage.raycastTarget = false;
            levelImage.rectTransform.TL(0, 160, 314, 20);
            levelFill.GetComponent<Image>().color = LevelColor;
            marker = Win98.Panel(levelImage.transform, "Marker", Win98.White, Win98.Hex(0xA00000)).rectTransform;
            marker.GetComponent<Image>().raycastTarget = false;
            marker.anchorMin = new Vector2(0.2f, 0); marker.anchorMax = new Vector2(0.2f, 1);
            marker.pivot = new Vector2(0.5f, 0.5f);
            marker.sizeDelta = new Vector2(2, 0); marker.anchoredPosition = Vector2.zero;
            levelText = Win98.Label(body, "", Win98.Size, Win98.Shadow);
            levelText.rectTransform.TL(0, 184, 314, 14);

            Stepper(body, "증폭", 210, out gainFill, out gainValue, -0.5f, d => MicPrefs.Gain += d);
            Stepper(body, "감도", 240, out sensFill, out sensValue, -0.1f, d => MicPrefs.Sensitivity += d);

            var reset = Win98.Button(body, "기본값", () => { MicPrefs.Gain = 1f; MicPrefs.Sensitivity = 0.5f; MicPrefs.Device = ""; RestartMic(); RefreshRows(); });
            reset.GetComponent<RectTransform>().TL(234, 272, 80, 22);
        }

        static void Stepper(RectTransform body, string name, float y, out RectTransform fill, out TextMeshProUGUI value, float step, System.Action<float> change)
        {
            var l = Win98.Label(body, name, Win98.Size, Win98.Ink, true);
            l.rectTransform.TL(0, y + 4, 40, 14);
            var minus = Win98.Button(body, "-", () => change(step), 14, true);
            minus.GetComponent<RectTransform>().TL(42, y, 24, 22);
            var g = Win98.Gauge(body, Win98.Navy, out fill);
            g.raycastTarget = false;
            g.rectTransform.TL(70, y + 2, 160, 18);
            var plus = Win98.Button(body, "+", () => change(-step), 14, true);
            plus.GetComponent<RectTransform>().TL(234, y, 24, 22);
            value = Win98.Label(body, "", Win98.Size, Win98.Ink, true, TextAlignmentOptions.Right);
            value.rectTransform.TL(262, y + 4, 52, 14);
        }

        public override void OnOpened()
        {
            RefreshRows();
            var m = Mic;
            if (m != null && !m.Running) m.Begin();
        }

        public override void OnClosed()
        {
            var cc = devices;
            if (cc != null && !cc.MicInUse && cc.Mic != null) cc.Mic.Stop();
        }

        void RestartMic()
        {
            var m = Mic;
            if (m == null) return;
            bool listening = m.Listening;
            m.Restart();
            m.Listening = listening;
        }

        void Select(string device)
        {
            MicPrefs.Device = device;
            RestartMic();
            RefreshRows();
        }

        void RefreshRows()
        {
            var devs = Microphone.devices;
            if (devs.Length != deviceCount)
            {
                deviceCount = devs.Length;
                for (int i = deviceList.childCount - 1; i >= 0; i--) Object.Destroy(deviceList.GetChild(i).gameObject);
                rows.Clear();
                AddRow("");
                foreach (var d in devs) AddRow(d);
            }
            var chosen = MicPrefs.Device;
            bool found = chosen.Length == 0;
            foreach (var r in rows) if (r.device == chosen) found = true;
            if (!found) chosen = "";
            foreach (var r in rows)
            {
                bool on = r.device == chosen;
                r.bg.color = on ? Win98.Selection : new Color(0, 0, 0, 0);
                r.label.color = on ? Color.white : Win98.Ink;
            }
        }

        void AddRow(string device)
        {
            var bg = Win98.Panel(deviceList, "Row", Win98.White, new Color(0, 0, 0, 0));
            bg.Layout(18);
            var label = Win98.Label(bg.transform, device.Length == 0 ? "자동 선택" : device, Win98.Size, Win98.Ink);
            label.rectTransform.Fill(4, 2, 4, 0);
            label.overflowMode = TextOverflowModes.Ellipsis;
            var b = bg.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            b.transition = Selectable.Transition.None;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            var dev = device;
            b.onClick.AddListener(() => { ProtoSfx.Click(); Select(dev); });
            rows.Add((device, bg, label));
        }

        // 작은 소리도 막대에서 보이도록 제곱근으로 펼친다
        static float Scale(float rms) => Mathf.Clamp01(Mathf.Sqrt(rms / 0.25f));

        public override void Tick()
        {
            if (Window == null || !Window.Visible) return;
            var m = Mic;
            if (m == null) return;
            if (!m.Running && Microphone.devices.Length > 0) m.Begin();
            if (Microphone.devices.Length != deviceCount) RefreshRows();

            current.text = m.Running ? $"사용 중: {m.Device}" : (m.Error ?? "마이크가 꺼져 있음");
            float lv = Scale(m.Level), th = Scale(m.Threshold);
            Win98.SetGauge(levelFill, lv);
            bool heard = m.Running && m.Level > m.Threshold;
            levelFill.GetComponent<Image>().color = heard ? LevelColor : Win98.Shadow;
            marker.anchorMin = new Vector2(th, 0); marker.anchorMax = new Vector2(th, 1);
            marker.anchoredPosition = Vector2.zero;
            levelText.text = !m.Running ? "" : heard ? "말소리로 인식됨" : "빨간 선을 넘어야 말소리로 인식됨";

            float g = MicPrefs.Gain;
            Win98.SetGauge(gainFill, (g - MicPrefs.MinGain) / (MicPrefs.MaxGain - MicPrefs.MinGain));
            gainValue.text = $"x{g:0.0}";
            float s = MicPrefs.Sensitivity;
            Win98.SetGauge(sensFill, s);
            sensValue.text = $"{Mathf.RoundToInt(s * 10f)}/10";
        }
    }
}
