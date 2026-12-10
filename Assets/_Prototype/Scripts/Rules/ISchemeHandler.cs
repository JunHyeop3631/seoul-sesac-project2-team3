namespace Game.Prototype
{
    // 판정된 수법이 Scheme일 때만 적용하는 규칙.
    public interface ISchemeHandler : ITurnRule
    {
        string Scheme { get; }
    }
}
