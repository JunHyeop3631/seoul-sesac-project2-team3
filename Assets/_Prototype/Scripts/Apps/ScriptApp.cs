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
        readonly ICallStatus calls;
        readonly IDayPlan plan;

        public ScriptApp(ICallStatus calls, IDayPlan plan)
        {
            this.calls = calls;
            this.plan = plan;
        }

        public override string Id => "script";
        public override string Title => "대본";
        public override string IconKey => "script";
        public override Vector2 DefaultSize => new Vector2(380, 330);
        public override Vector2 DefaultPosition => new Vector2(60, 200);

        readonly List<(Image img, TextMeshProUGUI label)> tabs = new List<(Image, TextMeshProUGUI)>();
        RectTransform content;
        int shown = -1;
        int currentStage;
        string callScheme;
        List<ScriptDoc> docs;
        RectTransform body;

        public override void Build(RectTransform body)
        {
            this.body = body;
            BuildTabs();

            CallEvents.StageChanged += OnStage;
            CallEvents.PhaseChanged += OnPhase;
            CallEvents.SchemeChanged += OnScheme;
        }

        // 날짜에 따라 대본이 늘어난다(서브 1장). 한 줄에 셋씩
        void BuildTabs()
        {
            foreach (var t in tabs) if (t.img) Object.Destroy(t.img.gameObject);
            tabs.Clear();
            if (content != null) Object.Destroy(content.parent.parent.gameObject);
            docs = plan.Scripts();
            const int perRow = 3;
            const float w = 122f;
            for (int i = 0; i < docs.Count; i++)
            {
                int idx = i;
                var tab = Win98.Panel(body, "Tab" + i, Win98.Raised);
                tab.rectTransform.TL((i % perRow) * (w + 2), (i / perRow) * 24, w, 22);
                var t = Win98.Label(tab.transform, docs[i].title, 12, Win98.Ink, false, TextAlignmentOptions.Center);
                t.rectTransform.Fill(2, 0, 2, 0);
                t.overflowMode = TextOverflowModes.Ellipsis;
                tab.gameObject.AddComponent<Win98ClickCatcher>().onClick = () => { ProtoSfx.Click(); Show(idx); };
                tabs.Add((tab, t));
            }
            int rows = Mathf.Max(1, (docs.Count + perRow - 1) / perRow);
            content = Win98.ScrollList(body, out _, Win98.Field, 6, 8);
            ((RectTransform)content.parent.parent).Fill(0, rows * 24, 0, 0);
            shown = -1;
            Show(0);
        }

        public override void OnOpened()
        {
            if (plan.Scripts().Count != docs.Count) BuildTabs();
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
                currentStage = calls.State != null ? calls.State.Stage : 0;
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
            for (int i = 0; i < docs.Count; i++)
                if (docs[i].id == scheme) { shown = -1; Show(i); return; }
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
            if (index == shown || docs == null || docs.Count == 0) return;
            index = Mathf.Clamp(index, 0, docs.Count - 1);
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
            var doc = docs[index];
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
            if (doc.tips != null)
                foreach (var tip in doc.tips)
                {
                    var t = Win98.Label(content, "- " + tip, Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
                    t.lineSpacing = 6;
                }
            // 카드 배송 사칭: 역할 넘기기(서브 2장)
            if (doc.roles != null && doc.roles.Length > 0)
            {
                Win98.Separator(content);
                var t = Win98.Label(content, "역할 순서: " + string.Join(" → ", doc.roles) + "\n역할이 바뀔 때마다 목소리 변조기 프리셋도 바꿀 것.", Win98.Size, Win98.Hex(0x800000), false, TextAlignmentOptions.TopLeft, true);
                t.lineSpacing = 6;
            }
        }
    }
}
