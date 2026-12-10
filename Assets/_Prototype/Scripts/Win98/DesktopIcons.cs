using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.Prototype
{
    // 바탕화면 아이콘: 목록에 보이고 열려 있는 앱을 세로로 채워 놓는다. 누르면 고르고, 두 번 누르면 연다.
    public class DesktopIcons
    {
        readonly RectTransform area;
        readonly IReadOnlyList<ProtoApp> apps;
        readonly Action<string> open;
        readonly Action closeStartMenu;
        readonly List<(Image bg, TextMeshProUGUI label)> icons = new List<(Image, TextMeshProUGUI)>();
        readonly List<GameObject> iconCells = new List<GameObject>();

        public DesktopIcons(RectTransform area, IReadOnlyList<ProtoApp> apps, Action<string> open, Action closeStartMenu)
        {
            this.area = area;
            this.apps = apps;
            this.open = open;
            this.closeStartMenu = closeStartMenu;
        }

        // 아이콘을 지우고 다시 놓는다
        public void Rebuild()
        {
            foreach (var c in iconCells) if (c) Object.Destroy(c);
            iconCells.Clear();
            icons.Clear();
            Build();
        }

        public void Build()
        {
            const float rowH = 64f, colW = 76f;
            int perCol = Mathf.Max(1, Mathf.FloorToInt((Win98Desktop.ScreenSize.y - Win98Desktop.TaskbarHeight - 8f) / rowH));
            int index = 0;
            foreach (var a in apps)
            {
                if (!a.Listed || !a.Unlocked) continue;
                int i = index++;
                var app = a;
                float x = 6 + (i / perCol) * colW, y = 8 + (i % perCol) * rowH;
                var cell = Win98.Rect(area, "Icon_" + a.Id).TL(x, y, 72, 62);
                iconCells.Add(cell.gameObject);
                var hit = cell.gameObject.AddComponent<Image>();
                hit.color = new Color(0, 0, 0, 0);
                var pic = Win98.Panel(cell, "Pic", Win98Icons.Get(a.IconKey));
                pic.raycastTarget = false;
                var prt = pic.rectTransform;
                prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 1);
                prt.pivot = new Vector2(0.5f, 1);
                prt.sizeDelta = new Vector2(32, 32);
                prt.anchoredPosition = new Vector2(0, -2);

                var labelBg = Win98.Panel(cell, "LabelBg", Win98.White, new Color(0, 0, 0, 0));
                labelBg.raycastTarget = false;
                labelBg.rectTransform.TL(2, 37, 68, 16);
                var label = Win98.Label(labelBg.transform, a.Title, Win98.Size, Color.white, false, TextAlignmentOptions.Center);
                label.rectTransform.Fill();

                var click = cell.gameObject.AddComponent<Win98ClickCatcher>();
                click.onDown = () => { closeStartMenu(); Select(i); };
                click.onDouble = () => { Select(-1); open(app.Id); };
                icons.Add((labelBg, label));
            }
        }

        // index 번째 아이콘을 고른 모양으로 한다. -1 이면 아무것도 고르지 않는다
        public void Select(int index)
        {
            for (int i = 0; i < icons.Count; i++)
            {
                bool on = i == index;
                icons[i].bg.color = on ? Win98.Selection : new Color(0, 0, 0, 0);
            }
        }
    }
}
