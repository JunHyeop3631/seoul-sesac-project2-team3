using TMPro;
using UnityEngine;

namespace Game.Prototype
{
    // 실장님 상점(서브 10장). 퇴근 뒤에만 열린다. 내 몫(실적의 10%)으로 장비를 산다.
    // 고급 유출 DB(다음 날 명단 정확), 목소리 변조기 업그레이드, 새 발신 번호, 실장님께 성의(경고 1회 삭제).
    public class ShopApp : ProtoApp
    {
        readonly IScoreboard scores;
        readonly IRiskMeter risk;

        public ShopApp(IScoreboard scores, IRiskMeter risk)
        {
            this.scores = scores;
            this.risk = risk;
        }

        public override string Id => "shop";
        public override string Title => "장비 주문";
        public override string IconKey => "shop";
        public override bool Listed => false;
        public override Vector2 DefaultSize => new Vector2(340, 290);
        public override Vector2 DefaultPosition => new Vector2(440, 70);

        TextMeshProUGUI wallet, msg;
        RectTransform list;

        class Item
        {
            public string name, desc;
            public long price;
            public System.Func<bool> can;
            public System.Action buy;
        }

        Item[] items;

        public override void Build(RectTransform body)
        {
            items = new[]
            {
                new Item { name = "고급 유출 DB", desc = "내일 명단의 번호·은행·메모가 정확해진다", price = 3_000_000,
                    can = () => !DayRecord.PremiumDbTomorrow, buy = () => DayRecord.PremiumDbTomorrow = true },
                new Item { name = "변조기 업그레이드", desc = "역할을 넘길 때 같은 목소리로 들킬 일이 줄어든다", price = 8_000_000,
                    can = () => DayRecord.VoiceUpgrade < 2, buy = () => DayRecord.VoiceUpgrade++ },
                new Item { name = "새 발신 번호", desc = "신고가 쌓인 번호를 버린다. 위험도 -5", price = 2_000_000,
                    can = () => DayRecord.NumberReports > 0 || DayRecord.NumberBlocked,
                    buy = () => { DayRecord.NumberIndex++; DayRecord.NumberReports = 0; DayRecord.NumberBlocked = false; risk.AddRisk(-5f, "번호 교체"); } },
                new Item { name = "실장님께 성의", desc = "경고 하나를 없던 일로. 한 번뿐", price = 10_000_000,
                    can = () => !DayRecord.GratitudeUsed && DayRecord.Warnings > 0,
                    buy = () => { DayRecord.GratitudeUsed = true; DayRecord.Warnings = Mathf.Max(0, DayRecord.Warnings - 1); } },
            };

            wallet = Win98.Label(body, "", 14, Win98.Ink, true);
            wallet.rectTransform.TopBand(0, 22);
            list = Win98.Rect(body, "Items").Fill(0, 26, 0, 30);
            msg = Win98.Label(body, "", Win98.Size, Win98.Hex(0x800000), false, TextAlignmentOptions.Left, true);
            msg.rectTransform.BottomBand(2, 24);
        }

        public override void OnOpened() => Refresh();

        void Refresh()
        {
            wallet.text = $"내 몫 잔액  {Money.Won(DayRecord.Cut)}";
            for (int i = list.childCount - 1; i >= 0; i--) Object.Destroy(list.GetChild(i).gameObject);
            float y = 0;
            foreach (var it in items)
            {
                var item = it;
                var row = Win98.Panel(list, "Row", Win98.Thin);
                row.rectTransform.TopBand(y, 54);
                var t = Win98.Label(row.transform, $"<b>{it.name}</b>  {Money.Won(it.price)}\n<color=#505050>{it.desc}</color>", Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
                t.rectTransform.Fill(6, 5, 70, 2);
                bool ok = it.can() && DayRecord.Cut >= it.price;
                var b = Win98.Button(row.transform, ok ? "주문" : "불가", () => Buy(item));
                b.interactable = ok;
                var rt = b.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(1, 0.5f);
                rt.pivot = new Vector2(1, 0.5f);
                rt.sizeDelta = new Vector2(56, 24);
                rt.anchoredPosition = new Vector2(-6, 0);
                y += 58;
            }
        }

        void Buy(Item it)
        {
            if (!it.can() || DayRecord.Cut < it.price) return;
            DayRecord.Cut -= it.price;
            it.buy();
            ProtoSfx.Play("transfer_ok", 0.6f);
            msg.text = $"'{it.name}' 주문 완료. 실장님: 잘 생각했어.";
            Watch.Log($"장비 주문: {it.name}");
            // 퇴근 때 이미 저장했으므로 다시 저장
            if (DayRecord.Day < DayRecord.LastDay) DayRecord.Save(DayRecord.Day + 1, DayRecord.Total + scores.Player.amount);
            Refresh();
        }
    }
}
