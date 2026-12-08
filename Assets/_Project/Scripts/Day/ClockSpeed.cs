namespace Game.Day
{
    /// <summary>근무 시간 설정(A22)에 맞는 시계 속도. 실제 1초당 게임 분.</summary>
    public static class ClockSpeed
    {
        /// <summary>시연: 실제 4초가 게임 1분(하루 36분).</summary>
        public const float Demo = 0.25f;

        /// <summary>정식: 하루 12분.</summary>
        public const float Formal = 0.75f;
    }
}
