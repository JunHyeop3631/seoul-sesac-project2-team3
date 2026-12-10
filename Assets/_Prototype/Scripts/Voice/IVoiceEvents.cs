namespace Game.Prototype.Voice
{
    // 파이프라인이 게임에 알리는 일. 항상 메인 스레드에서 불린다.
    public interface IVoiceEvents
    {
        void OnPlayerHeard(string text);
        void OnVictimSaid(string text);
        void OnVerdict(string playerLine, VictimReply reply);
        void OnVoiceError(string message);
        void OnLatency(float seconds);
    }
}
