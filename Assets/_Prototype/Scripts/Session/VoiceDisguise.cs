namespace Game.Prototype
{
    // 목소리 위장 설정(서브 2장): 딥보이스 앱과 변조기 앱에서 고른 값. 통화마다 초기화하지 않는다.
    public static class VoiceDisguise
    {
        public static string DeepVoiceFor;        // 페르소나 id
        public static string DeepVoiceQuality;    // low | mid | high
        public static int VoicePreset;            // 목소리 변조기 프리셋(0 원래 목소리)
    }
}
