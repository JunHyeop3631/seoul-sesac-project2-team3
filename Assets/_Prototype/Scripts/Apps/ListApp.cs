using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 명단: 오늘 걸 번호 목록. 줄을 고르고 [전화 걸기] 또는 [SNS 검색].
    public class ListApp : ProtoApp
    {
        public override string Id => "list";
        public override string Title => "명단";
        public override string IconKey => "list";
        public override Vector2 DefaultSize => new Vector2(452, 236);
        public override Vector2 DefaultPosition => new Vector2(92, 14);

        static readonly float[] ColX = { 4, 62, 96, 196, 262 };
        static readonly string[] Headers = { "이름", "나이", "전화번호", "은행", "메모" };

        readonly List<(Persona p, Image bg, TextMeshProUGUI[] cells)> rows = new List<(Persona, Image, TextMeshProUGUI[])>();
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

            var content = Win98.ScrollList(body, out _, null, 0, 1);
            ((RectTransform)content.parent.parent).Fill(0, 20, 0, 30);

            var db = ProtoGame.I.Db;
            foreach (var p in db.personas)
            {
                var person = p;
                var row = Win98.Panel(content, "Row_" + p.id, Win98.White, new Color(0, 0, 0, 0));
                row.Layout(17);
                var cells = new TextMeshProUGUI[5];
                string[] values = { p.name, p.age.ToString(), p.phone, p.bank, p.memo };
                for (int i = 0; i < 5; i++)
                {
                    var t = Win98.Label(row.transform, values[i]);
                    float w = (i + 1 < ColX.Length ? ColX[i + 1] : 420) - ColX[i] - 4;
                    t.rectTransform.TL(ColX[i], 2, w, 14);
                    t.overflowMode = TextOverflowModes.Ellipsis;
                    cells[i] = t;
                }
                var click = row.gameObject.AddComponent<Win98ClickCatcher>();
                click.onDown = () => Select(person);
                click.onDouble = () => { Select(person); CallSelected(); };
                rows.Add((p, row, cells));
            }

            var call = Win98.Button(body, "전화 걸기", CallSelected);
            call.GetComponent<RectTransform>().TL(0, 0, 84, 24);
            Bottom(call.GetComponent<RectTransform>(), 0);
            var sns = Win98.Button(body, "SNS 검색", SearchSelected);
            Bottom(sns.GetComponent<RectTransform>(), 90);

            status = Win98.Label(body, "", Win98.Size, Win98.Shadow);
            var srt = status.rectTransform;
            srt.anchorMin = new Vector2(0, 0); srt.anchorMax = new Vector2(1, 0); srt.pivot = new Vector2(0, 0);
            srt.offsetMin = new Vector2(186, 4); srt.offsetMax = new Vector2(0, 20);
            status.text = $"오늘 명단 {db.personas.Length}명";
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
                foreach (var c in r.cells) c.color = on ? Color.white : Win98.Ink;
            }
        }

        void CallSelected()
        {
            if (selected == null) return;
            var phone = Desktop.Open<PhoneApp>();
            phone.SetNumber(selected.phone);
        }

        void SearchSelected()
        {
            if (selected == null) return;
            var web = Desktop.Open<BrowserApp>();
            web.Search(selected.name);
        }
    }
}
