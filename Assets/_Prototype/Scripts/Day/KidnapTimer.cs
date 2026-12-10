using UnityEngine;

namespace Game.Prototype
{
    // 납치·협박형(서브 2장): 겁을 주는 순간부터 상대가 다른 폰으로 가족에게 연락을 시도한다.
    // 연락이 닿기 전에 송금을 받아 내지 못하면 상대가 끊고 신고한다.
    public class KidnapTimer : MonoBehaviour, IKidnapClock
    {
        public static KidnapTimer I { get; private set; }
        public float seconds = 80f;

        public bool Running { get; private set; }
        public float Left { get; private set; }
        CallState state;

        void Awake() => I = this;

        void OnEnable() => CallEvents.PhaseChanged += OnPhase;
        void OnDisable() => CallEvents.PhaseChanged -= OnPhase;

        void OnPhase(CallPhase p)
        {
            if (p != CallPhase.InCall) Running = false;
        }

        public void Begin(CallState s)
        {
            state = s;
            Left = seconds;
            Running = true;
            CallEvents.RaiseLine(false, $"[상대가 가족과 연락하기 전에 끝내야 함. 약 {Mathf.RoundToInt(seconds)}초]");
        }

        void Update()
        {
            if (!Running) return;
            var cc = CallController.I;
            if (cc == null || cc.State != state || cc.Phase != CallPhase.InCall) { Running = false; return; }
            if (ProtoGame.I.Context.Transfers.Pending != null && ProtoGame.I.Context.Transfers.Pending.victim == state.Persona) { Running = false; return; }
            if (state.OnHold) return;
            Left -= Time.deltaTime;
            if (Left <= 0f)
            {
                Running = false;
                cc.VictimHangUp("잠깐만... 애랑 연락 됐어요! 멀쩡하다는데? 당신 사기꾼이지? 신고할 거예요!", true);
            }
        }
    }
}
