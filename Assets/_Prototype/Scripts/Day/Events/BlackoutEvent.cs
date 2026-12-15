using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Prototype
{
    // 정전(서브 9장): 통화가 끊기고 시계가 멈춘다. 어둠 속에서 휴지통을 몰래 볼 기회(순찰 없음).
    public class BlackoutEvent : OfficeEvent, IBlackoutState
    {
        const float BlackoutSeconds = 35f;

        readonly MonoBehaviour runner;
        readonly IWorkClock clock;
        readonly IDayPlan plan;
        readonly ICallLine calls;
        readonly IBossVoice boss;
        readonly OfficeBroadcast broadcast;
        readonly IAmbience ambience;
        float blackoutAt = -1f;   // 정전이 시작하는 시각(게임 분). 없으면 -1
        readonly List<(Light light, float intensity)> lights = new List<(Light, float)>();

        public BlackoutEvent(MonoBehaviour runner, IWorkClock clock, IDayPlan plan, ICallLine calls, IBossVoice boss, OfficeBroadcast broadcast, IAmbience ambience)
        {
            this.runner = runner;
            this.clock = clock;
            this.plan = plan;
            this.calls = calls;
            this.boss = boss;
            this.broadcast = broadcast;
            this.ambience = ambience;
        }

        public bool Blackout { get; private set; }

        public override void Begin()
        {
            if (plan.HasEvent("blackout")) blackoutAt = Random.Range(11 * 60f, 14 * 60f);
        }

        public override void Tick()
        {
            if (blackoutAt > 0f && clock.Minutes >= blackoutAt) TryStart();
        }

        internal bool TryStart()
        {
            if (Blackout) return false;
            blackoutAt = -1f;
            runner.StartCoroutine(BlackoutRoutine());
            return true;
        }

        public override void End() => RestoreLights();

        IEnumerator BlackoutRoutine()
        {
            Blackout = true;
            clock.Paused = true;
            calls?.HangUpByBlackout();
            lights.Clear();
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l == null || !l.enabled) continue;
                lights.Add((l, l.intensity));
            }
            foreach (var f in Object.FindObjectsByType<FluorescentFlicker>(FindObjectsSortMode.None)) f.enabled = false;
            foreach (var (l, i) in lights) l.intensity = i * 0.04f;
            ambience?.DuckAmbient(0.15f);
            ProtoSfx.Play("error", 0.3f);
            Watch.Log("정전 발생");
            yield return new WaitForSeconds(2.5f);
            boss?.PostLine(b => b.blackout);
            yield return new WaitForSeconds(BlackoutSeconds);
            // 형광등이 깜빡이며 다시 들어온다
            for (int i = 0; i < 4; i++)
            {
                foreach (var (l, v) in lights) if (l) l.intensity = v * (i % 2 == 0 ? 0.8f : 0.1f);
                yield return new WaitForSeconds(0.12f);
            }
            RestoreLights();
            ambience?.DuckAmbient(1f);
            clock.Paused = false;
            Blackout = false;
            broadcast.Broadcast("전력 복구. 끊긴 통화는 다시 걸 것.");
        }

        void RestoreLights()
        {
            foreach (var (l, i) in lights) if (l) l.intensity = i;
            lights.Clear();
            foreach (var f in Object.FindObjectsByType<FluorescentFlicker>(FindObjectsSortMode.None)) f.enabled = true;
        }
    }
}
