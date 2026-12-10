namespace Game.Prototype
{
    // 환급 사칭: 문자 링크를 누른 사람에게 그 문자 얘기를 꺼내면 더 믿는다.
    public class RefundScheme : ISchemeHandler
    {
        public string Scheme => SchemeRules.Refund;

        public void Apply(TurnMoment t)
        {
            var p = t.State.Persona;
            if (DayRecord.SmsClicked.Contains(p.id) && LineClassifier.Contains(t.Line, new[] { "문자", "링크", "안내" }))
                t.Extra.trust += 4f;
        }
    }
}
