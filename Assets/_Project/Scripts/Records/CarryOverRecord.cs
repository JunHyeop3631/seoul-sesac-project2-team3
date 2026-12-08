namespace Game.Records
{
    /// <summary>
    /// A8. 날짜 간 기록. 씬을 다시 불러와도 남아야 하는 값을 묶음별로 보관한다.
    /// 전역(static)이 아니라 인스턴스다. 씬 밖에서 하나를 만들어 필요한 쪽에 넘겨 준다.
    /// 무엇을 저장 파일에 넣을지는 저장(A18)이 정한다.
    /// </summary>
    public sealed class CarryOverRecord
    {
        public ProgressRecord Progress { get; } = new ProgressRecord();
        public RiskRecord Risk { get; } = new RiskRecord();
        public WalletRecord Wallet { get; } = new WalletRecord();
        public EndingRecord Ending { get; } = new EndingRecord();
        public MessagingRecord Messaging { get; } = new MessagingRecord();
        public ScreenFlags Screen { get; } = new ScreenFlags();
        public NameRecord Names { get; } = new NameRecord();

        /// <summary>이름이 비어 있으면 새 게임이다. 인트로(A0)를 띄운다.</summary>
        public bool IsNewGame => Names.IsEmpty;

        /// <summary>
        /// 모든 값을 처음으로 되돌린다. 단 "타이틀을 지났는지"와 "오프닝을 봤는지"는 그대로 둔다
        /// (타이틀과 엔딩이 직접 고친다).
        /// </summary>
        public void Reset()
        {
            Progress.Reset();
            Risk.Reset();
            Wallet.Reset();
            Ending.Reset();
            Messaging.Reset();
            Screen.ResetExceptFrontEnd();
            Names.Reset();
        }
    }
}
