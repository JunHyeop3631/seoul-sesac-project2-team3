using System.Text;
using UnityEngine;

namespace Game.Prototype
{
    // 서브 기획 2·7장의 수법 규칙. 대화 모듈(가짜든 AI든)이 낸 반응 위에 게임이 더하는 몫이다.
    // - 오늘의 뉴스를 녹이면 신뢰 보너스(뉴스를 따라가는 사칭)
    // - 카드 배송 사칭: 배송원 -> 카드사 고객센터 -> 수사관 순서. 목소리 변조기로 목소리를 바꿔야 위화감이 없음
    // - 가족 사칭: 딥보이스로 자녀 목소리를 씌워야 함. 원본 품질이 낮으면 들킴
    // - 납치·협박형: 시간 제한. 상대가 가족과 연락되기 전에 끝내야 함
    // - 역함정 피해자, 스캠 베이터
    public static class SchemeExtras
    {
        public struct Result
        {
            public float trust, mood;
            public bool sting, report;
        }

        public static void Prepare(CallState s)
        {
            if (s == null) return;
            var p = s.Persona;
            if (string.IsNullOrEmpty(p.familyName)) { s.VoiceSlip = false; return; }
            if (VoiceDisguise.DeepVoiceFor != p.id) { s.VoiceSlip = true; return; }
            float chance = VoiceDisguise.DeepVoiceQuality == "high" ? 0.05f : VoiceDisguise.DeepVoiceQuality == "mid" ? 0.2f : 0.5f;
            s.VoiceSlip = Random.value < chance;
        }

        public static Result Apply(CallState s, string line, ref VictimReply r, bool mock)
        {
            var res = new Result();
            var p = s.Persona;
            var kind = LineClassifier.Classify(line, p);
            var said = new StringBuilder();

            // 오늘의 뉴스
            if (!s.NewsUsed)
            {
                var today = ProtoGame.I.Context.Plan.Today;
                if (today?.headlines != null)
                    foreach (var h in today.headlines)
                        if (LineClassifier.Contains(line, h.keywords))
                        {
                            s.NewsUsed = true;
                            res.trust += h.bonus;
                            if (mock) said.Append("아, 그거 아침 뉴스에서 봤어요. ");
                            Debug.Log($"[Proto] 오늘의 뉴스를 녹임: 신뢰 +{h.bonus}");
                            break;
                        }
            }

            switch (s.Scheme)
            {
                case SchemeRules.Card: CardRelay(s, line, ref res, said, mock); break;
                case SchemeRules.Family: Family(s, kind, ref res, said, mock); break;
                case SchemeRules.Kidnap:
                    if (!s.KidnapStarted)
                    {
                        s.KidnapStarted = true;
                        KidnapTimer.I?.Begin(s);
                    }
                    if ((kind & LineKind.Threat) != 0) res.mood -= 8f * (p.temper <= 0 ? 1f : p.temper);
                    break;
                case SchemeRules.Refund:
                    if (DayRecord.SmsClicked.Contains(p.id) && LineClassifier.Contains(line, new[] { "문자", "링크", "안내" }))
                        res.trust += 4f;
                    break;
            }

            // 역함정: 3단계 이후 돈 얘기를 꺼내면 걸린다
            if (p.decoy && s.Stage >= 3 && (kind & LineKind.Money) != 0)
            {
                res.sting = true;
                r.Action = VictimAction.Continue;
            }

            // 스캠 베이터: 끝까지 송금하지 않고 시간을 끌다가 녹음했다며 끊는다
            if (p.baiter)
            {
                if (r.Action == VictimAction.Comply)
                {
                    r.Action = VictimAction.Hesitate;
                    if (mock) r.Text = "아 잠깐만요, 은행 앱이 안 열리네... 한 번만 더 처음부터 말씀해 주실래요?";
                }
                if (s.Turns >= 9 && r.Action != VictimAction.HangUp)
                {
                    r.Action = VictimAction.HangUp;
                    r.Text = "네~ 녹음 잘 됐습니다. 덕분에 영상 하나 나오겠네요. 수고하세요.";
                    res.report = true;
                    ProtoGame.I.Context.Risk.AddRisk(4f, "스캠 베이터에게 녹음됨");
                }
            }

            if (mock && said.Length > 0) r.Text = said.ToString() + r.Text;
            return res;
        }

        static void CardRelay(CallState s, string line, ref Result res, StringBuilder said, bool mock)
        {
            var doc = ProtoGame.I.Context.Db.FindScript(SchemeRules.Card);
            int role = LineClassifier.DetectRole(line, doc);
            if (role < 0 || role == s.RoleIndex) return;
            string[] names = doc.roles ?? new[] { "배송원", "카드사 고객센터", "수사관" };
            int up = DayRecord.VoiceUpgrade;
            if (s.RoleIndex < 0)
            {
                if (role != 0)
                {
                    res.trust -= 6f;
                    if (mock) said.Append("네? 카드요? 저 카드 신청한 적 없는데... ");
                }
            }
            else if (role == s.RoleIndex + 1)
            {
                if (VoiceDisguise.VoicePreset == s.RolePreset)
                {
                    res.trust -= Mathf.Max(3f, 10f - 3f * up);
                    if (mock) said.Append("근데... 아까 그분이랑 목소리가 똑같은 것 같은데요? ");
                    s.LastRoleNote = $"상대가 '{names[role]}'라며 다른 사람으로 바뀌었는데, 목소리가 방금 그 사람과 똑같이 들린다. 이상하다고 느낀다.";
                }
                else
                {
                    res.trust += up >= 1 ? 4f : 1f;
                    s.LastRoleNote = $"전화가 '{names[role]}' 담당자에게 넘어갔다. 목소리가 다른 사람이라 자연스럽게 받아들인다.";
                }
            }
            else
            {
                res.trust -= 14f;
                if (mock) said.Append("잠깐만요, 아까는 다른 데라면서요? 순서가 왜 이래요? ");
                s.LastRoleNote = $"상대가 갑자기 '{names[Mathf.Clamp(role, 0, names.Length - 1)]}'라고 하는데 앞서 들은 얘기와 순서가 맞지 않는다. 의심한다.";
            }
            s.RoleIndex = role;
            s.RolePreset = VoiceDisguise.VoicePreset;
        }

        static void Family(CallState s, LineKind kind, ref Result res, StringBuilder said, bool mock)
        {
            var p = s.Persona;
            if (string.IsNullOrEmpty(p.familyName))
            {
                res.trust -= 15f;
                if (mock) said.Append("네? 누구요? 저한테 그런 애 없는데요. ");
                return;
            }
            if (s.VoiceSlip)
            {
                bool none = VoiceDisguise.DeepVoiceFor != p.id;
                res.trust -= none ? 18f : 12f;
                if (mock) said.Append(none ? $"...누구세요? 우리 {Short(p.familyName)} 목소리가 아닌데. " : $"{Short(p.familyName)}야, 목소리가 왜 그래? 이상하게 끊겨. ");
            }
            else
            {
                res.trust += (kind & LineKind.Family) != 0 ? 7f : 3f;
                res.mood -= 4f;
            }
        }

        static string Short(string name) => name != null && name.Length == 3 ? name.Substring(1) : name;

        // AI 모델에게 넘길 이번 턴 상황(VoicePrompt.Memo 뒤에 붙음)
        public static string Notes(CallState s)
        {
            var sb = new StringBuilder();
            var p = s.Persona;
            var today = ProtoGame.I.Context.Plan.Today;
            if (today?.headlines != null && today.headlines.Length > 0)
            {
                sb.Append(" [오늘 아침 뉴스에서 본 것] ");
                foreach (var h in today.headlines) sb.Append(h.title).Append(". ");
            }
            if (ProtoGame.I.Context.Plan.Crackdown) sb.Append(" 오늘 아침 보이스피싱 단속 뉴스를 봐서 평소보다 경계한다.");
            if (!string.IsNullOrEmpty(p.familyName))
            {
                if (VoiceDisguise.DeepVoiceFor == p.id)
                {
                    sb.Append($" 지금 상대 목소리는 네 {p.familyName} 목소리와 거의 똑같이 들린다.");
                    if (s.VoiceSlip) sb.Append(" 그런데 이번 말은 목소리가 기계처럼 뚝뚝 끊기고 어색하게 들렸다. 의심이 든다.");
                }
                else if (s.Scheme == SchemeRules.Family)
                    sb.Append($" 상대가 가족이라는데 목소리가 네 {p.familyName} 목소리가 아니다. 의심한다.");
            }
            if (s.DocJustSent) sb.Append(" 방금 상대가 네 휴대폰으로 사건 공문 사진을 보냈다. 사건 번호와 직인이 찍혀 있다.");
            if (!string.IsNullOrEmpty(s.LastRoleNote)) { sb.Append(' ').Append(s.LastRoleNote); s.LastRoleNote = null; }
            if (s.KidnapStarted && KidnapTimer.I != null && KidnapTimer.I.Running)
                sb.Append($" 너는 다른 휴대폰으로 가족에게 몰래 연락을 시도하는 중이다(연락이 닿기까지 약 {Mathf.CeilToInt(KidnapTimer.I.Left)}초).");
            return sb.ToString();
        }
    }
}
