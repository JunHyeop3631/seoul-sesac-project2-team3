namespace Game.Prototype
{
    // 입금 대기 한 건을 들고 있는 자리.
    public class TransferDesk : ITransferDesk
    {
        public PendingTransfer Pending { get; set; }
    }
}
