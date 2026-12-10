namespace Game.Prototype
{
    // 납치·협박형 제한 시간(서브 2장).
    public interface IKidnapClock
    {
        bool Running { get; }
        float Left { get; }
    }
}
