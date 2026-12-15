namespace Game.Prototype
{
    // 근무 중 이벤트 조립: 이벤트 목록을 만들어 EventDirector에 넘긴다.
    // 이벤트를 더할 때 고치는 곳은 여기 목록이다.
    public static class EventAssembly
    {
        public static void Compose(EventDirector director, GameContext c, DevMenu devMenu)
        {
            var subtitles = new SubtitleOverlay(c.Calls, c.View);
            var broadcast = new OfficeBroadcast(subtitles, c.Ambience, c.Tv);
            var blackout = new BlackoutEvent(director, c.Clock, c.Plan, c.Calls, c.BossVoice, broadcast, c.Ambience);
            var escape = new CoworkerEscapeEvent(c.Clock, c.Plan, c.Scores, c.Seats, broadcast);
            var mail = new MailEvent(c.Clock, c.Db, () => c.Mail);
            var patrol = new PatrolEvent(director, blackout, c.Desktop, c.BossVoice, c.Endings, c.View);
            var slack = new SlackWatch(blackout, c.Desktop, c.BossVoice);
            var bigSuccess = new BigSuccessRaise(director, c.Scores, c.BossVoice, c.Tv);
            var riskWarning = new RiskWarning(c.Risk, c.BossVoice, c.Tv);
            c.Blackout = blackout;
            devMenu.BindEvents(blackout.TryStart, escape.TryStart, patrol.TryStart);
            // 시작 순서와 매 프레임 순서가 다르다. 순찰은 주기를 가장 먼저 뽑지만, 같은 프레임에 정전이 시작하면 돌지 않아야 해서 정전 뒤에 본다
            director.Init(c.Clock, c.Pause, c.Endings, subtitles,
                new OfficeEvent[] { patrol, bigSuccess, riskWarning, blackout, escape, mail, slack },
                new OfficeEvent[] { blackout, escape, mail, patrol, slack, bigSuccess, riskWarning });
        }
    }
}
