namespace Game.Prototype
{
    // 납치·협박형 제한 시간(서브 2장).
    public interface IKidnapClock
    {
        bool Running { get; }
        float Left { get; }
        // 겁을 준 순간부터 시간을 잰다
        void Begin(CallState s);
    }
}
