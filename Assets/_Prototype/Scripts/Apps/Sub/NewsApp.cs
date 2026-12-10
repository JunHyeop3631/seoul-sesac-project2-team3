using TMPro;
using UnityEngine;

namespace Game.Prototype
{
    // 뉴스(서브 2·6장). 오늘의 헤드라인은 수법에 녹이면 신뢰 보너스가 된다(뉴스를 따라가는 사칭).
    // 지난날 내가 속인 사람들의 이야기도 기사로 돌아온다.
    public class NewsApp : ProtoApp
    {
        readonly IDayPlan plan;

        public NewsApp(IDayPlan plan)
        {
            this.plan = plan;
        }

        public override string Id => "news";
        public override string Title => "오늘의 뉴스";
        public override string IconKey => "news";
        public override bool Work => false;
        public override Vector2 DefaultSize => new Vector2(420, 320);
        public override Vector2 DefaultPosition => new Vector2(240, 40);

        RectTransform list;

        public override void Build(RectTransform body)
        {
            var bar = Win98.Panel(body, "Head", Win98.White, Win98.Hex(0x202020));
            bar.rectTransform.TopBand(0, 26);
            var t = Win98.Label(bar.transform, "다음뉴스  |  " + GameDate.Text(DayRecord.Day), 13, Color.white, true);
            t.rectTransform.Fill(8, 5, 4, 0);
            list = Win98.ScrollList(body, out _, Win98.White, 8, 8);
            ((RectTransform)list.parent.parent).Fill(0, 28, 0, 0);
        }

        public override void OnOpened()
        {
            for (int i = list.childCount - 1; i >= 0; i--) Object.Destroy(list.GetChild(i).gameObject);
            var today = plan.Today;
            if (today?.headlines != null)
                foreach (var h in today.headlines) Article(h.title, h.body, false);
            // 지난날 피해자 이야기
            foreach (var v in DayRecord.Victims)
            {
                if (v.day >= DayRecord.Day) continue;
                string title = $"\"{Mask(v.name)} 씨\", 전화 한 통에 {Money.Won(v.amount)} 잃어";
                string body = string.IsNullOrEmpty(v.aftermath) ? "경찰은 보이스피싱 조직을 쫓고 있다." : v.aftermath;
                if (v.frozen) body += " 은행의 지급정지로 일부는 돌려받을 수 있게 됐다.";
                Article(title, body, true);
            }
            if (today?.news != null)
                foreach (var n in today.news) Article(n, "", false);
            if (list.childCount == 0) Win98.Label(list, "새 기사 없음", Win98.Size, Win98.Shadow).Layout(18);
            Watch.Log("뉴스 열람");
        }

        static string Mask(string name) => string.IsNullOrEmpty(name) || name.Length < 2 ? name : name[0] + "○" + (name.Length > 2 ? name.Substring(2) : "");

        void Article(string title, string body, bool victim)
        {
            var h = Win98.Label(list, title, 14, victim ? Win98.Hex(0x800000) : Win98.Ink, true, TextAlignmentOptions.TopLeft, true);
            h.Layout(-1, 18);
            if (!string.IsNullOrEmpty(body))
            {
                var b = Win98.Label(list, body, Win98.Size, Win98.Hex(0x303030), false, TextAlignmentOptions.TopLeft, true);
                b.lineSpacing = 4;
            }
            Win98.Separator(list);
        }
    }
}
