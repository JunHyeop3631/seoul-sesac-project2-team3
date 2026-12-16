using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Game.Prototype.Voice
{
    // 톡톡(채팅 사기)의 상대 답장을 Claude 가 쓴다. 통화와 같은 키와 모델을 쓰고, 목소리 없이 글만 주고받는다.
    // 게임은 받은 값(신뢰 변화, 행동)을 ChatApp 에서 다시 검증한다.
    public static class ChatAi
    {
        public class Request
        {
            public string Sheet;        // 상대 인물 설명
            public string Situation;    // 이 대화방의 상황(어떤 앱, 상대가 누구라고 하는지)
            public string Profile;      // 로맨스 스캠에서 플레이어가 고른 가짜 프로필
            public float Trust;
            public List<string> Lines = new List<string>();   // "me|..." "them|..." "sys|..."
            public string Message;      // 방금 받은 메시지
        }

        public class Reply
        {
            public string Text;
            public float TrustDelta;
            public string Action;       // continue | comply | block
        }

        // 통화 모드가 Claude 이고 키가 있을 때만 쓴다. 아니면 ChatApp 이 정해진 답장으로 대신한다
        public static bool Available(VoiceMode mode) => mode == VoiceMode.A && !string.IsNullOrEmpty(AiSettings.Key("ANTHROPIC_API_KEY"));

        const string Rules =
            "너는 메신저 앱으로 대화하는 실제 사람이다. 지금 대화 상대는 사기꾼이지만 너는 그걸 모른다.\n" +
            "- 메신저에 치는 말처럼 짧게 답한다. 한두 문장, 길어도 세 문장. 맞춤법은 네 나이와 성격에 맞게 편하게 쓴다.\n" +
            "- 괄호, 지문, 행동 묘사, 이모지 설명을 쓰지 않는다. 메시지 내용만 쓴다.\n" +
            "- 너는 상대 말이 네 사정과 맞고 그럴듯하면 점점 믿는다. 앞뒤가 안 맞거나 너무 서두르면 의심한다.\n" +
            "- 처음부터 돈 얘기가 나오면 경계한다. 충분히 믿게 된 뒤에 돈을 보내 달라는 말을 들으면 보낼 수도 있다.\n" +
            "- 이미 답을 들은 의심을 같은 말로 되풀이하지 않는다.\n" +
            "- 게임 규칙, 신뢰도 같은 숫자, 사기라는 단어를 먼저 꺼내지 않는다.";

        const string FieldNote =
            "reply는 네가 보낼 메시지, trust_delta는 이번 메시지 때문에 바뀐 믿음(-20~20)이다. " +
            "평범한 인사나 맞장구는 0~3, 네 질문에 그럴듯하게 답하거나 네가 아는 말투와 사정에 맞으면 5~10, " +
            "너나 네 가족만 알 만한 사정을 정확히 짚으면 10~20, 앞뒤가 안 맞거나 말투가 어색하면 -5~-12, 대놓고 수상하면 -15~-20. " +
            "action은 continue(대화를 이어 감), comply(상대가 보내 달라는 돈을 지금 보내기로 함), block(사기라고 확신해 차단하고 대화를 끝냄)이다.";

        static Dictionary<string, object> Schema()
        {
            var props = new Dictionary<string, object>
            {
                ["reply"] = MiniJson.O("type", "string"),
                ["trust_delta"] = MiniJson.O("type", "integer"),
                ["action"] = MiniJson.O("type", "string", "enum", MiniJson.A("continue", "comply", "block")),
            };
            return MiniJson.O("type", "object", "properties", props, "required", new List<object>(props.Keys), "additionalProperties", false);
        }

        public static async Task<Reply> Ask(Request q, CancellationToken ct)
        {
            var system = new StringBuilder(AiSettings.Str("chatRules", Rules));
            system.Append("\n\n[너]\n").Append(q.Sheet);
            if (!string.IsNullOrEmpty(q.Situation)) system.Append("\n\n[상황]\n").Append(q.Situation);
            system.Append("\n\n[출력 형식]\n매 메시지 JSON 하나로 답한다. ").Append(FieldNote);

            var user = new StringBuilder("[지금까지 대화]\n");
            foreach (var l in q.Lines)
            {
                int bar = l.IndexOf('|');
                string who = bar > 0 ? l.Substring(0, bar) : "them";
                string text = bar > 0 ? l.Substring(bar + 1) : l;
                user.Append(who == "me" ? "상대: " : who == "them" ? "나: " : "(알림) ").Append(text).Append('\n');
            }
            if (!string.IsNullOrEmpty(q.Profile)) user.Append($"\n상대 프로필: {q.Profile.Replace("|", " / ")}\n");
            user.Append($"\n[지금 마음] 상대를 믿는 정도 {q.Trust:0}/100.\n상대가 방금 보낸 메시지: ").Append(q.Message);

            var body = Claude.Body(AiSettings.Str("claudeModel", "claude-sonnet-5-5"), system.ToString(), user.ToString(), Schema(),
                AiSettings.Str("claudeEffort", "low"), false, AiSettings.Bool("claudeNoThinking", false));
            var res = await Http.PostJson("https://api.anthropic.com/v1/messages", MiniJson.Write(body), Claude.Headers, ct);

            string json = null;
            if (MiniJson.Get(MiniJson.Parse(res), "content") is List<object> blocks)
                foreach (var b in blocks)
                    if (MiniJson.S(b, "type") == "text") { json = MiniJson.S(b, "text"); break; }
            var o = MiniJson.Obj(json ?? "{}");
            return new Reply
            {
                Text = (MiniJson.S(o, "reply") ?? "").Trim(),
                TrustDelta = MiniJson.F(o, "trust_delta"),
                Action = MiniJson.S(o, "action") ?? "continue",
            };
        }
    }
}
