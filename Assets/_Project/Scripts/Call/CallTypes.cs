namespace Game.Call
{
    /// <summary>B6. 수법. 플레이어가 고르지 않고 말에서 판정된다.</summary>
    public enum Scheme
    {
        None,
        Prosecutor,
        Loan,
        Card,
        Family,
        Kidnap,
        Refund,
        Other,
    }

    /// <summary>B5. 난이도. 통화가 연결될 때 정해져 그 통화 동안 유지된다.</summary>
    public enum Difficulty
    {
        Easy,
        Normal,
        Hard,
    }

    /// <summary>B3·B14-2. 카드 배송 사칭에서 플레이어가 연기하는 역할. 순서대로 배송원 → 고객센터 → 수사관.</summary>
    public enum CardRole
    {
        None,
        Courier,
        CardCompany,
        Investigator,
    }

    /// <summary>B12. 통화 단계. Idle은 값으로만 있고 알림으로 나가지 않는다.</summary>
    public enum CallPhase
    {
        Idle,
        Ringing,
        InCall,
        Ended,
    }

    /// <summary>B11. 통화 종료 이유 여덟 가지.</summary>
    public enum HangUpReason
    {
        NoSuchNumber,
        NoAnswer,
        PlayerHungUp,
        VictimHungUp,
        Rejected,
        Recognized,
        Sting,
        Blackout,
    }

    /// <summary>B2·B12. 통화 기록의 대사 한 줄. 시스템 안내는 "[...]" 형식의 글로 온다.</summary>
    public readonly struct CallLine
    {
        public CallLine(bool isPlayer, string text)
        {
            IsPlayer = isPlayer;
            Text = text ?? "";
        }

        public bool IsPlayer { get; }
        public string Text { get; }
    }
}
