using System;

namespace Game.Call.Events
{
    // B12 통화 이벤트 계약. 화면, 소리, 실장님, TV가 통화 내부를 모르고도 들을 수 있게 한다.
    // 듣는 쪽마다 쓰는 알림이 달라서 네 묶음으로 나눴다. 필요한 묶음만 받아 쓰면 된다.

    /// <summary>통화의 흐름.</summary>
    public interface ICallFlowEvents
    {
        /// <summary>단계 변화: 신호, 통화 중, 종료. 통화가 끝나면 종료에 머문다.</summary>
        event Action<CallPhase> PhaseChanged;

        /// <summary>끊김과 그 이유.</summary>
        event Action<HangUpReason> HungUp;

        /// <summary>통화 대기 변화. 시작이면 true, 끝이면 false.</summary>
        event Action<bool> HoldChanged;

        /// <summary>플레이어 말을 상대에게 넘기기 직전.</summary>
        event Action AwaitingReply;
    }

    /// <summary>오간 말.</summary>
    public interface ICallTalkEvents
    {
        /// <summary>대사 한 줄.</summary>
        event Action<CallLine> LineSpoken;

        /// <summary>정보 확인. 값은 확인된 정보 글자다.</summary>
        event Action<string> InfoConfirmed;
    }

    /// <summary>통화 상태의 값.</summary>
    public interface ICallStateEvents
    {
        /// <summary>상태 변화: 신뢰도, 기분.</summary>
        event Action<int, int> StateChanged;

        /// <summary>요구 단계 변화. 1~4.</summary>
        event Action<int> StageChanged;

        /// <summary>수법이 정해지거나 바뀜.</summary>
        event Action<Scheme> SchemeChanged;
    }

    /// <summary>돈과 번호.</summary>
    public interface ICallMoneyEvents
    {
        /// <summary>송금 약속: 승인번호, 금액(원).</summary>
        event Action<string, long> TransferPromised;

        /// <summary>다이얼 버튼: 누른 글자.</summary>
        event Action<char> DialPressed;
    }

    /// <summary>알림 전부.</summary>
    public interface ICallEvents : ICallFlowEvents, ICallTalkEvents, ICallStateEvents, ICallMoneyEvents
    {
    }

    /// <summary>알림을 내보내는 쪽(통화)이 쓰는 면.</summary>
    public interface ICallEventSink
    {
        void RaisePhase(CallPhase phase);
        void RaiseHungUp(HangUpReason reason);
        void RaiseHold(bool started);
        void RaiseAwaitingReply();
        void RaiseLine(CallLine line);
        void RaiseInfoConfirmed(string info);
        void RaiseState(int trust, int mood);
        void RaiseStage(int stage);
        void RaiseScheme(Scheme scheme);
        void RaiseTransferPromised(string approvalCode, long amount);
        void RaiseDial(char key);
    }

    /// <summary>
    /// 내보내는 쪽과 듣는 쪽을 잇는다. 통화는 <see cref="ICallEventSink"/>로만,
    /// 듣는 쪽은 <see cref="ICallEvents"/>나 그 묶음으로만 받아 쓴다.
    /// </summary>
    public sealed class CallEventHub : ICallEvents, ICallEventSink
    {
        public event Action<CallPhase> PhaseChanged;
        public event Action<HangUpReason> HungUp;
        public event Action<bool> HoldChanged;
        public event Action AwaitingReply;
        public event Action<CallLine> LineSpoken;
        public event Action<string> InfoConfirmed;
        public event Action<int, int> StateChanged;
        public event Action<int> StageChanged;
        public event Action<Scheme> SchemeChanged;
        public event Action<string, long> TransferPromised;
        public event Action<char> DialPressed;

        /// <summary>"대기"(Idle)는 알림으로 나가지 않는다.</summary>
        public void RaisePhase(CallPhase phase)
        {
            if (phase == CallPhase.Idle) return;
            PhaseChanged?.Invoke(phase);
        }

        public void RaiseHungUp(HangUpReason reason) => HungUp?.Invoke(reason);

        public void RaiseHold(bool started) => HoldChanged?.Invoke(started);

        public void RaiseAwaitingReply() => AwaitingReply?.Invoke();

        public void RaiseLine(CallLine line) => LineSpoken?.Invoke(line);

        public void RaiseInfoConfirmed(string info) => InfoConfirmed?.Invoke(info ?? "");

        public void RaiseState(int trust, int mood) => StateChanged?.Invoke(trust, mood);

        public void RaiseStage(int stage) => StageChanged?.Invoke(stage);

        public void RaiseScheme(Scheme scheme) => SchemeChanged?.Invoke(scheme);

        public void RaiseTransferPromised(string approvalCode, long amount) => TransferPromised?.Invoke(approvalCode ?? "", amount);

        public void RaiseDial(char key) => DialPressed?.Invoke(key);
    }
}
