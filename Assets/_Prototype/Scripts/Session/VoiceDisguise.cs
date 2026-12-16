namespace Game.Prototype
{
    // 목소리 위장 설정(서브 2장): 딥보이스 앱과 변조기 앱에서 고른 값. 통화마다 초기화하지 않는다.
    public static class VoiceDisguise
    {
        public static string DeepVoiceFor;        // 페르소나 id
        public static string DeepVoiceQuality;    // low | mid | high
        public static int VoicePreset;            // 목소리 변조기 프리셋(0 원래 목소리)

        // 목소리 변조기 프리셋: 나이와 성별만 고른다. 어떤 신분에 쓸지는 플레이어가 정한다
        public static readonly string[] PresetNames = { "원래 목소리", "젊은 남성", "젊은 여성", "중년 남성", "중년 여성", "노년 남성", "노년 여성" };
        static readonly string[] Keys = { null, "young_male", "young_female", "mid_male", "mid_female", "old_male", "old_female" };
        static readonly string[] Heard = { null, "20~30대 남자", "20~30대 여자", "40~50대 남자", "40~50대 여자", "60대가 넘은 남자", "60대가 넘은 여자" };

        static int Index => VoicePreset < 0 || VoicePreset >= Keys.Length ? 0 : VoicePreset;
        public static string PresetKey => Keys[Index];        // 원래 목소리면 null
        public static string HeardAs => Heard[Index];         // 상대에게 들리는 목소리. 원래 목소리면 null
        public static string PresetName => PresetNames[Index];
    }
}
