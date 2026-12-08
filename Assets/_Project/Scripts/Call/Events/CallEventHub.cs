using System;

namespace Game.Call.Events
{
    /// <summary>
    /// B12. 알리는 쪽과 듣는 쪽을 잇는 구현. 통화 쪽에는 ICallEventSink로,
    /// 듣는 쪽에는 ICallEvents로 넘겨서 서로를 모르게 한다.
    /// </summary>
    public sealed class CallEventHub : ICallEvents, ICallEventSink
    {
        public event Action<CallPhase> PhaseChanged;
        public event Action<CallLine> LineAdded;
        public event Action<int, int> StatsChanged;
        public event Action<int> StageChanged;
        public event Action<string> InfoConfirmed;
        public event Action<HangUpReason> HungUp;
        public event Action<string, long> TransferPromised;
        public event Action<char> DialKeyPressed;
        public event Action<Scheme> SchemeChanged;
        public event Action<bool> HoldChanged;
        public event Action AwaitingReply;

        public void RaisePhase(CallPhase phase)
        {
            if (phase == CallPhase.Idle) return; // Idle은 값으로만 있다
            PhaseChanged?.Invoke(phase);
        }

        public void RaiseLine(CallLine line) => LineAdded?.Invoke(line);
        public void RaiseStats(int trust, int mood) => StatsChanged?.Invoke(trust, mood);
        public void RaiseStage(int stage) => StageChanged?.Invoke(stage);
        public void RaiseInfoConfirmed(string info) => InfoConfirmed?.Invoke(info ?? "");
        public void RaiseHungUp(HangUpReason reason) => HungUp?.Invoke(reason);
        public void RaiseTransferPromised(string approvalCode, long amount) => TransferPromised?.Invoke(approvalCode ?? "", amount);
        public void RaiseDialKey(char key) => DialKeyPressed?.Invoke(key);
        public void RaiseScheme(Scheme scheme) => SchemeChanged?.Invoke(scheme);
        public void RaiseHold(bool started) => HoldChanged?.Invoke(started);
        public void RaiseAwaitingReply() => AwaitingReply?.Invoke();
    }
}
