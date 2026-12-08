using System;

namespace Game.Call.Events
{
    /// <summary>
    /// B12. 통화 이벤트 계약(듣는 쪽). 화면, 소리, 실장님, TV는 이것만 듣고 통화 내부는 모른다.
    /// </summary>
    public interface ICallEvents
    {
        /// <summary>단계 변화: 신호, 통화 중, 종료. Idle은 나가지 않는다.</summary>
        event Action<CallPhase> PhaseChanged;

        /// <summary>대사 한 줄.</summary>
        event Action<CallLine> LineAdded;

        /// <summary>상태 변화: 신뢰도, 기분.</summary>
        event Action<int, int> StatsChanged;

        /// <summary>요구 단계 변화: 1~4.</summary>
        event Action<int> StageChanged;

        /// <summary>정보 확인: 확인된 정보 글자.</summary>
        event Action<string> InfoConfirmed;

        /// <summary>끊김: 이유.</summary>
        event Action<HangUpReason> HungUp;

        /// <summary>송금 약속: 승인번호, 금액.</summary>
        event Action<string, long> TransferPromised;

        /// <summary>다이얼 버튼: 누른 글자.</summary>
        event Action<char> DialKeyPressed;

        /// <summary>수법 변화: 판정된 수법.</summary>
        event Action<Scheme> SchemeChanged;

        /// <summary>대기 변화: true 시작, false 끝.</summary>
        event Action<bool> HoldChanged;

        /// <summary>상대 대답 대기: 플레이어 말을 상대에게 넘기기 직전.</summary>
        event Action AwaitingReply;
    }
}
