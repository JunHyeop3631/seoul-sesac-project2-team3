namespace Game.Prototype
{
    // 역함정: 3단계 이후 돈 얘기를 꺼내면 걸린다
    public class DecoyRule : ITurnRule
    {
        public void Apply(TurnMoment t)
        {
            var s = t.State;
            var p = s.Persona;
            if (p.decoy && s.Stage >= 3 && (t.Kind & LineKind.Money) != 0)
            {
                t.Extra.sting = true;
                t.Reply.Action = VictimAction.Continue;
            }
        }
    }
}
