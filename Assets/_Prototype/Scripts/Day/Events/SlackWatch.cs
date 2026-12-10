using UnityEngine;

namespace Game.Prototype
{
    // 딴짓 감시(서브 8장): 업무와 상관없는 앱을 오래 열어 두면 실장님이 경고한다.
    // 2일차부터, 정전 중에는 보지 않는다.
    public class SlackWatch : OfficeEvent
    {
        const float SlackSeconds = 45f;
        const float SlackCooldown = 90f;

        readonly IBlackoutState blackout;
        readonly IDesktopView desktop;
        readonly IBossVoice boss;
        float slackTimer, slackWait;

        public SlackWatch(IBlackoutState blackout, IDesktopView desktop, IBossVoice boss)
        {
            this.blackout = blackout;
            this.desktop = desktop;
            this.boss = boss;
        }

        public override void Tick()
        {
            if (DayRecord.Day >= 2 && !blackout.Blackout) Slack();
        }

        void Slack()
        {
            if (slackWait > 0f) slackWait -= Time.deltaTime;
            var f = desktop != null ? desktop.Focused : null;
            if (f == null || f.App.Work || !f.Visible) { slackTimer = 0f; return; }
            slackTimer += Time.deltaTime;
            if (slackTimer >= SlackSeconds && slackWait <= 0f)
            {
                slackTimer = 0f;
                slackWait = SlackCooldown;
                boss?.PostLine(b => b.slack);
                Watch.Log($"업무 외 프로그램 '{f.App.Title}' {Mathf.RoundToInt(SlackSeconds)}초 이상 사용");
            }
        }
    }
}
