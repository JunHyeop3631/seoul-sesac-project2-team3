using TMPro;
using UnityEngine;

namespace Game.Prototype
{
    // 실적 상세(서브 4장). 오늘 실적과 할당량, 내 몫(10%), 실장님이 말하는 졸업 금액, 위험도, 번호 상태를 한눈에.
    public class StatsApp : ProtoApp
    {
        readonly IScoreboard scores;
        readonly IMuleAccount mule;
        readonly IRiskMeter risk;

        public StatsApp(IScoreboard scores, IMuleAccount mule, IRiskMeter risk)
        {
            this.scores = scores;
            this.mule = mule;
            this.risk = risk;
        }

        public override string Id => "stats";
        public override string Title => "실적 상세";
        public override string IconKey => "chart";
        public override Vector2 DefaultSize => new Vector2(330, 300);
        public override Vector2 DefaultPosition => new Vector2(420, 40);

        TextMeshProUGUI keys, values, note;
        RectTransform quotaFill, gradFill, riskFill;
        float clock;

        public override void Build(RectTransform body)
        {
            var box = Win98.Panel(body, "Box", Win98.Thin);
            box.rectTransform.TopBand(0, 168);
            keys = Win98.Label(box.transform, "", Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            keys.rectTransform.Fill(8, 8, 8, 4);
            keys.lineSpacing = 8;
            values = Win98.Label(box.transform, "", Win98.Size, Win98.Ink, true, TextAlignmentOptions.TopRight, true);
            values.rectTransform.Fill(8, 8, 8, 4);
            values.lineSpacing = 8;

            float y = 174;
            Gauge(body, "할당량", Win98.Navy, ref y, out quotaFill);
            Gauge(body, "졸업까지", Win98.Hex(0x008000), ref y, out gradFill);
            Gauge(body, "위험도", Win98.Hex(0xB00000), ref y, out riskFill);
            note = Win98.Label(body, "", 12, Win98.Shadow, false, TextAlignmentOptions.TopLeft, true);
            note.rectTransform.Fill(2, y, 2, 0);
        }

        static void Gauge(RectTransform body, string label, Color c, ref float y, out RectTransform fill)
        {
            var l = Win98.Label(body, label, Win98.Size, Win98.Ink);
            l.rectTransform.TL(2, y + 2, 70, 16);
            var g = Win98.Gauge(body, c, out fill);
            g.rectTransform.anchorMin = new Vector2(0, 1); g.rectTransform.anchorMax = new Vector2(1, 1);
            g.rectTransform.pivot = new Vector2(0, 1);
            g.rectTransform.offsetMin = new Vector2(74, -(y + 18));
            g.rectTransform.offsetMax = new Vector2(-2, -y);
            y += 24;
        }

        public override void OnOpened() => Refresh();

        public override void Tick()
        {
            clock += Time.deltaTime;
            if (clock < 0.5f || Window == null || !Window.Visible) return;
            clock = 0f;
            Refresh();
        }

        void Refresh()
        {
            long total = DayRecord.Total + scores.Player.amount;
            var ranked = scores.Ranked();
            keys.text = "날짜\n오늘 실적\n할당량\n순위\n누적 실적\n내 몫(10%)\n졸업 금액\n대포통장 대기\n발신 번호";
            values.text = $"{DayRecord.Day}일차 / {DayRecord.LastDay}일\n{Money.Won(scores.Player.amount)}\n{Money.Won(scores.Quota)}\n{ranked.IndexOf(scores.Player) + 1}위 / {ranked.Count}명\n" +
                          $"{Money.Won(total)}\n{Money.Won(DayRecord.Cut)}\n{Money.Won(DayRecord.Graduation)}\n" +
                          $"{Money.Won(mule != null ? mule.Waiting : 0)}\n{(DayRecord.NumberBlocked ? "차단됨" : CallerId.Current)}";
            Win98.SetGauge(quotaFill, scores.Quota > 0 ? (float)scores.Player.amount / scores.Quota : 0f);
            Win98.SetGauge(gradFill, DayRecord.Graduation > 0 ? (float)total / DayRecord.Graduation : 0f);
            Win98.SetGauge(riskFill, DayRecord.Risk / 100f);
            note.text = $"위험도 {DayRecord.RiskWord}. 경고 {DayRecord.Warnings}/{DayRecord.MaxWarnings}. 이 번호 신고 {DayRecord.NumberReports}/{risk.BlockAfterReports}." +
                        (DayRecord.GradRaises > 0 ? $"  졸업 금액이 {DayRecord.GradRaises}번 올랐다." : "");
        }
    }
}
