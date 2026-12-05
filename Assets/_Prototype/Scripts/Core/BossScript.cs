using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Prototype
{
    // 실장님 업무 메신저. 이벤트마다 proto_data.json 의 boss 문장 중 하나를 보낸다.
    // 대사는 기획이 나중에 전부 다시 쓴다(반말 예정). 여기서는 흐름만 맞춘다.
    public class BossScript : MonoBehaviour
    {
        public static BossScript I { get; private set; }

        public struct Message
        {
            public bool fromBoss;
            public string time;
            public string text;
        }

        public readonly List<Message> Log = new List<Message>();
        public event Action<Message> Posted;

        public float firstMessageDelay = 2.5f;
        public float idleSeconds = 150f;
        public float watchSeconds = 30f;      // 모니터에서 눈을 뗀 채 이만큼 지나면 감시 메시지
        public float watchCooldown = 90f;
        public float threatMinutes = 16 * 60; // 이 시각에 할당량 절반도 못 채웠으면 협박 1회
        float idleTimer, startTimer, awayTimer, watchWait;
        bool started, threatened;
        int hangups;

        void Awake() => I = this;

        void OnEnable()
        {
            CallEvents.HungUp += OnHungUp;
            CallEvents.PhaseChanged += OnPhase;
        }

        void OnDisable()
        {
            CallEvents.HungUp -= OnHungUp;
            CallEvents.PhaseChanged -= OnPhase;
            if (ProtoGame.I != null) ProtoGame.I.Success -= OnSuccess;
        }

        void Start()
        {
            ProtoGame.I.Success += OnSuccess;
        }

        void Update()
        {
            if (!started)
            {
                startTimer += Time.deltaTime;
                if (startTimer >= firstMessageDelay)
                {
                    started = true;
                    var lines = ProtoGame.I.Db.boss?.start;
                    if (lines != null)
                        for (int i = 0; i < lines.Length; i++) Post(lines[i]);
                    if (DayRecord.Warnings > 0) Post(Pick(ProtoGame.I.Db.boss?.warned));
                }
                return;
            }
            var g = ProtoGame.I;
            if (g.DayOver) return;

            Watch();
            if (!threatened && g.Minutes >= threatMinutes && g.Player.amount < g.Quota / 2)
            {
                threatened = true;
                Post(Pick(g.Db.boss?.threat));
            }

            idleTimer += Time.deltaTime;
            if (idleTimer >= idleSeconds)
            {
                idleTimer = 0f;
                Post(Pick(ProtoGame.I.Db.boss?.idle));
            }
        }

        // 감시: 통화 중이 아닐 때 모니터 말고 다른 곳을 오래 보고 있으면 한마디
        void Watch()
        {
            if (watchWait > 0f) watchWait -= Time.deltaTime;
            var view = DeskView.I;
            var call = CallController.I;
            bool inCall = call != null && (call.Phase == CallPhase.Ringing || call.Phase == CallPhase.InCall);
            if (view == null || view.pose == DeskView.Pose.Monitor || inCall)
            {
                awayTimer = 0f;
                return;
            }
            awayTimer += Time.deltaTime;
            if (awayTimer >= watchSeconds && watchWait <= 0f)
            {
                awayTimer = 0f;
                watchWait = watchCooldown;
                Post(Pick(ProtoGame.I.Db.boss?.watch));
            }
        }

        // 최하위 처분 직전(DayCycle 이 부름)
        public void Cull() => Post(Pick(ProtoGame.I.Db.boss?.cull));

        // 퇴근 평가(DayCycle 이 부름)
        public void DayEnd(bool met, int warnings)
        {
            var b = ProtoGame.I.Db.boss;
            if (met)
            {
                Post(Pick(b?.evalPass));
                Post(Pick(b?.dayEnd));
            }
            else if (warnings >= DayRecord.MaxWarnings) Post(Pick(b?.fired));
            else Post(Pick(b?.evalFail));
        }

        void OnPhase(CallPhase p)
        {
            if (p == CallPhase.InCall) idleTimer = 0f;
        }

        void OnHungUp(string reason)
        {
            if (reason != "상대가 끊음") return;
            hangups++;
            if (hangups == 1 || hangups % 2 == 0) Post(Pick(ProtoGame.I.Db.boss?.hangup));
        }

        void OnSuccess(ProtoGame.Agent a, long amount)
        {
            if (a.isPlayer)
            {
                idleTimer = 0f;
                Post(Pick(ProtoGame.I.Db.boss?.success));
            }
            else if (amount >= 30_000_000)
            {
                Post(Pick(ProtoGame.I.Db.boss?.coworkerBig));
            }
        }

        public void Post(string text, bool fromBoss = true)
        {
            if (string.IsNullOrEmpty(text)) return;
            var m = new Message { fromBoss = fromBoss, time = ProtoGame.I.ClockText, text = text };
            Log.Add(m);
            Posted?.Invoke(m);
        }

        static string Pick(string[] lines) =>
            lines == null || lines.Length == 0 ? null : lines[Random.Range(0, lines.Length)];
    }
}
