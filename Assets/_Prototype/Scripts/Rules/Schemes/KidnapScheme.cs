namespace Game.Prototype
{
    // 납치·협박형: 시간 제한. 상대가 가족과 연락되기 전에 끝내야 함
    public class KidnapScheme : ISchemeHandler
    {
        readonly IKidnapClock kidnap;

        public KidnapScheme(IKidnapClock kidnap)
        {
            this.kidnap = kidnap;
        }

        public string Scheme => SchemeRules.Kidnap;

        public void Apply(TurnMoment t)
        {
            var s = t.State;
            var p = s.Persona;
            if (!s.KidnapStarted)
            {
                s.KidnapStarted = true;
                kidnap?.Begin(s);
            }
            if ((t.Kind & LineKind.Threat) != 0) t.Extra.mood -= 8f * (p.temper <= 0 ? 1f : p.temper);
        }
    }
}
