using System;
using System.Collections.Generic;
using System.Net.Http;

namespace Game.Prototype.Voice
{
    // ------------------------------------------------------------ Claude 호출과 판정
    public static class Claude
    {
        public const string Version = "2026-10-21";

        public static void Headers(HttpRequestMessage r)
        {
            r.Headers.Add("x-api-key", AiSettings.Key("ANTHROPIC_API_KEY"));
            r.Headers.Add("anthropic-version", Version);
        }

        public static Dictionary<string, object> Body(string model, string system, string user, Dictionary<string, object> schema, string effort, bool stream, bool noThinking)
        {
            var output = MiniJson.O("format", MiniJson.O("type", "json_schema", "schema", schema));
            if (!string.IsNullOrEmpty(effort)) output["effort"] = effort;
            var body = MiniJson.O(
                "model", model,
                "max_tokens", 2000,
                "system", MiniJson.A(MiniJson.O("type", "text", "text", system, "cache_control", MiniJson.O("type", "ephemeral"))),
                "messages", MiniJson.A(MiniJson.O("role", "user", "content", user)),
                "output_config", output);
            if (stream) body["stream"] = true;
            if (noThinking) body["thinking"] = MiniJson.O("type", "disabled");
            return body;
        }

        public static Dictionary<string, object> Schema(bool withSay)
        {
            var props = new Dictionary<string, object>();
            props["emotion"] = MiniJson.O("type", "string", "enum", MiniJson.A("calm", "curious", "confused", "suspicious", "annoyed", "angry", "anxious", "scared", "relieved", "friendly"));
            if (withSay) props["say"] = MiniJson.O("type", "string");
            props["used_clues"] = MiniJson.O("type", "array", "items", MiniJson.O("type", "string"));
            props["trust_delta"] = MiniJson.O("type", "integer");
            props["mood_delta"] = MiniJson.O("type", "integer");
            props["action"] = MiniJson.O("type", "string", "enum", MiniJson.A("continue", "hesitate", "call_family", "hang_up", "comply"));
            props["scheme"] = MiniJson.O("type", "string", "enum", MiniJson.A("prosecutor", "loan", "card", "family", "kidnap", "refund", "other", "unknown"));
            var req = new List<object>(props.Keys);
            return MiniJson.O("type", "object", "properties", props, "required", req, "additionalProperties", false);
        }

        public const string FieldNote =
            "emotion은 지금 감정, used_clues는 상대가 정확히 짚은 네 사정의 괄호 속 표시(예: ys_son), trust_delta와 mood_delta는 이번 말 때문에 바뀐 신뢰도와 기분(각각 -20~20), " +
            "action은 다음 행동(continue 계속, hesitate 망설임, call_family 가족에게 확인하겠다고 함, hang_up 전화를 끊음, comply 상대 요구대로 이체하고 승인번호를 불러 줌)이다. " +
            "scheme은 전화 건 상대방이 지금까지 자기를 누구라고 소개했는지다(prosecutor 검찰, 경찰, 금감원 같은 수사기관, loan 은행이나 대출 상담, card 카드 배송원이나 카드사 고객센터로 시작한 전화(뒤에 수사관으로 넘어가도 card), family 네 가족이라고 함, kidnap 가족을 데리고 있다며 협박함, refund 주민센터나 구청 같은 공공기관의 환급·과태료 안내, other 그 밖의 신분, unknown 아직 밝히지 않음). 마지막으로 밝힌 신분을 적는다.";

        public static VictimReply ToReply(Dictionary<string, object> o, string say, Persona p)
        {
            var r = new VictimReply
            {
                Text = say,
                TrustDelta = MiniJson.F(o, "trust_delta"),
                MoodDelta = MiniJson.F(o, "mood_delta") * (p.temper <= 0 ? 1f : p.temper),
            };
            switch (MiniJson.S(o, "action"))
            {
                case "hang_up": r.Action = VictimAction.HangUp; break;
                case "comply": r.Action = VictimAction.Comply; break;
                case "hesitate":
                case "call_family": r.Action = VictimAction.Hesitate; break;
                default: r.Action = VictimAction.Continue; break;
            }
            r.Scheme = SchemeRules.Normalize(MiniJson.S(o, "scheme"));
            var ids = new List<string>();
            if (MiniJson.Get(o, "used_clues") is List<object> l)
                foreach (var x in l) if (x is string s && p.FindClue(s) != null) ids.Add(s);
            r.UsedClues = ids.ToArray();
            r.ClueBonus = ids.Count > 0 ? Math.Max(0f, Math.Min(r.TrustDelta, 10f * ids.Count)) : 0f;
            return r;
        }
    }
}
