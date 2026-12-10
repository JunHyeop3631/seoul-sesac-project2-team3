using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Game.Prototype
{
    // 계좌 관리(서브 4장, 2일차부터). 피해자가 보낸 돈은 대포통장에 머물고, 여기서 옮겨야 실적이 된다.
    // 오래 두면 위험도 +5, 피해자가 신고하면 지급정지. 퇴근 때 남은 돈은 밤사이 묶인다.
    // 계좌 정보를 몰래 복사해 증거 폴더에 모을 수 있다(내부고발 엔딩 조건).
    public class AccountApp : ProtoApp
    {
        readonly IMuleAccount mule;
        readonly IWorkClock workClock;
        readonly IEvidenceCollector evidence;
        readonly INotifier notifier;

        public AccountApp(IMuleAccount mule, IWorkClock workClock, IEvidenceCollector evidence, INotifier notifier)
        {
            this.mule = mule;
            this.workClock = workClock;
            this.evidence = evidence;
            this.notifier = notifier;
            if (mule != null) mule.Deposited += Ping;
        }

        public override string Id => "account";
        public override string Title => "계좌 관리";
        public override string IconKey => "bank";
        public override Vector2 DefaultSize => new Vector2(380, 300);
        public override Vector2 DefaultPosition => new Vector2(240, 60);

        RectTransform list;
        TextMeshProUGUI head, foot;
        bool hooked, dirty = true;
        float clock;

        static readonly string[] Holders = { "박○식", "이○자", "최○훈", "김○숙", "정○호" };

        public override void Build(RectTransform body)
        {
            var bar = Win98.Panel(body, "Head", Win98.White, Win98.Hex(0x003300));
            bar.rectTransform.TopBand(0, 40);
            head = Win98.Label(bar.transform, "", Win98.Size, Win98.Hex(0xB0FFB0), false, TextAlignmentOptions.TopLeft, true);
            head.rectTransform.Fill(6, 4, 6, 2);

            list = Win98.ScrollList(body, out _, Win98.Field, 2, 4);
            ((RectTransform)list.parent.parent).Fill(0, 44, 0, 54);

            foot = Win98.Label(body, "", Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            foot.rectTransform.BottomBand(30, 22);

            var all = Win98.Button(body, "모두 옮기기", MoveAll);
            all.GetComponent<RectTransform>().BottomBand(2, 24, 0, 250);
            var copy = Win98.Button(body, "계좌 정보 복사", CopyEvidence);
            copy.GetComponent<RectTransform>().BottomBand(2, 24, 134, 120);
        }

        public static string HolderToday => Holders[(DayRecord.Day + DayRecord.NumberIndex) % Holders.Length];
        public static string NumberToday => $"352-{(1180 + DayRecord.Day * 47) % 10000:0000}-{(4400 + DayRecord.Day * 311) % 10000:0000}-1{DayRecord.Day}";

        // 통장에 새 돈이 들어오면 창을 고치고 작업 표시줄에서 알린다
        void Ping()
        {
            dirty = true;
            RequestAttention();
        }

        public override void OnOpened() => dirty = true;

        public override void Tick()
        {
            if (!hooked && mule != null)
            {
                hooked = true;
                mule.Changed += () => dirty = true;
            }
            clock += Time.deltaTime;
            if (clock > 1f) { clock = 0f; dirty = true; }
            if (dirty && Window != null && Window.Visible) Refresh();
        }

        void Refresh()
        {
            dirty = false;
            var m = mule;
            head.text = $"농협 {NumberToday}  명의 {HolderToday}\n대기 {Money.Won(m != null ? m.Waiting : 0)}   위험도 {DayRecord.RiskWord}";
            for (int i = list.childCount - 1; i >= 0; i--) Object.Destroy(list.GetChild(i).gameObject);
            if (m == null || m.Entries.Count == 0)
            {
                Win98.Label(list, "아직 들어온 돈이 없음", Win98.Size, Win98.Shadow).Layout(18);
            }
            else
            {
                for (int i = m.Entries.Count - 1; i >= 0; i--) Row(m.Entries[i]);
            }
            foot.text = "1시간 넘게 두면 위험. 퇴근 때 남은 돈은 묶임.";
        }

        void Row(MuleEntry e)
        {
            var row = Win98.Rect(list, "Row");
            row.Layout(24);
            float mins = workClock.Minutes - e.arrived;
            string state = e.moved ? "<color=#008000>옮김</color>" : e.frozen ? "<color=#B00000>지급정지</color>"
                : mins > mule.LingerMinutes ? $"<color=#B00000>{Mathf.FloorToInt(mins)}분 경과</color>" : $"{Mathf.FloorToInt(mins)}분 경과";
            var t = Win98.Label(row, $"{e.from}   {Money.Won(e.amount)}   {state}", Win98.Size, Win98.Ink);
            t.rectTransform.Fill(2, 4, 80, 0);
            t.richText = true;
            if (!e.moved && !e.frozen)
            {
                var entry = e;
                var b = Win98.Button(row, "옮기기", () => Move(entry));
                var rt = b.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(1, 0.5f);
                rt.pivot = new Vector2(1, 0.5f);
                rt.sizeDelta = new Vector2(70, 22);
                rt.anchoredPosition = new Vector2(-2, 0);
            }
        }

        void Move(MuleEntry e)
        {
            if (mule != null && mule.Move(e))
            {
                ProtoSfx.Play("transfer_ok", 0.7f);
                Watch.Log($"대포통장 {Money.Won(e.amount)} 이체");
            }
            dirty = true;
        }

        void MoveAll()
        {
            var m = mule;
            if (m == null) return;
            bool any = false;
            foreach (var e in new List<MuleEntry>(m.Entries)) any |= m.Move(e);
            if (any) ProtoSfx.Play("transfer_ok", 0.7f);
            dirty = true;
        }

        // 내부고발 증거(서브 6장): 대포통장 정보를 하루 한 번 몰래 복사
        void CopyEvidence()
        {
            string id = "acct_" + DayRecord.Day;
            if (!evidence.Collect(id, $"{DayRecord.Day}일차 대포통장 {NumberToday} ({HolderToday}) 거래 내역"))
            {
                notifier.ShowBalloon("계좌 관리", "오늘 계좌 정보는 이미 복사해 두었다.");
                return;
            }
            notifier.ShowBalloon("계좌 관리", "계좌 정보를 몰래 복사했다. 들키면 안 된다.");
        }
    }
}
