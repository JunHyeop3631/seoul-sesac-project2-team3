namespace Game.Prototype
{
    // 통화와 송금 확인 창 사이의 한 칸: 입금 대기는 한 번에 한 건.
    public interface ITransferDesk
    {
        PendingTransfer Pending { get; set; }
    }
}
