using TMPro;
using UnityEngine;

namespace Game.Prototype
{
    // 18시 평가가 끝나면 게임이 여는 창. 오늘 실적과 할당량, 경고 수를 보여 주고 다음 날로 넘긴다.
    public class DayEndApp : ProtoApp
    {
        readonly IScoreboard scores;
        readonly IDayClose dayClose;

        public DayEndApp(IScoreboard scores, IDayClose dayClose)
        {
            this.scores = scores;
            this.dayClose = dayClose;
        }

        public override string Id => "dayend";
        public override string Title => "근무 종료";
        public override string IconKey => "transfer";
        public override bool Listed => false;
        public override Vector2 DefaultSize => new Vector2(320, 320);
        public override Vector2 DefaultPosition => new Vector2(40, 90);   // 상점 창(440,70)과 겹치지 않게

        TextMeshProUGUI head, rows, values, result;

        public override void Build(RectTransform body)
        {
            var bar = Win98.Panel(body, "Head", Win98.White, Win98.Hex(0x2B2B2B));
            bar.rectTransform.TopBand(0, 26);
            head = Win98.Label(bar.transform, "", 14, Win98.Hex(0xE0E0E0), true, TextAlignmentOptions.Left);
            head.rectTransform.Fill(8, 0, 0, 0);

            var box = Win98.Panel(body, "Rows", Win98.Thin);
            box.rectTransform.TopBand(32, 168);
            rows = Win98.Label(box.transform, "오늘 실적\n할당량\n성공\n순위\n밤사이 지급정지\n내 몫(누적)\n위험도", Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            rows.rectTransform.Fill(10, 10, 10, 6);
            rows.lineSpacing = 10;
            values = Win98.Label(box.transform, "", Win98.Size, Win98.Ink, true, TextAlignmentOptions.TopRight, true);
            values.rectTransform.Fill(10, 10, 10, 6);
            values.lineSpacing = 10;

            result = Win98.Label(body, "", 14, Win98.Ink, true, TextAlignmentOptions.TopLeft, true);
            result.rectTransform.Fill(4, 206, 4, 36);

            var next = Win98.Button(body, "다음 날 출근", NextDay, Win98.Size, true);
            var rt = next.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.sizeDelta = new Vector2(120, 28);
            rt.anchoredPosition = new Vector2(-4, 4);
        }

        public override void OnOpened() => Refresh();

        void Refresh()
        {
            var ranked = scores.Ranked();
            int rank = ranked.IndexOf(scores.Player) + 1;
            head.text = $"{DayRecord.Day}일차 근무 종료";
            values.text = $"{Money.Won(scores.Player.amount)}\n{Money.Won(scores.Quota)}\n{scores.Player.count}건\n{rank}위 / {ranked.Count}명\n" +
                          $"{(dayClose.LostTonight > 0 ? "-" + Money.Won(dayClose.LostTonight) : "없음")}\n{Money.Won(DayRecord.Cut)}\n{DayRecord.RiskWord}";
            if (DayRecord.LastMet)
            {
                result.text = "할당량 달성";
                result.color = Win98.Ink;
            }
            else
            {
                result.text = $"할당량 미달\n경고 {DayRecord.Warnings} / {DayRecord.MaxWarnings}. 한 번 더 미달하면 해고";
                result.color = Win98.Hex(0x8B0000);
            }
        }

        void NextDay()
        {
            ProtoSfx.Click();
            if (dayClose != null) dayClose.NextDay();
        }
    }
}
