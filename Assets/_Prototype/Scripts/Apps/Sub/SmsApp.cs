using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Game.Prototype
{
    // 문자 발송(서브 3장 스미싱, 2일차부터).
    // - 대량 발송: 하루 한 번. 문구에 따라 클릭률이 다르고, 누른 사람이 다음 날 명단에 올라온다. 위험도 +4
    // - 개별 발송: 주민센터 환급 사칭 타깃은 링크를 눌러야 전화를 받는다
    public class SmsApp : ProtoApp
    {
        readonly ProtoDatabase db;
        readonly INotifier notifier;
        readonly IRoster roster;
        readonly IRiskMeter risk;

        public SmsApp(ProtoDatabase db, INotifier notifier, IRoster roster, IRiskMeter risk)
        {
            this.db = db;
            this.notifier = notifier;
            this.roster = roster;
            this.risk = risk;
        }

        public override string Id => "sms";
        public override string Title => "문자 발송";
        public override string IconKey => "sms";
        public override Vector2 DefaultSize => new Vector2(420, 320);
        public override Vector2 DefaultPosition => new Vector2(200, 70);

        RectTransform templates, targets;
        TextMeshProUGUI preview, status;
        SmsTemplate selected;
        static int massDay;

        class Delivery { public Persona p; public float due; public bool click; }
        readonly List<Delivery> deliveries = new List<Delivery>();

        public override void Build(RectTransform body)
        {
            var l1 = Win98.Label(body, "문구", Win98.Size, Win98.Ink, true);
            l1.rectTransform.TopBand(0, 16);
            templates = Win98.ScrollList(body, out _, Win98.Field, 2, 3);
            var tr = (RectTransform)templates.parent.parent;
            tr.anchorMin = new Vector2(0, 1); tr.anchorMax = new Vector2(0.5f, 1); tr.pivot = new Vector2(0, 1);
            tr.offsetMin = new Vector2(0, -150); tr.offsetMax = new Vector2(-2, -18);

            var pv = Win98.Panel(body, "Preview", Win98.Field);
            var pr = pv.rectTransform;
            pr.anchorMin = new Vector2(0.5f, 1); pr.anchorMax = new Vector2(1, 1); pr.pivot = new Vector2(0, 1);
            pr.offsetMin = new Vector2(2, -150); pr.offsetMax = new Vector2(0, -18);
            preview = Win98.Label(pv.transform, "문구를 고르세요", Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            preview.rectTransform.Fill(6, 6, 6, 6);

            var mass = Win98.Button(body, "대량 발송 (5만 건)", MassSend, Win98.Size, true);
            mass.GetComponent<RectTransform>().TopBand(156, 26, 0, 0);

            var l2 = Win98.Label(body, "개별 발송 (명단에서 문자 먼저 보내야 하는 사람)", Win98.Size, Win98.Ink, true);
            l2.rectTransform.TopBand(188, 16);
            targets = Win98.ScrollList(body, out _, Win98.Field, 2, 3);
            ((RectTransform)targets.parent.parent).Fill(0, 206, 0, 22);

            status = Win98.Label(body, "", Win98.Size, Win98.Hex(0x404040), false, TextAlignmentOptions.Left, true);
            status.rectTransform.BottomBand(0, 20);
        }

        public override void OnOpened()
        {
            for (int i = templates.childCount - 1; i >= 0; i--) Object.Destroy(templates.GetChild(i).gameObject);
            if (db.sms != null)
                foreach (var t in db.sms)
                {
                    var tpl = t;
                    var b = Win98.Button(templates, t.label, () => Select(tpl));
                    b.Layout(22);
                }
            RefreshTargets();
            status.text = massDay == DayRecord.Day ? "오늘 대량 발송은 이미 했다." : $"발신 번호 {CallerId.Current}";
        }

        void Select(SmsTemplate t)
        {
            selected = t;
            preview.text = t.text;
        }

        void RefreshTargets()
        {
            for (int i = targets.childCount - 1; i >= 0; i--) Object.Destroy(targets.GetChild(i).gameObject);
            int n = 0;
            foreach (var p in roster.Roster())
            {
                if (!p.needsSms) continue;
                n++;
                var per = p;
                bool clicked = DayRecord.SmsClicked.Contains(p.id);
                var b = Win98.Button(targets, $"{p.name}  {p.ListPhone}" + (clicked ? "  (링크 누름)" : ""), () => SendTo(per));
                b.Layout(22);
                b.interactable = !clicked;
            }
            if (n == 0) Win98.Label(targets, "오늘은 없음", Win98.Size, Win98.Shadow).Layout(18);
        }

        void MassSend()
        {
            if (selected == null) { status.text = "먼저 문구를 고르세요."; return; }
            if (massDay == DayRecord.Day) { status.text = "오늘 대량 발송은 이미 했다. 두 번 하면 번호가 바로 막힌다."; return; }
            massDay = DayRecord.Day;
            int leads = Mathf.Clamp(Mathf.RoundToInt(selected.clickRate * 40f + Random.Range(-0.6f, 0.6f)), 0, 4);
            DayRecord.SmsLeadsTomorrow += leads;
            risk.AddRisk(4f, "문자 대량 발송");
            ProtoSfx.Play("typing_burst", 0.5f);
            status.text = $"50,000건 발송 완료. 링크 클릭 {leads}명. 내일 명단에 올라옵니다.";
            Watch.Log($"문자 대량 발송 '{selected.label}' 클릭 {leads}");
        }

        void SendTo(Persona p)
        {
            if (selected == null) { status.text = "먼저 문구를 고르세요."; return; }
            bool click = selected.refund ? Random.value < 0.85f : Random.value < 0.25f;
            deliveries.Add(new Delivery { p = p, due = Time.time + Random.Range(6f, 14f), click = click });
            status.text = $"{p.name} 님에게 발송했다. 반응을 기다리는 중...";
            Watch.Log($"문자 개별 발송 {p.name}");
            ProtoSfx.Play("click", 0.5f);
        }

        public override void Tick()
        {
            for (int i = deliveries.Count - 1; i >= 0; i--)
            {
                var d = deliveries[i];
                if (Time.time < d.due) continue;
                deliveries.RemoveAt(i);
                if (d.click)
                {
                    DayRecord.SmsClicked.Add(d.p.id);
                    notifier.ShowBalloon("문자 발송", $"{d.p.name} 님이 링크를 눌렀다. 지금 전화하면 받는다.");
                    ProtoSfx.Play("notify", 0.6f);
                }
                else notifier.ShowBalloon("문자 발송", $"{d.p.name} 님은 반응이 없다. 다른 문구로 다시 보내 볼까.");
                if (Window != null && Window.IsOpen) RefreshTargets();
            }
        }
    }
}
