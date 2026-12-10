namespace Game.Prototype.Voice
{
    // 통화가 쓰는 마이크와 스피커에 접근하는 쪽(마이크 설정 창, 설정 반영, 일시정지).
    public interface IVoiceDevices
    {
        MicVad Mic { get; }
        bool MicInUse { get; }
        // 음성 입력을 쓸지(설정의 입력 방식)
        bool MicEnabled { get; set; }
        PhoneVoiceOut VoiceOut { get; }
    }
}
