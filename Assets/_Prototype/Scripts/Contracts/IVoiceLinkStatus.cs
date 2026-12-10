namespace Game.Prototype
{
    // 음성 연결 상태 표시.
    public interface IVoiceLinkStatus
    {
        // 음성 통화(AI)가 연결돼 있는지. 가짜 모드면 false
        bool Live { get; }
        string VoiceStatus { get; }
        float LastLatency { get; }
    }
}
