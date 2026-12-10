using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 명단: 오늘 걸 번호 목록. 줄을 고르고 [전화 걸기] 또는 [SNS 검색].
    public class ListApp : ProtoApp
    {
        readonly ProtoDatabase db;
        readonly IAppLauncher launcher;
        readonly IRoster todayRoster;

        public ListApp(ProtoDatabase db, IAppLauncher launcher, IRoster todayRoster)
        {
            this.db = db;
            this.launcher = launcher;
            this.todayRoster = todayRoster;
        }

        public override string Id => "list";
        public override string Title => "명단";
        public override string IconKey => "list";
        public override Vector2 DefaultSize => new Vector2(452, 236);
        public override Vector2 DefaultPosition => new Vector2(92, 14);

        static readonly float[] ColX = { 4, 62, 96, 196, 262 };
        static readonly string[] Headers = { "이름", "나이", "전화번호", "은행", "메모" };

        readonly List<(Persona p, Image bg, TextMeshProUGUI[] cells, Color ink)> rows = new List<(Persona, Image, TextMeshProUGUI[], Color)>();
        static readonly Color DoneInk = new Color(0.5f, 0.5f, 0.5f), RefusedInk = new Color(0.45f, 0.2f, 0.2f);
        Persona selected;
        TextMeshProUGUI status;

        public override void Build(RectTransform body)
        {
            var header = Win98.Rect(body, "Header").TopBand(0, 18);
            for (int i = 0; i < Headers.Length; i++)
            {
                float x = ColX[i] - 2;
                float w = (i + 1 < ColX.Length ? ColX[i + 1] : 444) - ColX[i];
                var cell = Win98.Panel(header, "H" + i, Win98.Raised);
                cell.rectTransform.TL(x, 0, w, 18);
                cell.raycastTarget = false;
                var t = Win98.Label(cell.transform, Headers[i]);
                t.rectTransform.Fill(4, 2, 2, 0);
            }

            content = Win98.ScrollList(body, out _, null, 0, 1);
            ((RectTransform)content.parent.parent).Fill(0, 20, 0, 30);

            var call = Win98.Button(body, "전화 걸기", CallSelected);
            call.GetComponent<RectTransform>().TL(0, 0, 84, 24);
            Bottom(call.GetComponent<RectTransform>(), 0);
            var sns = Win98.Button(body, "SNS 검색", SearchSelected);
            Bottom(sns.GetComponent<RectTransform>(), 90);

            status = Win98.Label(body, "", Win98.Size, Win98.Shadow);
            var srt = status.rectTransform;
            srt.anchorMin = new Vector2(0, 0); srt.anchorMax = new Vector2(1, 0); srt.pivot = new Vector2(0, 0);
            srt.offsetMin = new Vector2(186, 4); srt.offsetMax = new Vector2(0, 20);
            Rebuild();
        }

        RectTransform content;
        int builtCount = -1;

        int Signature() => todayRoster.Roster().Count + DayRecord.Paid.Count * 1000 + DayRecord.Refused.Count * 100000;

        // 사기에 성공한 사람: 명단 맨 아래에 줄을 그어 남긴다
        List<Persona> Done()
        {
            var list = new List<Persona>();
            if (db?.personas == null) return list;
            foreach (var p in db.personas)
                if (DayRecord.Paid.Contains(p.id) && (p.day <= DayRecord.Day || p.lead)) list.Add(p);
            return list;
        }

        public override void OnOpened() => Rebuild();

        public override void Tick()
        {
            // 송금·신고로 명단이 바뀌면 다시 그린다
            if (Window != null && Window.Visible && Time.frameCount % 30 == 0 && Signature() != builtCount) Rebuild();
        }

        // 명단에 적힌 값. 출처가 부정확하면 번호·은행이 틀릴 수 있고, 고급 유출 DB를 사면 정확해진다(메인 6-1, 서브 10장)
        static string[] Values(Persona p)
        {
            bool premium = DayRecord.PremiumDb;
            string phone = premium ? p.phone : p.ListPhone;
            string bank = premium ? p.bank : p.ListBank;
            string memo = premium && !string.IsNullOrEmpty(p.listMemo) ? p.listMemo : p.memo;
            if (p.needsSms && !DayRecord.SmsClicked.Contains(p.id)) memo = "[문자 먼저] " + memo;
            if (p.lead) memo = "[문자 클릭] " + memo;
            return new[] { p.name, p.age.ToString(), phone, bank, memo };
        }

        void Rebuild()
        {
            if (content == null) return;
            for (int i = content.childCount - 1; i >= 0; i--) Object.Destroy(content.GetChild(i).gameObject);
            rows.Clear();
            var roster = todayRoster.Roster();
            builtCount = Signature();
            // 순서: 아직 걸 사람 -> 수신 거부한 사람 -> 송금 끝난 사람(줄 그음)
            var ordered = new List<Persona>();
            foreach (var p in roster) if (!DayRecord.Refused.Contains(p.id)) ordered.Add(p);
            foreach (var p in roster) if (DayRecord.Refused.Contains(p.id)) ordered.Add(p);
            var done = Done();
            ordered.AddRange(done);
            foreach (var p in ordered)
            {
                var person = p;
                bool paid = done.Contains(p);
                bool refused = !paid && DayRecord.Refused.Contains(p.id);
                var ink = paid ? DoneInk : refused ? RefusedInk : Win98.Ink;
                var row = Win98.Panel(content, "Row_" + p.id, Win98.White, new Color(0, 0, 0, 0));
                row.Layout(17);
                var cells = new TextMeshProUGUI[5];
                string[] values = Values(p);
                if (paid) values[4] = "송금 완료";
                else if (refused) values[4] = "[수신 거부] " + values[4];
                else if (DayRecord.Contacted.Contains(p.id)) values[4] = "[통화함] " + values[4];
                for (int i = 0; i < 5; i++)
                {
                    var t = Win98.Label(row.transform, paid ? "<s>" + values[i] + "</s>" : values[i], Win98.Size, ink);
                    float w = (i + 1 < ColX.Length ? ColX[i + 1] : 420) - ColX[i] - 4;
                    t.rectTransform.TL(ColX[i], 2, w, 14);
                    t.overflowMode = TextOverflowModes.Ellipsis;
                    cells[i] = t;
                }
                var click = row.gameObject.AddComponent<Win98ClickCatcher>();
                click.onDown = () => Select(person);
                click.onDouble = () => { Select(person); CallSelected(); };
                rows.Add((p, row, cells, ink));
            }
            if (selected != null && !ordered.Contains(selected)) selected = null;
            else if (selected != null) Select(selected);
            int added = 0;
            foreach (var p in roster) if (p.day == DayRecord.Day && DayRecord.Day > 1) added++;
            int left = 0;
            foreach (var p in roster) if (!DayRecord.Refused.Contains(p.id)) left++;
            status.text = $"남은 {left}명" + (done.Count > 0 ? $"  완료 {done.Count}" : "") + (added > 0 ? $" (새로 {added})" : "") + (DayRecord.PremiumDb ? "  고급 DB" : "");
        }

        static void Bottom(RectTransform rt, float x)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.sizeDelta = new Vector2(84, 24);
            rt.anchoredPosition = new Vector2(x, 0);
        }

        void Select(Persona p)
        {
            selected = p;
            foreach (var r in rows)
            {
                bool on = r.p == p;
                r.bg.color = on ? Win98.Selection : new Color(0, 0, 0, 0);
                foreach (var c in r.cells) c.color = on ? Color.white : r.ink;
            }
        }

        void CallSelected()
        {
            if (selected == null) return;
            if (DayRecord.Paid.Contains(selected.id)) { status.text = $"{selected.name}: 이미 송금 끝남. 다시 걸면 들킨다"; ProtoSfx.Play("error", 0.4f); return; }
            var phone = launcher.Open<PhoneApp>();
            phone.SetNumber(Values(selected)[2]);
        }

        void SearchSelected()
        {
            if (selected == null) return;
            var web = launcher.Open<BrowserApp>();
            web.Search(selected.name);
        }
    }
}
