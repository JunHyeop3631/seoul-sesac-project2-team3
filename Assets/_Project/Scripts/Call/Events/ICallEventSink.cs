namespace Game.Call.Events
{
    /// <summary>B12. 통화 이벤트 계약(알리는 쪽). 통화 쪽은 이것으로만 알린다.</summary>
    public interface ICallEventSink
    {
        void RaisePhase(CallPhase phase);
        void RaiseLine(CallLine line);
        void RaiseStats(int trust, int mood);
        void RaiseStage(int stage);
        void RaiseInfoConfirmed(string info);
        void RaiseHungUp(HangUpReason reason);
        void RaiseTransferPromised(string approvalCode, long amount);
        void RaiseDialKey(char key);
        void RaiseScheme(Scheme scheme);
        void RaiseHold(bool started);
        void RaiseAwaitingReply();
    }
}
