using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 작업 표시줄: 시작 버튼, 열린 창의 버튼, 메신저 아이콘과 시계. 알림이 온 앱의 버튼은 깜빡인다.
    public class Taskbar
    {
        readonly RectTransform root;
        readonly IReadOnlyList<ProtoApp> apps;
        readonly Action toggleStart;
        readonly Action<ProtoApp> taskClicked;
        readonly Action<string> open;
        readonly Dictionary<ProtoApp, (Button button, Image image, TextMeshProUGUI label)> taskButtons = new Dictionary<ProtoApp, (Button, Image, TextMeshProUGUI)>();
        TextMeshProUGUI clock;
        Image startButtonImage;
        float blink;

        public Taskbar(RectTransform root, IReadOnlyList<ProtoApp> apps, Action toggleStart, Action<ProtoApp> taskClicked, Action<string> open)
        {
            this.root = root;
            this.apps = apps;
            this.toggleStart = toggleStart;
            this.taskClicked = taskClicked;
            this.open = open;
        }

        public void Build()
        {
            var bar = Win98.Panel(root, "Taskbar", Win98.Raised);
            bar.rectTransform.BottomBand(0, Win98Desktop.TaskbarHeight, -2, -2);

            var start = Win98.Panel(bar.transform, "Start", Win98.Raised);
            start.rectTransform.TL(4, 4, 58, 21);
            startButtonImage = start;
            var sb = start.gameObject.AddComponent<Button>();
            sb.targetGraphic = start;
            sb.transition = Selectable.Transition.None;
            var nav = sb.navigation; nav.mode = Navigation.Mode.None; sb.navigation = nav;
            sb.onClick.AddListener(() => { ProtoSfx.Click(); toggleStart(); });
            var logo = Win98.Panel(start.transform, "Logo", Win98Icons.Get("start"));
            logo.raycastTarget = false;
            logo.rectTransform.TL(3, 2, 16, 16);
            var st = Win98.Label(start.transform, "시작", Win98.Size, Win98.Ink, true, TextAlignmentOptions.Left);
            st.rectTransform.Fill(22, 0, 2, 0);

            var taskList = Win98.Rect(bar.transform, "Tasks");
            taskList.anchorMin = new Vector2(0, 0);
            taskList.anchorMax = new Vector2(1, 1);
            taskList.offsetMin = new Vector2(68, 4);
            taskList.offsetMax = new Vector2(-96, -3);
            var hl = taskList.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 3;
            hl.childControlWidth = true;
            hl.childControlHeight = true;
            hl.childForceExpandWidth = false;
            hl.childForceExpandHeight = true;

            foreach (var a in apps)
            {
                var app = a;
                var img = Win98.Panel(taskList, "Task_" + a.Id, Win98.Raised);
                img.Layout(-1, -1, 112);
                var b = img.gameObject.AddComponent<Button>();
                b.targetGraphic = img;
                b.transition = Selectable.Transition.None;
                var n = b.navigation; n.mode = Navigation.Mode.None; b.navigation = n;
                b.onClick.AddListener(() => { ProtoSfx.Click(); taskClicked(app); });
                var ic = Win98.Panel(img.transform, "Icon", Win98Icons.Get(a.IconKey));
                ic.raycastTarget = false;
                ic.rectTransform.TL(4, 2, 16, 16);
                var t = Win98.Label(img.transform, a.Title, Win98.Size, Win98.Ink, false, TextAlignmentOptions.Left);
                t.rectTransform.Fill(23, 0, 3, 0);
                t.overflowMode = TextOverflowModes.Ellipsis;
                img.gameObject.SetActive(false);
                taskButtons[a] = (b, img, t);
            }

            var tray = Win98.Panel(bar.transform, "Tray", Win98.Thin);
            var trt = tray.rectTransform;
            trt.anchorMin = new Vector2(1, 0); trt.anchorMax = new Vector2(1, 1); trt.pivot = new Vector2(1, 0.5f);
            trt.offsetMin = new Vector2(-92, 4); trt.offsetMax = new Vector2(-4, -3);
            var trayIcon = Win98.Panel(tray.transform, "Messenger", Win98Icons.Get("messenger"));
            trayIcon.rectTransform.TL(4, 2, 16, 16);
            trayIcon.gameObject.AddComponent<Win98ClickCatcher>().onDouble = () => open("messenger");
            clock = Win98.Label(tray.transform, "", Win98.Size, Win98.Ink, false, TextAlignmentOptions.Right);
            clock.rectTransform.Fill(22, 0, 6, 0);
        }

        // 열린 창만 버튼을 보이고, 초점이 있는 창의 버튼은 눌린 모양으로 한다
        public void Refresh(Win98Window focused)
        {
            foreach (var kv in taskButtons)
            {
                var w = kv.Key.Window;
                kv.Value.image.gameObject.SetActive(w.IsOpen);
                kv.Value.image.sprite = w.Visible && focused == w ? Win98.Pressed : Win98.Raised;
                kv.Value.label.fontStyle = w.Visible && focused == w ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        // 시작 메뉴가 열려 있으면 시작 버튼을 눌린 모양으로 한다
        public void SetStartPressed(bool on) => startButtonImage.sprite = on ? Win98.Pressed : Win98.Raised;

        public void SetClock(string text)
        {
            if (clock != null) clock.text = text;
        }

        // 깜빡임 시계를 한 프레임 돌린다
        public void Tick() => blink += Time.unscaledDeltaTime;

        // 알림이 온 앱이면 버튼을 보이고 깜빡인다
        public void ShowAttention(ProtoApp a)
        {
            bool on = Mathf.Repeat(blink, 1f) < 0.5f;
            var b = taskButtons[a];
            if (a.Attention)
            {
                b.image.gameObject.SetActive(true);
                b.image.color = on ? Win98.Hex(0x9090FF) : Color.white;
            }
            else b.image.color = Color.white;
        }
    }
}
