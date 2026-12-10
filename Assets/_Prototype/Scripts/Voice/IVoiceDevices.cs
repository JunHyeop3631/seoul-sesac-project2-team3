namespace Game.Prototype.Voice
{
    // 통화가 쓰는 마이크에 접근하는 쪽(마이크 설정 창).
    public interface IVoiceDevices
    {
        MicVad Mic { get; }
        bool MicInUse { get; }
    }
}
