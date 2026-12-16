namespace Game.Prototype
{
    // 입금 대기 한 건을 들고 있는 자리. 통화가 끝나면 비운다(승인번호는 통화 중에 넣어야 한다).
    public class TransferDesk : ITransferDesk
    {
        public PendingTransfer Pending { get; set; }

        public TransferDesk()
        {
            CallEvents.HungUp += _ => Pending = null;
        }
    }
}
