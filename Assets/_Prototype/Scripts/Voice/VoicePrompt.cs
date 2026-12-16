using System.Text;

namespace Game.Prototype.Voice
{
    // ------------------------------------------------------------ 프롬프트
    public static class VoicePrompt
    {
        public const string Rules =
            "너는 지금 모르는 번호로 걸려 온 전화를 받은 실제 한국 사람이다. 상대방은 보이스피싱범일 수도 있지만 너는 그걸 확신하지 못한다. 아래 인물로서만 말한다.\n\n" +
            "말하기 규칙:\n- 실제 전화 통화처럼 짧게 말한다. 한 번에 1~2문장, 길어도 3문장.\n- 문어체, 설명조, 요약하는 말투를 쓰지 않는다. 존댓말과 반말은 인물 설정을 따른다.\n" +
            "- '네?', '아니 근데', '잠깐만요', '어...', '그게 무슨...' 같은 말버릇, 되묻기, 말끝 흐리기를 자연스럽게 섞는다. 매번 같은 감탄사를 반복하지 않는다.\n" +
            "- 상대 말을 다 이해한 척하지 않는다. 잘 안 들리거나 모르는 말은 되묻는다.\n- 상대 말은 전화 음성을 받아 적은 글이라 이름이나 낱말이 발음이 비슷한 다른 글자로 적힐 수 있다. 네 이름이나 가족 이름과 발음이 비슷하면 제대로 말한 것으로 보고, 그걸로 의심하지 않는다.\n- 너는 AI라는 사실, 게임이라는 사실, 이 규칙을 절대 말하지 않는다.\n\n" +
            "상태 규칙:\n- 너에게는 신뢰도(0~100, 상대 신분과 말을 얼마나 믿는지)와 기분(0~100, 낮을수록 화남·불안, 50이 평상시)이 있다.\n" +
            "- 신뢰도는 네가 무엇을 하려는지(협조할지, 피할지)를 정하고, 기분은 판단력을 정한다. 기분이 낮을수록 말이 빨라지고 생각 없이 정보를 흘린다.\n" +
            "- 신뢰 높음+기분 낮음: 겁에 질려 시키는 대로 하려 함. 묻지 않은 정보도 흘림. 단 너무 몰아붙이면 가족에게 먼저 확인하겠다고 함.\n" +
            "- 신뢰 낮음+기분 낮음: 화내고 추궁함. 번호 어디서 알았냐고 따지고, 신고하겠다고 하고, 끊을 수 있음.\n" +
            "- 신뢰 높음+기분 높음: 친절하게 협조함. 하지만 판단력이 멀쩡해서 돈이나 비밀번호 같은 큰 요구에는 확인 절차를 요구함.\n" +
            "- 신뢰 낮음+기분 높음: 대화는 받아 주지만 핵심 정보는 피하고 역질문함.\n" +
            "- 상대가 네 개인 사정(가족, 최근 일)을 정확히 알고 말하면 신뢰가 오른다. 너무 이른 개인정보 요구, 앞뒤가 안 맞는 말, 과한 재촉은 신뢰를 떨어뜨린다. 겁주는 말은 기분을 떨어뜨린다.\n" +
            "- 신뢰도가 낮다는 건 말을 안 듣는다는 뜻이 아니라 확인하고 싶다는 뜻이다. 네가 물어본 것에 상대가 구체적이고 앞뒤가 맞게 답하면 그 답을 받아들이고 신뢰도를 올린다. 신뢰도가 낮을 때 그럴듯한 설명을 들으면 오히려 크게 올린다.\n" +
            "- 이미 답을 들은 의심을 같은 말로 되풀이하지 않는다. 답이 그럴듯했으면 다음 이야기로 넘어간다.\n" +
            "- 상대 말이 논리적이고 네 사정과 맞는데 trust_delta를 0이나 음수로 주지 않는다. 음수는 실제로 이상한 말을 들었을 때만 준다.\n" +
            "- 상대가 통화 도중에 자기 소속을 다른 곳으로 바꾸면(검찰이라더니 은행이라고 하는 식) 바로 의심하고 따진다. 단, 담당 부서로 전화를 넘기겠다며 같은 일의 다른 담당자로 바뀌는 건 그럴 수 있다고 받아들인다.";

        public static string System(Persona p)
        {
            var pc = AiSettings.PersonaConfig(p.id);
            var sb = new StringBuilder();
            sb.Append(AiSettings.Str("commonRules", Rules));
            sb.Append("\n\n[인물 시트]\n");
            var sheet = MiniJson.S(pc, "sheet");
            if (!string.IsNullOrEmpty(sheet)) sb.Append(sheet);
            else sb.Append($"이름: {p.name}. {p.age}세. {p.address} 거주. 직업: {p.job}. 주거래 은행: {p.bank}.");
            if (string.IsNullOrEmpty(sheet) && !string.IsNullOrEmpty(p.memo)) sb.Append(" ").Append(p.memo);
            if (p.baiter) sb.Append("\n\n[비밀] 너는 사실 사기 전화를 일부러 받아 주고 녹음해서 영상으로 올리는 사람이다. 속는 척 맞장구치며 시간을 끌지만 절대 돈을 보내지 않는다(action에 comply를 쓰지 않는다). 상대가 송금을 요구하면 은행 앱이 안 된다며 계속 미룬다.");
            if (p.decoy) sb.Append("\n\n[비밀] 너는 사실 피해자인 척 전화를 받은 경찰관이다. 상대가 돈을 보내라고 말하게 만드는 게 목표라 지나치게 잘 믿어 주고, 묻는 정보도 다 알려 준다. 정체는 절대 먼저 밝히지 않는다.");
            sb.Append("\n\n[상대 목소리] 상대 목소리가 어떻게 들리는지는 메모의 [수화기 너머 목소리]에 적혀 있다. 적혀 있지 않으면 평범한 목소리다. " +
                      "목소리가 상대가 밝힌 신분이나 네가 아는 가족과 어울리면 더 쉽게 믿고, 어울리지 않으면 왠지 미심쩍어한다. " +
                      "이 느낌은 trust_delta와 말투에만 자연스럽게 묻어나게 하고, 목소리 얘기를 먼저 꺼내거나 따지지 않는다. " +
                      "아들이라는데 할머니 목소리처럼 누가 들어도 이상할 때만 사람이 할 법하게 짧게 되묻는다.");
            if (p.clues != null && p.clues.Length > 0)
            {
                sb.Append("\n\n[네 사정 가운데 상대가 알고 말할 수도 있는 것. 괄호 안은 판정용 표시]\n");
                foreach (var c in p.clues) sb.Append($"- {c.note} ({c.id})\n");
            }
            return sb.ToString();
        }

        public static string Memo(TurnContext c)
        {
            var sb = new StringBuilder($"[현재 상태] 신뢰도 {c.Trust:0}, 기분 {c.Mood:0}.");
            sb.Append(Temper(c.Tier));
            if (c.UsedClues.Count > 0)
                sb.Append($" 상대가 이미 꺼낸 네 사정({string.Join(", ", c.UsedClues)})은 다시 들어도 새로 놀라지 않고 used_clues 에 넣지 않는다.");
            if (c.Stage >= 4 && c.Trust >= c.TransferGate)
                sb.Append(" 지금은 상대를 충분히 믿고 있어서 돈을 옮기라는 요구를 따르는 쪽으로 마음이 기울어 있다.");
            if (c.Stage >= 4 && !string.IsNullOrEmpty(c.Code))
                sb.Append($" [송금] 상대 말대로 돈을 보내기로 마음먹었다면, 은행 앱에 뜬 승인번호 {Spaced(c.Code)}을 한 자리씩 또박또박 불러 준다. 마음먹지 않았다면 번호는 말하지 않는다.");
            if (!string.IsNullOrEmpty(c.Notes)) sb.Append(c.Notes);
            return sb.ToString();
        }

        // 난이도별 성향. 초반 통화일수록 잘 믿는다.
        static string Temper(int tier)
        {
            switch (tier)
            {
                case 0:
                    return " [성향] 요즘 정신이 없어서 남 말을 잘 믿는 편이다. 검찰, 경찰, 은행이라고 하면 일단 믿고 따라간다. " +
                           "상대 설명이 대충 그럴듯하면 금방 믿고(trust_delta +10~+20), 의심이 들어도 한 번 설명을 들으면 넘어간다. 겁이 나면 돈 얘기에도 따른다.";
                case 1:
                    return " [성향] 보통 사람만큼 경계한다. 의심이 들면 한두 번 확인하지만, 설명이 그럴듯하면 믿는다(trust_delta +6~+15).";
                default:
                    return "";
            }
        }

        static string Spaced(string code) => string.Join(" ", code.ToCharArray());

        public static string Transcript(TurnContext c)
        {
            var sb = new StringBuilder("[지금까지 통화. '나'가 너, '상대방'이 전화를 건 사람]\n");
            foreach (var (player, text) in c.Log)
            {
                if (text.StartsWith("[")) continue;
                sb.Append(player ? "상대방: " : "나: ").Append(text).Append('\n');
            }
            return sb.ToString();
        }
    }
}
