using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 인터넷: 가상의 SNS '마실넷'. 이름으로 찾아 게시글을 읽고 [메모]로 메모장에 옮긴다.
    public class BrowserApp : ProtoApp
    {
        public override string Id => "browser";
        public override string Title => "인터넷";
        public override string IconKey => "browser";
        public override Vector2 DefaultSize => new Vector2(480, 404);
        public override Vector2 DefaultPosition => new Vector2(212, 46);

        static readonly Color SiteGreen = Win98.Hex(0x2E7D4F);
        static readonly Color SiteLine = Win98.Hex(0xD8D8D8);
        static readonly Color LinkBlue = Win98.Hex(0x1A0DAB);

        TMP_InputField address, query;
        RectTransform page;
        ScrollRect scroll;
        readonly Stack<System.Action> history = new Stack<System.Action>();
        System.Action current;

        public override void Build(RectTransform body)
        {
            var back = Win98.Button(body, "뒤로", Back);
            back.GetComponent<RectTransform>().TL(0, 0, 60, 22);
            var lbl = Win98.Label(body, "주소");
            lbl.rectTransform.TL(66, 5, 30, 14);
            address = Win98.Input(body, "");
            address.GetComponent<RectTransform>().TL(96, 0, 376, 22);
            address.readOnly = true;

            page = Win98.ScrollList(body, out scroll, Win98.Field, 6, 8);
            ((RectTransform)page.parent.parent).Fill(0, 26, 0, 0);
            Home();
        }

        void Navigate(System.Action show, bool push = true)
        {
            if (push && current != null) history.Push(current);
            current = show;
            Clear();
            show();
            scroll.verticalNormalizedPosition = 1f;
        }

        void Back()
        {
            if (history.Count == 0) return;
            current = null;
            Navigate(history.Pop(), false);
        }

        void Clear()
        {
            for (int i = page.childCount - 1; i >= 0; i--) { var c = page.GetChild(i).gameObject; c.SetActive(false); Object.Destroy(c); }
        }

        // ---------- 공통 머리 ----------

        void SiteHeader()
        {
            var bar = Win98.Panel(page, "SiteBar", Win98.White, SiteGreen);
            bar.Layout(34);
            var logo = Win98.Label(bar.transform, "마실넷", 24, Color.white, true, TextAlignmentOptions.Left);
            logo.rectTransform.Fill(10, 0, 0, 0);
            var tag = Win98.Label(bar.transform, "이웃과 일상을 나누는 곳", Win98.Size, Win98.Hex(0xCFEBD9), false, TextAlignmentOptions.Right);
            tag.rectTransform.Fill(0, 0, 10, 0);

            var row = Win98.Rect(page, "SearchRow");
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 26;
            query = Win98.Input(row, "이름 또는 별명으로 찾기");
            query.GetComponent<RectTransform>().TL(0, 2, 300, 22);
            query.onSubmit.AddListener(t => Search(t));
            var go = Win98.Button(row, "찾기", () => Search(query.text));
            go.GetComponent<RectTransform>().TL(306, 2, 60, 22);
        }

        void Home()
        {
            Navigate(() =>
            {
                address.text = "http://www.masilnet.co.kr/";
                SiteHeader();
                Text("오늘의 마실", 14, Win98.Ink, true);
                Text("동네 소식, 사진, 안부를 이웃과 나눠 보세요. 친구를 찾으려면 위 검색창에 이름을 적으세요.", Win98.Size, Win98.Shadow);
                Line();
                Text("인기 게시글", Win98.Size, Win98.Ink, true);
                Text("· 김장 끝! 올해는 배추가 달아요 (공감 132)", Win98.Size, LinkBlue);
                Text("· 우리 동네 붕어빵 지도 2026 (공감 98)", Win98.Size, LinkBlue);
                Text("· 수요일마다 하는 성가대 연습 사진 (공감 41)", Win98.Size, LinkBlue);
            }, current != null);
        }

        public static event System.Action<string> Searched;   // 첫 안내(메인 6-11)가 듣는다

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() => Searched = null;

        // 검색에 걸리는 사람: 오늘까지 명단에 오른 사람, 2일차부터는 전임자(서브 5장)
        static IEnumerable<Persona> Searchable()
        {
            var db = ProtoGame.I.Context.Db;
            foreach (var p in db.personas) if (p.day <= DayRecord.Day) yield return p;
            if (db.predecessor != null && DayRecord.Day >= 2) yield return db.predecessor;
        }

        public void Search(string q)
        {
            q = q?.Trim();
            if (string.IsNullOrEmpty(q)) return;
            Searched?.Invoke(q);
            Navigate(() =>
            {
                address.text = "http://www.masilnet.co.kr/search?q=" + q;
                SiteHeader();
                query.SetTextWithoutNotify(q);
                var found = new List<Persona>();
                foreach (var p in Searchable())
                {
                    if (p.posts == null || p.posts.Length == 0) continue;
                    if (p.name.Contains(q) || (!string.IsNullOrEmpty(p.snsName) && p.snsName.Contains(q))) found.Add(p);
                }
                Text($"'{q}' 검색 결과 {found.Count}건", Win98.Size, Win98.Ink, true);
                Line();
                if (found.Count == 0) Text("찾는 사람이 없습니다. 이름을 다시 확인해 주세요.", Win98.Size, Win98.Shadow);
                foreach (var p in found)
                {
                    var person = p;
                    var card = Win98.Rect(page, "Result_" + p.id);
                    card.gameObject.AddComponent<LayoutElement>().preferredHeight = 40;
                    var pic = Win98.Panel(card, "Pic", Win98Icons.Get("user"));
                    pic.rectTransform.TL(0, 4, 32, 32);
                    var name = Win98.Label(card, $"<u>{p.snsName}</u>", Win98.Size, LinkBlue, true);
                    name.rectTransform.TL(40, 4, 380, 16);
                    name.raycastTarget = true;
                    name.gameObject.AddComponent<Win98ClickCatcher>().onClick = () => { ProtoSfx.Click(); Profile(person); };
                    var bio = Win98.Label(card, p.snsBio, Win98.Size, Win98.Shadow);
                    bio.rectTransform.TL(40, 22, 380, 16);
                }
            });
        }

        public void OpenProfile(string personaId)
        {
            var p = ProtoGame.I.Context.Db.FindById(personaId);
            if (p == null && ProtoGame.I.Context.Db.predecessor != null && ProtoGame.I.Context.Db.predecessor.id == personaId) p = ProtoGame.I.Context.Db.predecessor;
            if (p != null) Profile(p);
        }

        void Profile(Persona p)
        {
            Navigate(() =>
            {
                address.text = "http://www.masilnet.co.kr/home/" + p.id;
                SiteHeader();
                var head = Win98.Rect(page, "ProfileHead");
                head.gameObject.AddComponent<LayoutElement>().preferredHeight = 44;
                var pic = Win98.Panel(head, "Pic", Win98Icons.Get("user"));
                pic.rectTransform.TL(0, 4, 32, 32);
                var name = Win98.Label(head, p.snsName, 14, Win98.Ink, true);
                name.rectTransform.TL(40, 4, 380, 18);
                var bio = Win98.Label(head, p.snsBio, Win98.Size, Win98.Shadow);
                bio.rectTransform.TL(40, 24, 380, 16);
                // 명단 번호가 틀렸을 때 찾는 곳(메인 6-1)
                if (!string.IsNullOrEmpty(p.snsPhone)) Text("연락처  " + p.snsPhone, Win98.Size, Win98.Ink);
                Line();
                foreach (var post in p.posts) Post(p, post);
                if (p == ProtoGame.I.Context.Db.predecessor) Watch.Log("전임자 마실넷 열람");
            });
        }

        void Post(Persona p, SnsPost post)
        {
            var box = Win98.Rect(page, "Post");
            var vl = box.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 3;
            vl.padding = new RectOffset(0, 0, 2, 6);
            vl.childControlHeight = true; vl.childControlWidth = true;
            vl.childForceExpandHeight = false; vl.childForceExpandWidth = true;

            var date = Win98.Label(box, post.date, Win98.Size, Win98.Shadow);
            date.Layout(14);
            var text = Win98.Label(box, post.text, Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            text.lineSpacing = 8;
            // 영상 게시물: 딥보이스 원본(서브 2장)
            if (!string.IsNullOrEmpty(post.video))
            {
                string q = post.video == "high" ? "좋음" : post.video == "mid" ? "보통" : "나쁨";
                var v = Win98.Label(box, $"<color=#000080>▶ 영상</color>  목소리: {(string.IsNullOrEmpty(post.voiceOf) ? "?" : post.voiceOf)}   화질 {q}", Win98.Size, Win98.Ink);
                v.Layout(16);
            }

            var row = Win98.Rect(box, "Actions");
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 22;
            var like = Win98.Label(row, "공감  댓글", Win98.Size, Win98.Shadow);
            like.rectTransform.TL(0, 4, 100, 14);

            bool done = !string.IsNullOrEmpty(post.clue) && ProtoGame.I.Context.Clues.Knows(post.clue);
            Button memo = null;
            memo = Win98.Button(row, done ? "메모함" : "메모", () =>
            {
                var clue = string.IsNullOrEmpty(post.clue) ? null : p.FindClue(post.clue);
                if (clue != null) ProtoGame.I.Context.Clues.AddClue(p, clue);
                else ProtoGame.I.Context.Clues.AddNote($"- [{p.name}] {Short(post.text)}");
                memo.interactable = false;
                memo.GetComponentInChildren<TextMeshProUGUI>().text = "메모함";
                memo.GetComponentInChildren<TextMeshProUGUI>().color = Win98.Shadow;
            });
            memo.GetComponent<RectTransform>().TL(372, 0, 64, 22);
            if (done)
            {
                memo.interactable = false;
                memo.GetComponentInChildren<TextMeshProUGUI>().color = Win98.Shadow;
            }
            Line();
        }

        static string Short(string s) => s.Length <= 40 ? s : s.Substring(0, 40) + "...";

        TextMeshProUGUI Text(string s, float size, Color color, bool bold = false)
        {
            var t = Win98.Label(page, s, size, color, bold, TextAlignmentOptions.TopLeft, true);
            return t;
        }

        void Line()
        {
            var l = Win98.Panel(page, "Line", Win98.White, SiteLine);
            l.raycastTarget = false;
            l.Layout(1, 1);
        }
    }
}
