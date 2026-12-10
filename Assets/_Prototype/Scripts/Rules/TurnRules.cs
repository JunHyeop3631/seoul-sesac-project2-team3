namespace Game.Prototype
{
    // 서브 기획 2·7장의 수법 규칙. 대화 모듈(가짜든 AI든)이 낸 반응 위에 게임이 더하는 몫이다.
    // 순서: 앞 규칙(오늘의 뉴스) -> 판정된 수법의 규칙 -> 뒤 규칙(역함정, 스캠 베이터) -> 가짜 모드면 덧붙인 말을 대답 앞에 붙임.
    // 규칙 목록은 조립 지점이 넘긴다.
    public class TurnRules
    {
        readonly ITurnRule[] before;
        readonly ISchemeHandler[] schemes;
        readonly ITurnRule[] after;

        public TurnRules(ITurnRule[] before, ISchemeHandler[] schemes, ITurnRule[] after)
        {
            this.before = before;
            this.schemes = schemes;
            this.after = after;
        }

        public TurnExtra Apply(CallState s, string line, ref VictimReply r, bool mock)
        {
            var t = new TurnMoment { State = s, Line = line, Kind = LineClassifier.Classify(line, s.Persona), Mock = mock, Reply = r };
            foreach (var rule in before) rule.Apply(t);
            foreach (var h in schemes)
                if (h.Scheme == s.Scheme) { h.Apply(t); break; }
            foreach (var rule in after) rule.Apply(t);
            if (mock && t.Said.Length > 0) t.Reply.Text = t.Said.ToString() + t.Reply.Text;
            r = t.Reply;
            return t.Extra;
        }
    }
}
