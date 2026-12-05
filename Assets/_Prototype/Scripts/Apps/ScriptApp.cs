using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 대본: 조직이 나눠 준 단계별 대본. 수법을 고르는 곳이 아니라 읽어 보는 자료임(기획서 메인 6-3).
    // 통화 중에는 플레이어 말에서 판정한 수법의 대본을 띄우고 지금 단계를 강조한다. 판정 전에는 강조하지 않음.
    public class ScriptApp : ProtoApp
    {
        public override string Id => "script";
        public override string Title => "대본";
        public override string IconKey => "script";
        public override Vector2 DefaultSize => new Vector2(330, 318);
        public override Vector2 DefaultPosition => new Vector2(60, 200);

        readonly List<(Image img, TextMeshProUGUI label)> tabs = new List<(Image, TextMeshProUGUI)>();
        RectTransform content;
        int shown = -1;
        int currentStage;
        string callScheme;

        public override void Build(RectTransform body)
        {
            var db = ProtoGame.I.Db;
            float x = 0;
            for (int i = 0; i < db.scripts.Length; i++)
            {
                int idx = i;
                var tab = Win98.Panel(body, "Tab" + i, Win98.Raised);
                float w = i == 0 ? 110 : 150;
                tab.rectTransform.TL(x, 0, w, 22);
                var t = Win98.Label(tab.transform, db.scripts[i].title, Win98.Size, Win98.Ink, false, TextAlignmentOptions.Center);
                t.rectTransform.Fill();
                tab.gameObject.AddComponent<Win98ClickCatcher>().onClick = () => { ProtoSfx.Click(); Show(idx); };
                tabs.Add((tab, t));
                x += w + 2;
            }
            content = Win98.ScrollList(body, out _, Win98.Field, 6, 8);
            ((RectTransform)content.parent.parent).Fill(0, 24, 0, 0);
            Show(0);

            CallEvents.StageChanged += OnStage;
            CallEvents.PhaseChanged += OnPhase;
            CallEvents.SchemeChanged += OnScheme;
        }

        public override void Dispose()
        {
            CallEvents.StageChanged -= OnStage;
            CallEvents.PhaseChanged -= OnPhase;
            CallEvents.SchemeChanged -= OnScheme;
        }

        void OnPhase(CallPhase p)
        {
            if (p == CallPhase.InCall)
            {
                callScheme = null;
                currentStage = CallController.I.State != null ? CallController.I.State.Stage : 0;
                Redraw();
            }
            else if (p == CallPhase.Ended)
            {
                callScheme = null;
                currentStage = 0;
                Redraw();
            }
        }

        void OnScheme(string scheme)
        {
            callScheme = scheme;
            var scripts = ProtoGame.I.Db.scripts;
            for (int i = 0; i < scripts.Length; i++)
                if (scripts[i].id == scheme) { shown = -1; Show(i); return; }
            Redraw();   // 대본이 없는 신분(other)이면 강조만 지움
        }

        void OnStage(int s)
        {
            currentStage = s;
            Redraw();
        }

        void Redraw()
        {
            int k = shown; shown = -1; Show(Mathf.Max(0, k));
        }

        void Show(int index)
        {
            if (index == shown) return;
            shown = index;
            for (int i = 0; i < tabs.Count; i++)
            {
                tabs[i].img.sprite = i == index ? Win98.Window : Win98.Raised;
                tabs[i].label.fontStyle = i == index ? FontStyles.Bold : FontStyles.Normal;
            }
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                var c = content.GetChild(i).gameObject;
                c.SetActive(false);
                Object.Destroy(c);
            }
            var doc = ProtoGame.I.Db.scripts[index];
            bool live = currentStage > 0 && doc.id == callScheme;
            Win98.Label(content, doc.title, 14, Win98.Ink, true);
            for (int i = 0; i < doc.steps.Length; i++)
            {
                bool now = live && currentStage == i + 1;
                bool past = live && currentStage > i + 1;
                string mark = now ? "▶ " : "   ";
                var color = now ? Win98.Navy : past ? Win98.Shadow : Win98.Ink;
                var t = Win98.Label(content, mark + doc.steps[i], Win98.Size, color, now, TextAlignmentOptions.TopLeft, true);
                t.lineSpacing = 6;
            }
            Win98.Separator(content);
            Win98.Label(content, "요령", Win98.Size, Win98.Ink, true);
            foreach (var tip in doc.tips)
            {
                var t = Win98.Label(content, "- " + tip, Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
                t.lineSpacing = 6;
            }
        }
    }
}
