using TMPro;
using UnityEngine;

namespace Game.Prototype
{
    // 메일(서브 5·9장). 바깥 세상 소식이 가끔 들어온다(가족, 은행, 전임자 가족).
    // 임시 보관함에는 전임자가 쓰다 만 메일이 있다. 밖으로 답장을 보내려 하면 실장님이 검열한다.
    public class MailApp : ProtoApp, IMailDrop
    {
        readonly ProtoDatabase db;
        readonly IBossVoice boss;
        readonly INotifier notifier;
        readonly IRiskMeter risk;

        public MailApp(ProtoDatabase db, IBossVoice boss, INotifier notifier, IRiskMeter risk)
        {
            this.db = db;
            this.boss = boss;
            this.notifier = notifier;
            this.risk = risk;
        }

        public override string Id => "mail";
        public override string Title => "메일";
        public override string IconKey => "mail";
        public override bool Work => false;
        public override Vector2 DefaultSize => new Vector2(440, 310);
        public override Vector2 DefaultPosition => new Vector2(170, 60);

        RectTransform list;
        TextMeshProUGUI view;
        TMP_InputField reply;
        bool drafts, arrivedToday;
        MailItem open;

        public void Arrive()
        {
            arrivedToday = true;
            ProtoSfx.Play("notify", 0.6f);
            notifier.ShowBalloon("메일", "새 메일 1통");
            Attention = true;
            if (Window != null && Window.IsOpen) Fill();
        }

        public override void Build(RectTransform body)
        {
            var inbox = Win98.Button(body, "받은 편지함", () => { drafts = false; Fill(); });
            inbox.GetComponent<RectTransform>().TL(0, 0, 100, 22);
            var dr = Win98.Button(body, "임시 보관함", () => { drafts = true; Fill(); });
            dr.GetComponent<RectTransform>().TL(104, 0, 100, 22);

            list = Win98.ScrollList(body, out _, Win98.Field, 1, 3);
            ((RectTransform)list.parent.parent).TopBand(26, 90);

            var pv = Win98.Panel(body, "View", Win98.Field);
            pv.rectTransform.Fill(0, 120, 0, 30);
            view = Win98.Label(pv.transform, "", Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            view.rectTransform.Fill(6, 6, 6, 6);
            view.lineSpacing = 4;

            reply = Win98.Input(body, "답장 쓰기");
            reply.GetComponent<RectTransform>().BottomBand(2, 24, 0, 64);
            var send = Win98.Button(body, "보내기", Send);
            var rt = send.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1, 0); rt.pivot = new Vector2(1, 0);
            rt.sizeDelta = new Vector2(60, 24); rt.anchoredPosition = new Vector2(0, 2);
        }

        public override void OnOpened() => Fill();

        bool Visible(MailItem m) => m.draft == drafts && (m.draft ? DayRecord.Day >= 2 : m.day < DayRecord.Day || (m.day == DayRecord.Day && arrivedToday));

        void Fill()
        {
            for (int i = list.childCount - 1; i >= 0; i--) Object.Destroy(list.GetChild(i).gameObject);
            int n = 0;
            if (db.mails != null)
                for (int i = db.mails.Length - 1; i >= 0; i--)
                {
                    var m = db.mails[i];
                    if (!Visible(m)) continue;
                    n++;
                    bool unread = !m.draft && !DayRecord.MailRead.Contains(m.id);
                    var mail = m;
                    var b = Win98.Button(list, (unread ? "● " : "   ") + (m.draft ? "(받는 사람 없음)" : m.from) + "  —  " + m.subject, () => Show(mail));
                    b.Layout(20);
                    var t = b.GetComponentInChildren<TextMeshProUGUI>();
                    t.alignment = TextAlignmentOptions.Left;
                    if (unread) t.fontStyle = FontStyles.Bold;
                }
            if (n == 0) Win98.Label(list, "메일 없음", Win98.Size, Win98.Shadow).Layout(18);
            view.text = "";
            open = null;
        }

        void Show(MailItem m)
        {
            open = m;
            bool first = DayRecord.MailRead.Add(m.id);
            view.text = $"<b>{m.subject}</b>\n<color=#606060>보낸 사람: {(m.draft ? "나 (전임자 계정)" : m.from)}</color>\n\n{m.body}";
            if (first) Watch.Log($"메일 열람: {m.subject}");
        }

        // 바깥으로 보내는 메일은 전부 실장님 서버를 거친다
        void Send()
        {
            string text = reply.text.Trim();
            if (string.IsNullOrEmpty(text)) return;
            reply.text = "";
            Watch.Log($"외부 메일 발송 시도: {text}");
            ProtoSfx.Play("error", 0.6f);
            view.text = "<color=#B00000>보내기 실패\n\n관리자 정책에 따라 외부 메일 발송이 차단되었습니다.</color>";
            boss?.PostLine(b => b.mailCensor);
            risk.AddRisk(1f, "외부 메일 시도");
        }
    }
}
