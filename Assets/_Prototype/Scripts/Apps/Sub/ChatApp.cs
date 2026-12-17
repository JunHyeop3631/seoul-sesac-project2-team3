using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Game.Prototype.Voice;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 톡톡(서브 3장 채팅 사기, 3일차부터). 전화가 아닌 메시지로 하는 사기 네 가지.
    // - 가족 사칭(메신저 피싱): 자녀 말버릇을 SNS에서 찾아 흉내
    // - 로맨스 스캠: 가짜 프로필로 며칠에 걸쳐 신뢰를 쌓음(대화가 다음 날로 이어짐)
    // - 리딩방: 가짜 수익 인증으로 투자금 유도
    // - 중고거래: 안전결제 링크로 유도
    // 답장은 AI(Claude)가 상대 인물 시트와 대화 기록을 보고 쓴다(ChatAi). 키가 없거나 가짜 모드면 정해진 답장을 쓴다.
    // 신뢰가 충분할 때 송금을 요청하면 대포통장으로 입금.
    public class ChatApp : ProtoApp
    {
        readonly ProtoDatabase db;
        readonly IMuleAccount mule;
        readonly INotifier notifier;
        readonly IRiskMeter risk;

        public ChatApp(ProtoDatabase db, IMuleAccount mule, INotifier notifier, IRiskMeter risk)
        {
            this.db = db;
            this.mule = mule;
            this.notifier = notifier;
            this.risk = risk;
        }

        public override string Id => "chat";
        public override string Title => "톡톡";
        public override string IconKey => "chat";
        public override Vector2 DefaultSize => new Vector2(520, 330);
        public override Vector2 DefaultPosition => new Vector2(160, 40);

        RectTransform rooms, log, body;
        ScrollRect scroll;
        TMP_InputField input;
        TextMeshProUGUI head, trustLabel;
        RectTransform profileBox;
        string current;
        bool scrollPending;

        class Pending { public string room; public string text; public float due; public bool pay; }
        readonly List<Pending> pending = new List<Pending>();

        // AI 답장을 기다리는 대화방. 답이 오기 전에는 그 방에서 더 보내지 않는다
        class Asking { public string room; public string text; public bool money; public float start; public Task<ChatAi.Reply> task; }
        readonly List<Asking> asking = new List<Asking>();
        readonly CancellationTokenSource cts = new CancellationTokenSource();
        const float TrustToPay = 60f, MaxDelta = 20f;

        static readonly string[] MoneyWords = { "송금", "이체", "보내", "입금", "계좌", "돈" };

        public override void Build(RectTransform b)
        {
            body = b;
            rooms = Win98.ScrollList(b, out _, Win98.Field, 2, 3);
            var rr = (RectTransform)rooms.parent.parent;
            rr.anchorMin = new Vector2(0, 0); rr.anchorMax = new Vector2(0, 1); rr.pivot = new Vector2(0, 1);
            rr.offsetMin = new Vector2(0, 0); rr.offsetMax = new Vector2(176, 0);

            var right = Win98.Rect(b, "Right").Fill(180, 0, 0, 0);
            var bar = Win98.Panel(right, "Head", Win98.White, Win98.Hex(0xFFE812));
            bar.rectTransform.TopBand(0, 24);
            head = Win98.Label(bar.transform, "대화방을 고르세요", 13, Win98.Ink, true);
            head.rectTransform.Fill(6, 4, 80, 0);
            trustLabel = Win98.Label(bar.transform, "", Win98.Size, Win98.Hex(0x404040), false, TextAlignmentOptions.Right);
            trustLabel.rectTransform.Fill(0, 5, 6, 0);

            log = Win98.ScrollList(right, out scroll, Win98.White, 4, 6);
            ((RectTransform)log.parent.parent).Fill(0, 26, 0, 58);

            input = Win98.Input(right, "메시지 입력");
            input.GetComponent<RectTransform>().BottomBand(30, 24, 0, 60);
            input.onSubmit.AddListener(_ => Send(false));
            var send = Win98.Button(right, "전송", () => Send(false));
            var srt = send.GetComponent<RectTransform>();
            srt.anchorMin = srt.anchorMax = new Vector2(1, 0); srt.pivot = new Vector2(1, 0);
            srt.sizeDelta = new Vector2(56, 24); srt.anchoredPosition = new Vector2(0, 30);
            var pay = Win98.Button(right, "송금 요청", () => Send(true));
            pay.GetComponent<RectTransform>().BottomBand(2, 24, 0, 0);

            profileBox = Win98.Rect(right, "Profiles").Fill(0, 26, 0, 58);
            profileBox.gameObject.SetActive(false);
        }

        ChatTarget Find(string id)
        {
            if (db.chats != null) foreach (var c in db.chats) if (c.id == id) return c;
            return null;
        }

        static string KindName(string k) => k == "family" ? "가족" : k == "romance" ? "로맨스" : k == "reading" ? "리딩방" : k == "used" ? "중고거래" : k;

        public override void OnOpened() => BuildRooms();

        void BuildRooms()
        {
            for (int i = rooms.childCount - 1; i >= 0; i--) Object.Destroy(rooms.GetChild(i).gameObject);
            if (db.chats == null) return;
            foreach (var c in db.chats)
            {
                if (c.day > DayRecord.Day) continue;
                var s = DayRecord.Chat(c.id);
                if (s.lines.Count == 0 && s.trust == 0f) { s.trust = c.startTrust; if (!string.IsNullOrEmpty(c.opener)) s.lines.Add("them|" + c.opener); }
                var t = c;
                string mark = s.done ? " ✓" : s.burned ? " ✕" : "";
                var b = Win98.Button(rooms, $"[{KindName(c.kind)}] {c.name}{mark}", () => OpenRoom(t.id));
                b.Layout(24);
                var bl = b.GetComponentInChildren<TextMeshProUGUI>();
                bl.alignment = TextAlignmentOptions.Left;
                bl.overflowMode = TextOverflowModes.Ellipsis;
            }
            if (current == null && db.chats.Length > 0) foreach (var c in db.chats) if (c.day <= DayRecord.Day) { OpenRoom(c.id); break; }
        }

        void OpenRoom(string id)
        {
            current = id;
            var c = Find(id);
            var s = DayRecord.Chat(id);
            head.text = c.name;
            for (int i = log.childCount - 1; i >= 0; i--) Object.Destroy(log.GetChild(i).gameObject);
            foreach (var l in s.lines) AddBubble(l);
            if (!string.IsNullOrEmpty(c.goal)) AddBubble("goal|목표: " + c.goal);
            UpdateTrust();
            bool needProfile = c.kind == "romance" && string.IsNullOrEmpty(s.profile);
            ShowProfiles(needProfile);
            Watch.Log($"톡톡 '{c.name}' 대화방");
        }

        // 로맨스 스캠: 먼저 가짜 프로필을 고른다
        void ShowProfiles(bool on)
        {
            profileBox.gameObject.SetActive(on);
            ((RectTransform)log.parent.parent).gameObject.SetActive(!on);
            if (!on) return;
            for (int i = profileBox.childCount - 1; i >= 0; i--) Object.Destroy(profileBox.GetChild(i).gameObject);
            var bg = Win98.Panel(profileBox, "Bg", Win98.Field);
            bg.rectTransform.Fill();
            var t = Win98.Label(profileBox, "가짜 프로필을 고르세요. 상대 취향에 맞을수록 처음부터 호감이 높다.", Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            t.rectTransform.TopBand(6, 34, 6, 6);
            var list = db.romanceProfiles ?? new[] { "제임스|미군 의사|시리아 파병 중. 곧 한국에 갑니다" };
            float y = 44;
            foreach (var p in list)
            {
                var prof = p;
                var parts = p.Split('|');
                string label = parts.Length >= 3 ? $"{parts[0]} · {parts[1]}\n{parts[2]}" : p;
                var b = Win98.Button(profileBox, label, () => PickProfile(prof));
                b.GetComponent<RectTransform>().TopBand(y, 40, 6, 6);
                var lt = b.GetComponentInChildren<TextMeshProUGUI>();
                lt.textWrappingMode = TextWrappingModes.Normal;
                y += 44;
            }
        }

        void PickProfile(string prof)
        {
            var c = Find(current);
            var s = DayRecord.Chat(current);
            s.profile = prof;
            if (c.want != null) foreach (var w in c.want) if (prof.Contains(w)) s.trust += 10f;
            string name = prof.Split('|')[0];
            s.lines.Add($"sys|프로필: {prof.Replace("|", " / ")}");
            ShowProfiles(false);
            OpenRoom(current);
            if (string.IsNullOrEmpty(c.opener)) Queue(c, s, "누구세요? 프로필 보니까 " + name + " 씨네요. 반가워요.", false);
        }

        void AddBubble(string line)
        {
            int bar = line.IndexOf('|');
            string who = bar > 0 ? line.Substring(0, bar) : "them";
            string text = bar > 0 ? line.Substring(bar + 1) : line;
            if (who == "goal")
            {
                var g = Win98.Label(log, text, Win98.Size, Win98.Navy, true, TextAlignmentOptions.TopLeft, true);
                g.margin = new Vector4(4, 2, 4, 6);
            }
            else if (who == "sys")
            {
                Win98.Label(log, $"<color=#808080>{text}</color>", 12, Win98.Ink, false, TextAlignmentOptions.Center, true).Layout(16);
            }
            else
            {
                bool me = who == "me";
                var t = Win98.Label(log, text, Win98.Size, Win98.Ink, false, me ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft, true);
                t.margin = me ? new Vector4(60, 2, 4, 2) : new Vector4(4, 2, 60, 2);
                t.color = me ? Win98.Navy : Win98.Ink;
            }
            scrollPending = true;
        }

        void Send(bool askMoney)
        {
            if (current == null) return;
            var c = Find(current);
            var s = DayRecord.Chat(current);
            if (s.done || s.burned)
            {
                notifier.ShowBalloon("톡톡", s.burned ? "상대가 나를 차단했다." : "이미 끝난 대화.");
                return;
            }
            if (asking.Exists(a => a.room == current))
            {
                notifier.ShowBalloon("톡톡", "상대가 답장을 쓰는 중");
                return;
            }
            string text = askMoney ? MoneyLine(c, FamilyCall(c)) : input.text.Trim();
            if (string.IsNullOrEmpty(text)) return;
            input.text = "";
            s.lines.Add("me|" + text);
            AddBubble("me|" + text);
            ProtoSfx.Play("typing_burst", 0.3f);
            Watch.Log($"톡톡 '{c.name}'에게: {text}");

            bool money = askMoney || LineClassifier.Contains(text, MoneyWords);
            if (ChatAi.Available(CallController.I != null ? CallController.I.Mode : AiSettings.DefaultMode)) { AskAi(c, s, text, money); return; }
            CannedReply(c, s, text, money);
        }

        // ---- AI 답장
        void AskAi(ChatTarget c, DayRecord.ChatSave s, string text, bool money)
        {
            var q = new ChatAi.Request { Sheet = Sheet(c), Situation = c.situation, Profile = s.profile, Trust = s.trust, Message = text };
            q.Lines.AddRange(s.lines.GetRange(0, s.lines.Count - 1));   // 방금 보낸 메시지는 Message 로 따로 넘긴다
            asking.Add(new Asking { room = c.id, text = text, money = money, start = Time.time, task = ChatAi.Ask(q, cts.Token) });
            UpdateTrust();
        }

        // 상대 인물 설명. 가족 사칭이면 진짜 자녀가 쓰는 호칭과 말버릇까지 알려 줘서, 흉내가 맞는지 AI가 스스로 느끼게 한다
        public string Sheet(ChatTarget c)
        {
            var sb = new System.Text.StringBuilder();
            var p = string.IsNullOrEmpty(c.personaId) ? null : db.FindById(c.personaId);
            if (p != null)
            {
                var ps = MiniJson.S(AiSettings.PersonaConfig(p.id), "sheet");
                if (!string.IsNullOrEmpty(ps)) sb.Append(ps);
                else
                {
                    sb.Append($"이름: {p.name}. {p.age}세. {p.address} 거주. 직업: {p.job}.");
                    if (!string.IsNullOrEmpty(p.memo)) sb.Append(' ').Append(p.memo);
                    // AI 설정에 인물 시트가 없을 때만 자녀 호칭과 말버릇을 따로 적는다(시트에는 이미 들어 있다)
                    if (c.kind == "family" && !string.IsNullOrEmpty(p.familyName))
                    {
                        sb.Append($"\n자녀 {p.familyName}은(는) 너를 '{p.familyCall}'(이)라고 부른다.");
                        if (p.familyHabits != null && p.familyHabits.Length > 0)
                            sb.Append($" 메신저에서 평소 '{string.Join("', '", p.familyHabits)}' 같은 말버릇을 쓴다. 말투가 평소와 다르면 이상하게 느낀다.");
                    }
                }
            }
            if (!string.IsNullOrEmpty(c.sheet)) sb.Append(sb.Length > 0 ? "\n" : "").Append(c.sheet);
            return sb.Length > 0 ? sb.ToString() : c.name;
        }

        // 받은 답을 게임 규칙으로 검증한다: 신뢰 변화는 ±20. 송금 판단은 통화처럼 AI가 대화로 하고, 게임은 완전히 의심하는 상태(ComplyFloor 미만)만 막는다
        void ApplyAi(Asking a)
        {
            var c = Find(a.room);
            var s = DayRecord.Chat(a.room);
            if (c == null || s.done || s.burned) return;
            if (a.task.IsFaulted || a.task.IsCanceled || string.IsNullOrEmpty(a.task.Result?.Text))
            {
                if (a.task.Exception != null) Debug.LogWarning("[톡톡] AI 답장 실패, 정해진 답장으로 대신함: " + a.task.Exception.GetBaseException().Message);
                CannedReply(c, s, a.text, a.money);
                return;
            }
            var r = a.task.Result;
            s.trust = Mathf.Clamp(s.trust + Mathf.Clamp(r.TrustDelta, -MaxDelta, MaxDelta), 0f, 100f);
            if (r.Action == "comply" && s.trust >= StageRules.ComplyFloor)
            {
                Post(c, r.Text, true, 1f, 2.5f);
                return;
            }
            // 보내겠다고 답했지만 게임이 막아 입금이 없을 때: 그 말을 그대로 올리면 말과 결과가 어긋나므로 정해진 답장을 쓴다
            string text = r.Action == "comply" ? Reply(c, s, a.money) : r.Text;
            Post(c, text, false, 1f, 2.5f);
            if (r.Action == "block" || s.trust <= 0f) Burn(s);
        }

        void Burn(DayRecord.ChatSave s)
        {
            s.burned = true;
            risk.AddRisk(3f, "채팅 사기 들킴");
        }

        // ---- 정해진 답장(키가 없거나 가짜 모드, AI 오류)
        void CannedReply(ChatTarget c, DayRecord.ChatSave s, string text, bool money)
        {
            float delta = Judge(c, s, text);
            s.trust = Mathf.Clamp(s.trust + delta, 0f, 100f);
            if (money)
            {
                if (s.trust >= TrustToPay) { Queue(c, s, string.IsNullOrEmpty(c.paid) ? "알겠어요. 지금 보낼게요." : c.paid, true); return; }
                s.trust = Mathf.Max(0f, s.trust - 12f);
            }
            if (s.trust <= 0f)
            {
                Queue(c, s, "이상하네요. 신고할게요.", false);
                Burn(s);
                return;
            }
            Queue(c, s, Reply(c, s, money), false);
        }

        public string FamilyCall(ChatTarget c)
        {
            var p = string.IsNullOrEmpty(c.personaId) ? null : db.FindById(c.personaId);
            return p != null && !string.IsNullOrEmpty(p.familyCall) ? p.familyCall : "엄마";
        }

        public static string MoneyLine(ChatTarget c, string call)
        {
            string amount = Money.Won(c.amount);
            switch (c.kind)
            {
                case "family": return $"{call} 급해 ㅠㅠ 지금 {amount}만 이 계좌로 보내줘. 폰 고치면 바로 갚을게";
                case "romance": return $"세관에 짐이 묶였어요. 통관비 {amount}만 먼저 보내주면 곧 만나러 갈게요.";
                case "reading": return $"이번 종목 마지막 자리입니다. {amount} 입금하시면 바로 배정해 드려요.";
                case "used": return $"안전결제 링크 보내드렸어요. {amount} 결제해 주시면 오늘 바로 발송합니다.";
            }
            return $"{amount} 보내 주세요.";
        }

        // 상대에게 먹히는 낱말, 의심을 사는 낱말, 가족이면 자녀 말버릇
        float Judge(ChatTarget c, DayRecord.ChatSave s, string text)
        {
            float d = 0f;
            int hits = 0;
            if (c.want != null) foreach (var w in c.want) if (!string.IsNullOrEmpty(w) && text.Contains(w) && hits < 2) { d += 8f; hits++; }
            if (c.hate != null) foreach (var w in c.hate) if (!string.IsNullOrEmpty(w) && text.Contains(w)) d -= 12f;
            if (c.kind == "family" && !string.IsNullOrEmpty(c.personaId))
            {
                var p = db.FindById(c.personaId);
                if (p != null)
                {
                    if (!string.IsNullOrEmpty(p.familyCall) && text.Contains(p.familyCall)) d += 5f;
                    if (p.familyHabits != null) foreach (var h in p.familyHabits) if (!string.IsNullOrEmpty(h) && text.Contains(h)) d += 6f;
                }
            }
            if (text.Length < 4) d -= 2f;
            if (d == 0f) d = 2f;   // 꾸준히 말을 걸면 조금씩 친해진다
            return d;
        }

        static string Reply(ChatTarget c, DayRecord.ChatSave s, bool askedMoney)
        {
            if (askedMoney) return Pick(c.cold, "갑자기 돈 얘기요? 좀 이상한데...");
            if (s.trust >= 55f) return Pick(c.warm, "네네 ㅎㅎ 그래서요?");
            if (s.trust <= 25f) return Pick(c.cold, "음... 누구시라고요?");
            return Pick(c.replies, "아 그래요?");
        }

        static string Pick(string[] a, string fallback) => a != null && a.Length > 0 ? a[Random.Range(0, a.Length)] : fallback;

        void Queue(ChatTarget c, DayRecord.ChatSave s, string text, bool pay) => Post(c, text, pay, 5f, 12f);

        // 답장을 min~max 초 뒤에 보낸다(답장을 치는 시간)
        void Post(ChatTarget c, string text, bool pay, float min, float max)
        {
            pending.Add(new Pending { room = c.id, text = text, due = Time.time + Random.Range(min, max), pay = pay });
            UpdateTrust();
        }

        void UpdateTrust()
        {
            if (current == null) { trustLabel.text = ""; return; }
            var s = DayRecord.Chat(current);
            if (asking.Exists(a => a.room == current) && !s.burned && !s.done) { trustLabel.text = "입력 중..."; return; }
            string w = s.burned ? "차단됨" : s.done ? "송금 완료" : s.trust >= 55 ? "호감" : s.trust >= 30 ? "보통" : "경계";
            trustLabel.text = $"반응: {w}";
        }

        public override void Tick()
        {
            for (int i = asking.Count - 1; i >= 0; i--)
            {
                var a = asking[i];
                if (!a.task.IsCompleted) continue;
                asking.RemoveAt(i);
                ApplyAi(a);
            }
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var p = pending[i];
                if (Time.time < p.due) continue;
                pending.RemoveAt(i);
                var c = Find(p.room);
                var s = DayRecord.Chat(p.room);
                s.lines.Add("them|" + p.text);
                if (p.room == current && Window != null && Window.IsOpen) AddBubble("them|" + p.text);
                ProtoSfx.Play("notify", 0.5f);
                if (Window == null || !Window.Visible || current != p.room) notifier.ShowBalloon("톡톡 · " + c.name, p.text);
                RequestAttention();
                if (p.pay && !s.done)
                {
                    s.done = true;
                    s.lines.Add($"sys|{Money.Won(c.amount)} 입금됨");
                    if (p.room == current) AddBubble($"sys|{Money.Won(c.amount)} 입금됨");
                    mule?.Deposit(c.name, "chat_" + c.id, c.amount, 0.25f, c.aftermath);
                    Watch.Log($"톡톡 '{c.name}' 송금 {Money.Won(c.amount)}");
                    BuildRooms();
                }
                UpdateTrust();
            }
            if (scrollPending)
            {
                scrollPending = false;
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition = 0f;
            }
        }
    }
}
