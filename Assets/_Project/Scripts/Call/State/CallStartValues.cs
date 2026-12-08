namespace Game.Call.State
{
    /// <summary>B2. 통화를 시작할 때의 신뢰도와 기분을 정한다.</summary>
    public static class CallStartValues
    {
        public const int CrackdownPenalty = 5;
        public const int ReverseStingBonus = 15;

        /// <summary>
        /// 인물의 시작값 + 난이도 보너스, 단속이 뜬 날이면 −5, 역함정 인물이면 +15, 그 뒤 0~100으로 자른다.
        /// </summary>
        public static int Trust(int personaStartTrust, int difficultyBonus, bool crackdownToday, bool reverseSting)
        {
            int v = personaStartTrust + difficultyBonus;
            if (crackdownToday) v -= CrackdownPenalty;
            if (reverseSting) v += ReverseStingBonus;
            return v < 0 ? 0 : v > 100 ? 100 : v;
        }

        /// <summary>시작 기분은 인물의 시작값이다.</summary>
        public static int Mood(int personaStartMood) => personaStartMood;

        /// <summary>새 통화 상태를 만든다.</summary>
        public static CallState Create(string personaId, Difficulty difficulty, int personaStartTrust, int personaStartMood,
            int difficultyBonus, bool crackdownToday, bool reverseSting)
        {
            return new CallState(personaId, difficulty,
                Trust(personaStartTrust, difficultyBonus, crackdownToday, reverseSting),
                Mood(personaStartMood));
        }
    }
}
