using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 사무실 천장 TV: 실시간 순위, 할당량, 뉴스 자막. 누가 성공하면 화면 전체로 알린다.
    // 1280x720 렌더 텍스처 카메라의 캔버스에 붙는다.
    [RequireComponent(typeof(Canvas))]
    public class LeaderboardTv : MonoBehaviour
    {
        public static LeaderboardTv I { get; private set; }

        public const float W = 1280, H = 720;
        const float RowH = 60f, RowTop = 168f;

        static readonly Color Bg = Win98.Hex(0x07090C);
        static readonly Color Panel = Win98.Hex(0x10151B);
        static readonly Color Cold = Win98.Hex(0xD8E4EA);
        static readonly Color Dim = Win98.Hex(0x5D6B75);
        static readonly Color Accent = Win98.Hex(0x7FD3E8);
        static readonly Color Red = Win98.Hex(0xE0473A);

        class Row
        {
            public Agent agent;
            public RectTransform rt;
            public Image bg, bar, frame;
            public TextMeshProUGUI rank, name, amount;
            public float y, targetY;
        }

        readonly List<Row> rows = new List<Row>();
        TextMeshProUGUI clock, ticker, quotaText;
        RectTransform tickerRt, alert;
        Image alertBg, alertFlash;
        TextMeshProUGUI alertTop, alertName, alertAmount;
        readonly Queue<(Agent a, long amount)> queue = new Queue<(Agent, long)>();
        float alertTime = -1f;
        int newsIndex;
        float tickerX;

        // 방 조명이 따라가는 밝기(0~1)
        public float Glow { get; private set; }
        public Color GlowColor { get; private set; } = new Color(0.55f, 0.75f, 0.85f);

        void Awake()
        {
            I = this;
            if (!Win98.Font) Win98.Font = Resources.Load<TMP_FontAsset>("Proto/Fonts/Galmuri11");
            if (!Win98.Bold) Win98.Bold = Resources.Load<TMP_FontAsset>("Proto/Fonts/Galmuri11-Bold");
        }

        void Start()
        {
            Build();
            ProtoGame.I.Context.Scores.Success += OnSuccess;
            ProtoGame.I.Context.Scores.AgentRemoved += OnRemoved;
        }

        void OnDestroy()
        {
            if (ProtoGame.I != null) { ProtoGame.I.Context.Scores.Success -= OnSuccess; ProtoGame.I.Context.Scores.AgentRemoved -= OnRemoved; }
        }

        void Build()
        {
            var root = (RectTransform)transform;
            var bg = Win98.Panel(root, "Bg", Win98.White, Bg);
            bg.rectTransform.Fill();

            var title = Win98.Label(root, "금일 실적", 48, Cold, true);
            title.rectTransform.TL(56, 40, 400, 56);
            quotaText = Win98.Label(root, "", 24, Dim);
            quotaText.rectTransform.TL(60, 104, 700, 28);
            clock = Win98.Label(root, "", 48, Cold, true, TextAlignmentOptions.TopRight);
            clock.rectTransform.TL(W - 460, 40, 400, 56);
            var date = Win98.Label(root, DateText(DayRecord.Day), 24, Dim, false, TextAlignmentOptions.TopRight);
            date.rectTransform.TL(W - 460, 104, 400, 28);

            var line = Win98.Panel(root, "Line", Win98.White, Win98.Hex(0x24303A));
            line.rectTransform.TL(56, 146, W - 112, 2);

            foreach (var a in ProtoGame.I.Context.Scores.Agents) rows.Add(MakeRow(root, a));
            Layout(true);

            // 뉴스 자막
            var band = Win98.Panel(root, "TickerBand", Win98.White, Panel);
            band.rectTransform.TL(0, H - 60, W, 60);
            var tag = Win98.Panel(band.transform, "Tag", Win98.White, Red);
            tag.rectTransform.TL(0, 0, 132, 60);
            var tagText = Win98.Label(tag.transform, "뉴스", 36, Color.white, true, TextAlignmentOptions.Center);
            tagText.rectTransform.Fill();
            var mask = Win98.Rect(band.transform, "Mask").Fill(148, 0, 0, 0);
            mask.gameObject.AddComponent<RectMask2D>();
            ticker = Win98.Label(mask, "", 36, Cold, false, TextAlignmentOptions.Left);
            tickerRt = ticker.rectTransform;
            tickerRt.anchorMin = tickerRt.anchorMax = new Vector2(0, 0.5f);
            tickerRt.pivot = new Vector2(0, 0.5f);
            tickerRt.sizeDelta = new Vector2(3000, 48);
            NextNews();

            // 전체 화면 알림
            alert = Win98.Rect(root, "Alert").Fill();
            alertBg = alert.gameObject.AddComponent<Image>();
            alertBg.color = Win98.Hex(0x020304);
            alertTop = Win98.Label(alert, "입금 확인", 36, Accent, true, TextAlignmentOptions.Center);
            alertTop.rectTransform.TL(0, 150, W, 48);
            alertName = Win98.Label(alert, "", 96, Color.white, true, TextAlignmentOptions.Center);
            alertName.rectTransform.TL(0, 230, W, 110);
            alertAmount = Win98.Label(alert, "", 120, Color.white, true, TextAlignmentOptions.Center);
            alertAmount.rectTransform.TL(0, 360, W, 140);
            var al = Win98.Panel(alert, "Rule", Win98.White, Accent);
            al.rectTransform.TL(W / 2 - 220, 530, 440, 4);
            alertFlash = Win98.Panel(alert, "Flash", Win98.White, Color.white);
            alertFlash.rectTransform.Fill();
            alert.gameObject.SetActive(false);

            // 공지(실장님 공지, 사내 방송) 띠
            notice = Win98.Panel(root, "Notice", Win98.White, Win98.Hex(0x14080A)).rectTransform;
            notice.TL(0, 250, W, 220);
            noticeTitle = Win98.Label(notice, "", 34, Red, true, TextAlignmentOptions.Center);
            noticeTitle.rectTransform.TL(0, 28, W, 44);
            noticeText = Win98.Label(notice, "", 44, Color.white, true, TextAlignmentOptions.Center, true);
            noticeText.rectTransform.TL(80, 86, W - 160, 120);
            notice.gameObject.SetActive(false);
        }

        RectTransform notice;
        TextMeshProUGUI noticeTitle, noticeText;
        float noticeTime = -1f;
        readonly Queue<(string title, string text)> notices = new Queue<(string, string)>();
        readonly List<string> breaking = new List<string>();

        // 오늘 날짜(1일차가 12월 4일 목요일)
        public static string DateText(int day)
        {
            string[] dow = { "목", "금", "토", "일", "월", "화", "수" };
            int d = 3 + Mathf.Max(1, day);
            return $"12월 {d}일 {dow[(day - 1) % 7]}요일";
        }

        // 실장님 공지, 사내 방송(메인 6-8, 6-9)
        public void Notice(string title, string text) => notices.Enqueue((title, text));

        // 속보: 자막 맨 앞에 끼워 넣고 공지로도 띄운다
        public void Breaking(string text)
        {
            breaking.Add(text);
            tickerX = -99999f;
            Notice("속보", text);
        }

        Row MakeRow(RectTransform root, Agent a)
        {
            var r = new Row { agent = a };
            var bg = Win98.Panel(root, "Row_" + a.name, Win98.White, Panel);
            r.bg = bg;
            r.rt = bg.rectTransform;
            r.rt.TL(56, RowTop, W - 112, RowH - 8);
            r.rank = Win98.Label(r.rt, "", 36, Dim, true, TextAlignmentOptions.Center);
            r.rank.rectTransform.TL(0, 4, 72, 44);
            r.name = Win98.Label(r.rt, a.name, 36, Cold, true);
            r.name.rectTransform.TL(88, 4, 200, 44);
            var track = Win98.Panel(r.rt, "Track", Win98.White, Win98.Hex(0x1A222A));
            track.rectTransform.TL(300, 18, 560, 16);
            r.bar = Win98.Panel(track.transform, "Bar", Win98.White, Accent);
            var brt = r.bar.rectTransform;
            brt.anchorMin = Vector2.zero; brt.anchorMax = new Vector2(0, 1); brt.pivot = new Vector2(0, 0.5f);
            brt.offsetMin = brt.offsetMax = Vector2.zero;
            r.amount = Win98.Label(r.rt, "", 36, Cold, true, TextAlignmentOptions.TopRight);
            r.amount.rectTransform.TL(872, 4, 280, 44);
            if (a.isPlayer)
            {
                r.frame = Win98.Panel(r.rt, "Frame", Win98.Thin, Color.white);
                r.frame.rectTransform.Fill(-3, -3, -3, -3);
                r.frame.type = Image.Type.Sliced;
                r.frame.fillCenter = false;
            }
            return r;
        }

        void Layout(bool snap)
        {
            var ranked = ProtoGame.I.Context.Scores.Ranked();
            long quota = ProtoGame.I.Context.Scores.Quota;
            for (int i = 0; i < ranked.Count; i++)
            {
                var r = rows.Find(x => x.agent == ranked[i]);
                if (r == null) continue;
                bool last = i == ranked.Count - 1;
                float target = RowTop + i * RowH;
                r.y = snap ? target : r.y;
                r.rank.text = (i + 1).ToString();
                r.amount.text = Money.Won(r.agent.amount);
                float fill = Mathf.Clamp01(r.agent.amount / (float)quota);
                r.bar.rectTransform.anchorMax = new Vector2(fill, 1);
                var main = last ? Red : r.agent.isPlayer ? Color.white : Cold;
                r.name.color = main;
                r.amount.color = main;
                r.rank.color = last ? Red : r.agent.isPlayer ? Color.white : Dim;
                r.bar.color = last ? Red : r.agent.amount >= quota ? Win98.Hex(0x9BE38A) : Accent;
                r.bg.color = r.agent.isPlayer ? Win98.Hex(0x1A2530) : last ? Win98.Hex(0x1C0F0E) : Panel;
                r.name.text = r.agent.isPlayer ? r.agent.name + "  (나)" : r.agent.name;
                r.rt.gameObject.name = "Row_" + i;
                r.targetY = target;
            }
        }

        void OnSuccess(Agent a, long amount) => queue.Enqueue((a, amount));

        // 처분된 사람의 줄: 몇 번 깜빡이다 꺼지고, 아래 줄들이 위로 올라온다
        void OnRemoved(Agent a)
        {
            var r = rows.Find(x => x.agent == a);
            if (r != null) StartCoroutine(RemoveRow(r));
        }

        System.Collections.IEnumerator RemoveRow(Row r)
        {
            float t = 0f;
            while (t < 1.1f)
            {
                t += Time.unscaledDeltaTime;
                r.rt.gameObject.SetActive(Mathf.Repeat(t, 0.22f) < 0.13f);
                yield return null;
            }
            rows.Remove(r);
            Destroy(r.rt.gameObject);
            Layout(false);
        }

        void NextNews()
        {
            if (breaking.Count > 0)
            {
                ticker.text = breaking[0];
                breaking.RemoveAt(0);
                tickerX = W;
                return;
            }
            // 날짜별 뉴스(서브 1장)가 있으면 그것을, 없으면 기본 뉴스
            var today = ProtoGame.I.Context.Db.DayExact(DayRecord.Day);
            var news = today?.news != null && today.news.Length > 0 ? today.news : ProtoGame.I.Context.Db.news;
            if (news == null || news.Length == 0) { ticker.text = ""; return; }
            ticker.text = news[newsIndex % news.Length];
            newsIndex++;
            tickerX = W;
        }

        void Update()
        {
            if (ProtoGame.I == null || rows.Count == 0) return;
            clock.text = ProtoGame.I.Context.Clock.ClockText;
            quotaText.text = $"1인 할당량 {Money.Won(ProtoGame.I.Context.Scores.Quota)}   마감 오후 6:00";

            float dt = Time.unscaledDeltaTime;
            foreach (var r in rows)
            {
                r.y = Mathf.Lerp(r.y, r.targetY, 1f - Mathf.Exp(-dt * 6f));
                r.rt.anchoredPosition = new Vector2(56, -Mathf.Round(r.y));
            }

            tickerX -= dt * 120f;
            tickerRt.anchoredPosition = new Vector2(Mathf.Round(tickerX), 0);
            if (tickerX < -ticker.preferredWidth - 40f) NextNews();

            // 공지
            if (noticeTime < 0f && alertTime < 0f && notices.Count > 0)
            {
                var (nt, nx) = notices.Dequeue();
                noticeTitle.text = nt;
                noticeText.text = nx;
                notice.gameObject.SetActive(true);
                notice.SetAsLastSibling();
                noticeTime = 0f;
            }
            if (noticeTime >= 0f)
            {
                noticeTime += dt;
                noticeTitle.color = Mathf.Repeat(noticeTime, 0.8f) < 0.5f ? Red : Win98.Hex(0x601818);
                if (noticeTime > 6f) { noticeTime = -1f; notice.gameObject.SetActive(false); }
            }

            // 알림
            if (alertTime < 0f && queue.Count > 0)
            {
                var (a, amount) = queue.Dequeue();
                alertName.text = a.isPlayer ? a.name + "  (나)" : a.name;
                alertAmount.text = Money.Won(amount);
                alertTime = 0f;
                alert.gameObject.SetActive(true);
                alert.SetAsLastSibling();
                Layout(false);
            }
            if (alertTime >= 0f)
            {
                alertTime += dt;
                float flash = Mathf.Clamp01(1f - alertTime / 0.35f);
                alertFlash.color = new Color(1, 1, 1, flash * 0.9f);
                bool blinkOn = alertTime > 0.35f && Mathf.Repeat(alertTime, 0.5f) < 0.36f;
                alertAmount.color = blinkOn || alertTime > 2f ? Color.white : Accent;
                Glow = 0.35f + flash * 1.6f;
                GlowColor = Color.Lerp(new Color(0.55f, 0.75f, 0.85f), Color.white, flash);
                if (alertTime > 3.6f)
                {
                    alertTime = -1f;
                    alert.gameObject.SetActive(false);
                }
            }
            else
            {
                Glow = 0.32f;
                GlowColor = new Color(0.55f, 0.75f, 0.85f);
            }
        }
    }
}
