namespace Game.Ai.Settings
{
    /// <summary>C6. AI 설정을 어디서 읽을지 감춘다(Resources, 파일, 테스트용 값).</summary>
    public interface IAiConfigSource
    {
        AiConfig Load();
    }
}
