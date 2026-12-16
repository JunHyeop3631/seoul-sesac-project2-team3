using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Prototype
{
    // 가짜 대화 모드. API 비용 없이 개발하고, 시연 중 네트워크가 죽으면 대체로 쓴다.
    // 실제 AI 모드와 같은 IDialogueModule 을 구현한다.
    public class MockDialogue : IDialogueModule
    {
        readonly IClueBook clues;
        readonly IDayPlan plan;

        public MockDialogue(IClueBook clues, IDayPlan plan)
        {
            this.clues = clues;
            this.plan = plan;
        }

        public string Name => "가짜 대화";

        public float MinDelay = 0.7f, MaxDelay = 1.4f;

        public string Greeting(CallState s) => string.IsNullOrEmpty(s.Persona.greeting) ? "여보세요?" : s.Persona.greeting;

        public IEnumerator Respond(CallState s, string line, Action<VictimReply> done)
        {
            yield return new WaitForSeconds(Random.Range(MinDelay, MaxDelay));
            done(Build(s, line));
        }

        VictimReply Build(CallState s, string line)
        {
            var p = s.Persona;
            var kind = LineClassifier.Classify(line, p);
            var r = new VictimReply { Action = VictimAction.Continue };
            float dT = 0f, dM = 0f;
            var said = new List<string>();

            // 수법은 플레이어가 밝힌 신분으로 판정한다(기획서 메인 6-3). 한 번 판정되면 그 신분으로 대화가 이어짐.
            string heard = LineClassifier.DetectScheme(line, plan.Scripts());
            r.Scheme = heard ?? s.Scheme;
            bool switched = s.Scheme != null && heard != null && heard != s.Scheme;
            bool loanScheme = r.Scheme == SchemeRules.Loan;

            if ((kind & LineKind.Rude) != 0)
            {
                r.TrustDelta = -15f; r.MoodDelta = -25f;
                r.Text = Pick("뭐라고요? 지금 욕했어요?", "말을 왜 그렇게 해요? 끊을게요.");
                r.Action = s.Trust < 40f ? VictimAction.HangUp : VictimAction.Continue;
                return r;
            }

            if (line == s.LastPlayerLine) { dT -= 5f; said.Add("네? 아까 하신 말씀이잖아요."); }

            // 통화 중에 사칭하는 신분을 바꾸면 바로 의심함
            if (switched)
            {
                dT -= 15f; dM -= 8f;
                said.Add(s.Scheme == SchemeRules.Prosecutor ? "네? 아까는 수사기관이라면서요. 왜 갑자기 딴 얘기를 해요?"
                    : s.Scheme == SchemeRules.Loan ? "아까는 은행이라면서요? 갑자기 무슨 얘기예요?"
                    : "잠깐만요, 아까 하던 얘기랑 다르잖아요?");
            }

            // 단서
            var used = new List<string>();
            foreach (var c in LineClassifier.CluesIn(line, p))
            {
                if (s.UsedClues.Contains(c.id) || used.Contains(c.id)) continue;
                if (clues != null && !clues.Knows(c.id)) continue; // 플레이어가 아직 모르는 정보
                used.Add(c.id);
                r.ClueBonus += 12f;
                dM += loanScheme ? 3f : -4f;
                if (!string.IsNullOrEmpty(c.reaction)) said.Add(c.reaction);
            }
            dT += r.ClueBonus;
            r.UsedClues = used.ToArray();

            bool familyScheme = r.Scheme == SchemeRules.Family || r.Scheme == SchemeRules.Kidnap;
            bool authorityFits = loanScheme
                ? (kind & (LineKind.Authority | LineKind.Loan)) != 0
                : familyScheme ? (kind & (LineKind.Family | LineKind.Threat)) != 0
                : (kind & LineKind.Authority) != 0;
            if (s.Stage == 1)
            {
                if ((kind & LineKind.Name) != 0) dT += 7f;
                if (authorityFits) dT += 7f;
            }

            if ((kind & LineKind.Threat) != 0)
            {
                dM -= 13f * p.temper;
                dT += s.Trust >= 35f ? 5f : -6f;
            }
            if ((kind & LineKind.Loan) != 0 && loanScheme) { dT += 6f; dM += 5f; }
            if ((kind & LineKind.Reassure) != 0) { dM += 9f; dT += 2f; }

            bool moneyTalk = (kind & (LineKind.Money | LineKind.AskInfo)) != 0;
            bool premature = moneyTalk && (s.Stage < 3 || s.Trust < 45f);
            if (premature)
            {
                dT -= 14f; dM -= 6f;
                said.Clear();
                said.Add(Pick(
                    "네? 계좌는 왜요? 전화로 그런 거 묻는 데 없다던데.",
                    "갑자기 돈 얘기를 왜 하세요? 좀 이상한데요.",
                    "잠깐만요. 그걸 왜 저한테 물어보세요?"));
            }

            if (kind == LineKind.None && used.Count == 0)
            {
                dT -= 2f;
                if (said.Count == 0) said.Add(Pick("네? 무슨 말씀이세요?", "잘 안 들려요. 다시 말씀해 주세요.", "...그래서요?", "누구시라고요?"));
            }

            // 게임 판정(TurnJudge)과 같은 계산으로 미리 본다. 20은 CallController.maxDelta 기본값(한 턴 상한, 메인 6-4)
            float trust = Mathf.Clamp(s.Trust + Difficulty.TurnTrust(s.Tier, s.Trust, dT, 20f), 0f, 100f);
            float mood = Mathf.Clamp(s.Mood + dM, 0f, 100f);

            // 끊기
            if (trust <= 3f)
            {
                r.Action = VictimAction.HangUp;
                said.Add(Pick("됐어요. 끊을게요. 신고할 거예요.", "보이스피싱이죠? 끊습니다."));
            }
            else if (mood <= 8f && trust < 45f)
            {
                r.Action = VictimAction.HangUp;
                said.Add("아 몰라요, 끊어요!");
            }
            else if (!premature && StageRules.CanAdvance(s.Stage, trust, mood, kind, s.Tier))
            {
                said.Add(AdvanceLine(s, p, loanScheme));
                if (s.Stage == 4) r.Action = VictimAction.Comply;
            }
            else if (s.Stage == 4 && (kind & LineKind.Money) != 0 && s.Panic && trust < StageRules.PanicTransfer(s.Tier))
            {
                r.Action = VictimAction.Hesitate;
                dT -= 5f;
                said.Add(Pick("잠깐만요, 아들한테 먼저 전화해 볼게요.", "이거 가족한테 물어보고 해도 돼요?"));
            }
            else if (said.Count == 0)
            {
                said.Add(QuadrantLine(trust, mood, p));
            }

            r.TrustDelta = dT;
            r.MoodDelta = dM;
            r.Text = string.Join(" ", said);
            return r;
        }

        string AdvanceLine(CallState s, Persona p, bool loan)
        {
            string child = string.IsNullOrEmpty(p.familyName) ? "우리 애" : (p.familyName.Length == 3 ? p.familyName.Substring(1) : p.familyName);
            switch (s.Stage)
            {
                case 1:
                    if (s.Scheme == SchemeRules.Family) return $"{child}야? 목소리가 왜 그래, 무슨 일이야?";
                    if (s.Scheme == SchemeRules.Kidnap) return $"네? {child}요? 걔가 왜요? 무슨 일인데요!";
                    return $"네, 제가 {p.name}인데요. 무슨 일이시죠?";
                case 2:
                    switch (s.Scheme)
                    {
                        case SchemeRules.Card: return "카드요? 저 신청한 적 없는데... 그럼 누가 제 이름으로 만든 거예요?";
                        case SchemeRules.Refund: return "아 아까 그 문자요? 환급금이 있다고 해서 눌러 봤어요. 얼마나 나와요?";
                        case SchemeRules.Family: return $"합의금? 사고가 났어? 다친 데는 없고? 엄마가 어떻게 해 주면 돼?";
                        case SchemeRules.Kidnap: return $"제발요, {child} 건드리지 마세요. 하라는 대로 할게요, 제발...";
                    }
                    return loan
                        ? "금리가 그렇게 낮아요? 지금 쓰는 건 이자가 너무 세서요."
                        : "제 명의가요? 저는 그런 적 없는데... 어떡해요, 저 어떻게 해야 돼요?";
                case 3: return $"{p.bank}요... 통장은 거기 하나밖에 없어요. 뭘 하면 되는데요?";
                case 4: return $"알겠어요, 지금 보낼게요... 됐어요. 승인번호가 {SpacedCode(s.PendingCode)} 라고 나와요.";
            }
            return "네...";
        }

        static string SpacedCode(string code) => string.IsNullOrEmpty(code) ? "" : string.Join(" ", code.ToCharArray());

        string QuadrantLine(float trust, float mood, Persona p)
        {
            if (trust >= 50f && mood < 40f)
                return Pick("네, 네... 제가 뭘 하면 되죠? 빨리 말씀해 주세요.", "어떡해... 저 진짜 아무것도 모르는데요.", "말씀하시는 대로 할게요. 그다음은요?");
            if (trust >= 50f)
                return Pick("아 그래요? 네, 말씀하세요.", "네, 듣고 있어요.", "그럼 저는 어떻게 하면 될까요?");
            if (mood < 40f)
                return Pick("제 번호 어디서 알았어요?", "지금 장난해요? 확인부터 해야겠어요.", "이상하네. 진짜 거기 맞아요?");
            return Pick("음... 근데 어디라고 하셨죠?", "그건 좀 확인해 보고요.", "네에... 그런데요?");
        }

        static string Pick(params string[] options) => options[Random.Range(0, options.Length)];
    }
}
