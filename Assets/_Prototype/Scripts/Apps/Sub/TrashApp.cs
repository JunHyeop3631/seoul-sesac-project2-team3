using TMPro;
using UnityEngine;

namespace Game.Prototype
{
    // 휴지통(서브 5장 전임자 이야기). 2일차에 전임자 자리로 옮기면 그가 지운 파일이 날마다 하나씩 보인다.
    // 압축 파일은 비밀번호가 걸려 있다(전임자 마실넷 게시물에 단서). 마지막 파일은 감시 로그로 가는 길.
    // 다섯 개를 모두 찾고 압축을 풀면 탈출 엔딩 조건.
    public class TrashApp : ProtoApp
    {
        readonly ProtoDatabase db;
        readonly INotifier notifier;
        readonly IUnlocks unlocks;

        public TrashApp(ProtoDatabase db, INotifier notifier, IUnlocks unlocks)
        {
            this.db = db;
            this.notifier = notifier;
            this.unlocks = unlocks;
        }

        public override string Id => "trash";
        public override string Title => "휴지통";
        public override string IconKey => "trash";
        public override bool Work => false;
        public override Vector2 DefaultSize => new Vector2(420, 300);
        public override Vector2 DefaultPosition => new Vector2(140, 80);

        RectTransform list;
        TextMeshProUGUI view;
        TMP_InputField pw;
        TrashFile open;

        public override void Build(RectTransform body)
        {
            list = Win98.ScrollList(body, out _, Win98.Field, 2, 3);
            var lr = (RectTransform)list.parent.parent;
            lr.anchorMin = new Vector2(0, 0); lr.anchorMax = new Vector2(0, 1); lr.pivot = new Vector2(0, 1);
            lr.offsetMin = Vector2.zero; lr.offsetMax = new Vector2(150, 0);

            var pv = Win98.Panel(body, "View", Win98.Field);
            pv.rectTransform.Fill(154, 0, 0, 30);
            view = Win98.Label(pv.transform, "파일을 고르세요", Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            view.rectTransform.Fill(6, 6, 6, 6);
            view.lineSpacing = 4;

            pw = Win98.Input(body, "압축 비밀번호");
            var pr = pw.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(0, 0); pr.anchorMax = new Vector2(1, 0); pr.pivot = new Vector2(0, 0);
            pr.offsetMin = new Vector2(154, 2); pr.offsetMax = new Vector2(-64, 26);
            pw.onSubmit.AddListener(_ => Unzip());
            var b = Win98.Button(body, "풀기", Unzip);
            var br = b.GetComponent<RectTransform>();
            br.anchorMin = br.anchorMax = new Vector2(1, 0); br.pivot = new Vector2(1, 0);
            br.sizeDelta = new Vector2(60, 24); br.anchoredPosition = new Vector2(0, 2);
            ShowPw(false);
        }

        void ShowPw(bool on)
        {
            pw.gameObject.SetActive(on);
            pw.transform.parent.Find("Button")?.gameObject.SetActive(on);
        }

        public override void OnOpened()
        {
            for (int i = list.childCount - 1; i >= 0; i--) Object.Destroy(list.GetChild(i).gameObject);
            int n = 0;
            if (db.trash != null && DayRecord.Day >= 2)
                foreach (var f in db.trash)
                {
                    if (f.day > DayRecord.Day) continue;
                    n++;
                    var file = f;
                    string mark = DayRecord.Trash.Contains(f.id) ? "" : " •";
                    var b = Win98.Button(list, Icon(f.kind) + " " + f.name + mark, () => Show(file));
                    b.Layout(22);
                    var bl = b.GetComponentInChildren<TextMeshProUGUI>();
                    bl.alignment = TextAlignmentOptions.Left;
                    bl.overflowMode = TextOverflowModes.Ellipsis;
                }
            if (n == 0) Win98.Label(list, "비어 있음", Win98.Size, Win98.Shadow).Layout(18);
            Watch.Log("휴지통 열람");
        }

        static string Icon(string kind) => kind == "zip" ? "▤" : kind == "photo" ? "▣" : kind == "mail" ? "✉" : kind == "log" ? "≡" : "□";

        void Show(TrashFile f)
        {
            open = f;
            bool first = DayRecord.Trash.Add(f.id);
            if (f.kind == "zip" && !DayRecord.ZipOpened)
            {
                view.text = $"<b>{f.name}</b>\n\n이 압축 파일은 암호로 보호되어 있습니다.\n\n<color=#808080>힌트: 그 사람이 제일 아끼던 것</color>";
                ShowPw(true);
            }
            else
            {
                view.text = $"<b>{f.name}</b>\n\n{f.body}";
                ShowPw(false);
            }
            if (first)
            {
                ProtoSfx.Play("paper_shuffle", 0.5f);
                if (f.id == "t5")
                {
                    unlocks.NotifyUnlocked();
                    notifier.ShowBalloon("휴지통", "바탕화면에 '감시 로그'가 생겼다.");
                }
            }
        }

        void Unzip()
        {
            if (open == null || open.kind != "zip") return;
            if (!string.IsNullOrEmpty(open.password) && pw.text.Trim().Replace(" ", "") == open.password.Replace(" ", ""))
            {
                DayRecord.ZipOpened = true;
                ProtoSfx.Play("notify", 0.6f);
                Watch.Log("압축 파일 해제");
                pw.text = "";
                Show(open);
            }
            else
            {
                ProtoSfx.Play("error", 0.6f);
                view.text = $"<b>{open.name}</b>\n\n암호가 틀렸습니다.\n\n<color=#808080>힌트: 그 사람이 제일 아끼던 것</color>";
            }
        }
    }
}
