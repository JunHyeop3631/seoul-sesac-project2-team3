using TMPro;
using UnityEngine;

namespace Game.Prototype
{
    // 할당량을 채우면 게임이 여는 창. 바로 퇴근해 평가로 넘어가거나 더 일할 수 있다.
    public class LeaveApp : ProtoApp
    {
        readonly IScoreboard scores;
        readonly IWorkClock clock;

        public LeaveApp(IScoreboard scores, IWorkClock clock)
        {
            this.scores = scores;
            this.clock = clock;
        }

        public override string Id => "leave";
        public override string Title => "퇴근";
        public override string IconKey => "transfer";
        public override bool Listed => false;
        public override Vector2 DefaultSize => new Vector2(300, 150);
        public override Vector2 DefaultPosition => new Vector2(230, 120);

        TextMeshProUGUI body;

        public override void Build(RectTransform root)
        {
            body = Win98.Label(root, "", Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            body.rectTransform.Fill(10, 10, 10, 44);
            body.lineSpacing = 8;

            var go = Win98.Button(root, "지금 퇴근", Leave, Win98.Size, true);
            Place(go.GetComponent<RectTransform>(), -96);
            var stay = Win98.Button(root, "더 일하기", () => { ProtoSfx.Click(); Window.Close(); }, Win98.Size);
            Place(stay.GetComponent<RectTransform>(), -4);
        }

        static void Place(RectTransform rt, float x)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.sizeDelta = new Vector2(88, 28);
            rt.anchoredPosition = new Vector2(x, 6);
        }

        public override void OnOpened()
        {
            body.text = $"오늘 할당량을 채웠음. (실적 {Money.Won(scores.Player.amount)} / {Money.Won(scores.Quota)})\n" +
                        "지금 퇴근하면 바로 오늘 평가로 넘어감. 더 일하면 송금이 들어올 때마다 이 창이 다시 뜸.";
        }

        void Leave()
        {
            ProtoSfx.Click();
            Window.Close();
            clock.EndDayNow();
        }
    }
}
