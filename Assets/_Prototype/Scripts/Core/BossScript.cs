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
        float idleTimer, startTimer;
        bool started;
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
                }
                return;
            }
            idleTimer += Time.deltaTime;
            if (idleTimer >= idleSeconds)
            {
                idleTimer = 0f;
                Post(Pick(ProtoGame.I.Db.boss?.idle));
            }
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
