namespace Game.Prototype
{
    // 통화에서 넘어온 입금 대기 한 건. 송금 확인 창에서 승인번호를 넣으면 실적이 된다.
    public class PendingTransfer
    {
        public string code;
        public long amount;
        public Persona victim;
    }
}
