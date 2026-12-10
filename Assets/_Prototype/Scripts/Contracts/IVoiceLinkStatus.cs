namespace Game.Prototype
{
    // 음성 연결 상태 표시.
    public interface IVoiceLinkStatus
    {
        string VoiceStatus { get; }
        float LastLatency { get; }
    }
}
