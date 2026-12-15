using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Prototype
{
    // 시작 메뉴: 목록에 보이고 열려 있는 앱을 한 줄씩 놓는다.
    public class StartMenu
    {
        readonly RectTransform root;
        readonly List<ProtoApp> apps;
        readonly Action<string> open;
        readonly Action<bool> startPressed;   // 시작 버튼의 눌린 모양
        readonly DesktopCursor cursor;
        readonly Action openDevMenu;
        RectTransform startMenu;

        public StartMenu(RectTransform root, List<ProtoApp> apps, Action<string> open, Action<bool> startPressed, DesktopCursor cursor, Action openDevMenu)
        {
            this.root = root;
            this.apps = apps;
            this.open = open;
            this.startPressed = startPressed;
            this.cursor = cursor;
            this.openDevMenu = openDevMenu;
        }

        public void Build()
        {
            var menu = Win98.Panel(root, "StartMenu", Win98.Window);
            startMenu = menu.rectTransform;
            startMenu.anchorMin = startMenu.anchorMax = Vector2.zero;
            startMenu.pivot = Vector2.zero;
            float itemH = 22f;
            int items = apps.FindAll(x => x.Listed && x.Unlocked).Count;
            if (openDevMenu != null) items++;
            float h = items * itemH + 8;
            startMenu.sizeDelta = new Vector2(176, h);
            startMenu.anchoredPosition = new Vector2(2, Win98Desktop.TaskbarHeight - 2);

            var band = Win98.Panel(startMenu, "Band", Win98.White, Win98.Shadow);
            band.raycastTarget = false;
            var brt = band.rectTransform;
            brt.anchorMin = new Vector2(0, 0); brt.anchorMax = new Vector2(0, 1); brt.pivot = new Vector2(0, 0.5f);
            brt.offsetMin = new Vector2(3, 3); brt.offsetMax = new Vector2(23, -3);
            var bandText = Win98.Label(band.transform, "<b>업무용</b> PC", 14, Win98.Light, false, TextAlignmentOptions.Left);
            var btr = bandText.rectTransform;
            btr.anchorMin = btr.anchorMax = new Vector2(0.5f, 0);
            btr.pivot = new Vector2(0, 0.5f);
            btr.sizeDelta = new Vector2(h - 10, 20);
            btr.localEulerAngles = new Vector3(0, 0, 90);
            btr.anchoredPosition = new Vector2(0, 6);

            float y = 4;
            if (openDevMenu != null)
            {
                var dev = Win98.Button(startMenu, "개발자 메뉴 [F8]", () => { Close(); openDevMenu(); });
                ((RectTransform)dev.transform).TL(26, y, 146, itemH - 2);
                y += itemH;
            }
            foreach (var a in apps)
            {
                if (!a.Listed || !a.Unlocked) continue;
                var app = a;
                var item = Win98.Panel(startMenu, "Item_" + a.Id, Win98.White, new Color(0, 0, 0, 0));
                item.rectTransform.TL(26, y, 146, itemH - 2);
                var ic = Win98.Panel(item.transform, "Icon", Win98Icons.Get(a.IconKey));
                ic.raycastTarget = false;
                ic.rectTransform.TL(4, (itemH - 2 - 16) / 2, 16, 16);
                var t = Win98.Label(item.transform, a.Title, Win98.Size, Win98.Ink, false, TextAlignmentOptions.Left);
                t.rectTransform.Fill(28, 0, 4, 0);
                var hover = item.gameObject.AddComponent<Win98Hover>();
                hover.background = item;
                hover.label = t;
                item.gameObject.AddComponent<Win98ClickCatcher>().onClick = () => { ProtoSfx.Click(); open(app.Id); };
                y += itemH;
            }
            startMenu.gameObject.SetActive(false);
        }

        // 앱이 새로 열렸을 때 다시 만든다. 열려 있었으면 연 채로 둔다
        public void Rebuild()
        {
            if (startMenu != null)
            {
                bool wasOpen = startMenu.gameObject.activeSelf;
                Object.Destroy(startMenu.gameObject);
                Build();
                if (wasOpen) Toggle();
            }
        }

        public void Toggle()
        {
            bool on = !startMenu.gameObject.activeSelf;
            startMenu.gameObject.SetActive(on);
            startMenu.SetAsLastSibling();
            cursor.Raise();
            startPressed(on);
        }

        public void Close()
        {
            if (startMenu == null || !startMenu.gameObject.activeSelf) return;
            startMenu.gameObject.SetActive(false);
            startPressed(false);
        }
    }
}
