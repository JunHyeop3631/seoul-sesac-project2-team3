using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 업무 메신저: 실장님과의 대화창. 플레이어는 정해진 답만 고를 수 있다.
    public class MessengerApp : ProtoApp
    {
        readonly ProtoDatabase db;
        readonly IBossFeed boss;
        readonly INotifier notifier;

        public MessengerApp(ProtoDatabase db, IBossFeed boss, INotifier notifier)
        {
            this.db = db;
            this.boss = boss;
            this.notifier = notifier;
        }

        public override string Id => "messenger";
        public override string Title => "메신저";
        public override string IconKey => "messenger";
        public override Vector2 DefaultSize => new Vector2(300, 268);
        public override Vector2 DefaultPosition => new Vector2(492, 296);

        RectTransform log;
        ScrollRect scroll;
        bool hooked, scrollPending;
        int shownCount;
        readonly System.Collections.Generic.List<Button> replyButtons = new System.Collections.Generic.List<Button>();

        public override void Build(RectTransform body)
        {
            var head = Win98.Rect(body, "Head").TopBand(0, 24);
            var pic = Win98.Panel(head, "Pic", Win98Icons.Get("user"));
            pic.rectTransform.TL(2, 2, 20, 20);
            var name = Win98.Label(head, "실장님", 14, Win98.Ink, true);
            name.rectTransform.TL(28, 3, 120, 18);
            var state = Win98.Label(head, "● 접속 중", Win98.Size, Win98.Hex(0x008000), false, TextAlignmentOptions.Right);
            state.rectTransform.Fill(0, 5, 4, 0);

            log = Win98.ScrollList(body, out scroll, Win98.Field, 4, 6);
            ((RectTransform)log.parent.parent).Fill(0, 26, 0, 30);

            var replies = db.boss?.replies ?? new[] { "네" };
            float x = 0;
            foreach (var r in replies)
            {
                var text = r;
                var b = Win98.Button(body, r, () => Reply(text));
                replyButtons.Add(b);
                var rt = b.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.pivot = Vector2.zero;
                float w = 24 + r.Length * 12;
                rt.sizeDelta = new Vector2(w, 24);
                rt.anchoredPosition = new Vector2(x, 0);
                x += w + 4;
            }
        }

        // 실장님이 새로 말을 걸었을 때만 한 번 대답할 수 있다
        bool CanReply()
        {
            var log = boss != null ? boss.Log : null;
            return log != null && log.Count > 0 && log[log.Count - 1].fromBoss;
        }

        void Reply(string text)
        {
            if (!CanReply()) return;
            boss.Post(text, false);
        }

        public override void Tick()
        {
            if (!hooked && boss != null)
            {
                hooked = true;
                foreach (var m in boss.Log) Add(m);
                boss.Posted += OnPosted;
            }
            if (scrollPending)
            {
                scrollPending = false;
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition = 0f;
            }
            bool can = CanReply();
            foreach (var b in replyButtons) if (b.interactable != can) b.interactable = can;
        }

        public override void Dispose()
        {
            if (hooked && boss != null) boss.Posted -= OnPosted;
        }

        void OnPosted(BossMessage m)
        {
            Add(m);
            if (m.fromBoss)
            {
                RequestAttention();
                if (!Window.Visible || Desktop.Focused != Window) notifier.ShowBalloon("실장님", m.text);
            }
        }

        void Add(BossMessage m)
        {
            shownCount++;
            string who = m.fromBoss ? "실장님" : "나";
            var color = m.fromBoss ? Win98.Hex(0x800000) : Win98.Navy;
            var head = Win98.Label(log, $"<b>{who}</b>  <color=#808080>{m.time}</color>", Win98.Size, color);
            head.Layout(14);
            var t = Win98.Label(log, m.text, Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            t.margin = new Vector4(10, 0, 0, 4);
            t.lineSpacing = 6;
            scrollPending = true;
        }
    }
}
