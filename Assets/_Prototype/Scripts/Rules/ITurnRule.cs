namespace Game.Prototype
{
    // 턴마다 적용하는 수법 규칙 하나.
    public interface ITurnRule
    {
        void Apply(TurnMoment t);
    }
}
