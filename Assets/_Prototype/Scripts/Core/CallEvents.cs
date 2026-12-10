using System;
using UnityEngine;

namespace Game.Prototype
{
    // 기획서 10장 계약 3: 통화 이벤트. UI, 사운드, 실장님, TV는 이 이벤트만 듣는다.
    public static class CallEvents
    {
        public static event Action<CallPhase> PhaseChanged;
        public static event Action<bool, string> Line;          // (플레이어 여부, 문장). 시스템 안내는 Line(false, "[...]")
        public static event Action<float, float> StateChanged;  // 신뢰도, 기분
        public static event Action<int> StageChanged;
        public static event Action<string> InfoRevealed;
        public static event Action<string> HungUp;              // 이유
        public static event Action<string, long> TransferPromised; // 승인번호, 금액
        public static event Action Waiting;                     // 상대가 말하는 중
        public static event Action<char> KeyPressed;            // 다이얼 버튼
        public static event Action<string> SchemeChanged;       // 플레이어 말에서 판정한 수법이 정해지거나 바뀜
        public static event Action<bool> HoldChanged;           // 통화 대기 시작(true)과 끝(false)

        internal static void RaisePhase(CallPhase p) => PhaseChanged?.Invoke(p);
        internal static void RaiseLine(bool player, string t) => Line?.Invoke(player, t);
        internal static void RaiseState(float t, float m) => StateChanged?.Invoke(t, m);
        internal static void RaiseStage(int s) => StageChanged?.Invoke(s);
        internal static void RaiseInfo(string s) => InfoRevealed?.Invoke(s);
        internal static void RaiseHungUp(string r) => HungUp?.Invoke(r);
        internal static void RaiseTransfer(string c, long a) => TransferPromised?.Invoke(c, a);
        internal static void RaiseWaiting() => Waiting?.Invoke();
        public static void RaiseKey(char c) => KeyPressed?.Invoke(c);
        internal static void RaiseScheme(string s) => SchemeChanged?.Invoke(s);
        internal static void RaiseHold(bool on) => HoldChanged?.Invoke(on);

        // 도메인 리로드를 끈 설정에서도 이전 플레이의 구독자가 남지 않게 한다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics()
        {
            PhaseChanged = null; Line = null; StateChanged = null; StageChanged = null; InfoRevealed = null;
            HungUp = null; TransferPromised = null; Waiting = null; KeyPressed = null;
            SchemeChanged = null; HoldChanged = null;
        }
    }
}
