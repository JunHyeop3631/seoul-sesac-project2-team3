namespace Game.Prototype
{
    // 통화 상태를 읽기만 하는 쪽.
    public interface ICallStatus
    {
        CallPhase Phase { get; }
        CallState State { get; }
        bool Busy { get; }   // 상대가 말하는 중
        float CallSeconds { get; }
    }
}
