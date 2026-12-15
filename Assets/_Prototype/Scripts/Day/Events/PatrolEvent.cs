using System.Collections;
using UnityEngine;

namespace Game.Prototype
{
    // 실장님 순찰(서브 8장): 발소리가 다가오면 업무 화면으로 돌아가야 한다. 들키면 조직 의심 +1, 3번이면 처리.
    // 2일차부터, 정전 중에는 돌지 않는다.
    public class PatrolEvent : OfficeEvent
    {
        static readonly Vector2 PatrolEvery = new Vector2(140f, 240f);
        const float PatrolWarning = 5f;

        readonly MonoBehaviour runner;
        readonly IBlackoutState blackout;
        readonly IDesktopView desktop;
        readonly IBossVoice boss;
        readonly IEndingTrigger endings;
        readonly IDeskCamera view;
        float patrolTimer;
        bool coming;

        public PatrolEvent(MonoBehaviour runner, IBlackoutState blackout, IDesktopView desktop, IBossVoice boss, IEndingTrigger endings, IDeskCamera view)
        {
            this.runner = runner;
            this.blackout = blackout;
            this.desktop = desktop;
            this.boss = boss;
            this.endings = endings;
            this.view = view;
        }

        public override void Begin()
        {
            patrolTimer = Random.Range(PatrolEvery.x, PatrolEvery.y);
        }

        public override void Tick()
        {
            if (DayRecord.Day >= 2 && !blackout.Blackout) Patrol();
        }

        void Patrol()
        {
            if (coming) return;
            patrolTimer -= Time.deltaTime;
            if (patrolTimer > 0f) return;
            TryStart();
        }

        internal bool TryStart()
        {
            if (coming || blackout.Blackout) return false;
            patrolTimer = Random.Range(PatrolEvery.x, PatrolEvery.y);
            runner.StartCoroutine(PatrolRoutine());
            return true;
        }

        IEnumerator PatrolRoutine()
        {
            coming = true;
            Vector3 back = view != null ? view.Seat.position - view.Seat.forward * 4f + view.Seat.right * 2f : Vector3.zero;
            Vector3 near = view != null ? view.Seat.position - view.Seat.forward * 1.2f : Vector3.zero;
            float t = 0f;
            int steps = 0;
            while (t < PatrolWarning)
            {
                // 뒤쪽에서 가까워지는 발소리
                float k = t / PatrolWarning;
                ProtoSfx.PlayAt("footsteps_hard_floor", Vector3.Lerp(back, near, k), 0.35f + 0.5f * k);
                steps++;
                yield return new WaitForSeconds(1.1f);
                t += 1.1f;
            }
            // 실장님이 등 뒤에 섬: 업무와 상관없는 창이 떠 있으면 들킴
            var caught = CaughtApp();
            if (caught != null)
            {
                DayRecord.OrgStrikes++;
                boss?.PostLine(b => b.patrolCaught);
                Watch.Log($"순찰 중 '{caught.Title}' 화면 적발 ({DayRecord.OrgStrikes}/3)");
                ProtoSfx.Play("error", 0.5f);
                if (DayRecord.OrgStrikes >= 3) endings.Trigger(EndingId.Disposal);
            }
            else Watch.Log("순찰: 이상 없음");
            yield return new WaitForSeconds(1.5f);
            ProtoSfx.PlayAt("footsteps_hard_floor", back, 0.25f);
            coming = false;
        }

        ProtoApp CaughtApp()
        {
            var d = desktop;
            if (d == null) return null;
            // 고개를 들고 TV 나 책상을 보고 있어도 화면은 그대로 보인다
            foreach (var a in d.Apps)
                if (!a.Work && a.Window != null && a.Window.Visible) return a;
            return null;
        }
    }
}
