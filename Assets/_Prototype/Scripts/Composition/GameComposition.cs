using UnityEngine;

namespace Game.Prototype
{
    // 조립 지점: 하루를 이루는 객체를 만들고 서로 이어 준다. ProtoGame.Awake 가 한 번 부른다.
    public static class GameComposition
    {
        public static void Compose(ProtoGame host)
        {
            var db = ProtoDatabase.Load();
            long quotaBonus = DayRollover.Apply();
            var plan = new DayPlan(db);
            var scores = new Scoreboard(db, quotaBonus, plan);
            var coworkers = new CoworkerSim(scores, host.coworkerInterval, host.coworkersActive);
            var clock = new WorkClock(host.startMinutes, host.endMinutes, host.gameMinutesPerSecond, host.Paused, coworkers);
            // 씬에 놓인 객체. 이 시점은 그 객체들의 Awake 전이다
            var calls = Object.FindAnyObjectByType<CallController>();
            var boss = Object.FindAnyObjectByType<BossScript>();
            var desktop = Object.FindAnyObjectByType<Win98Desktop>();
            var audio = Object.FindAnyObjectByType<ProtoAudio>();
            var view = Object.FindAnyObjectByType<DeskView>();
            var tv = Object.FindAnyObjectByType<LeaderboardTv>();
            var monitor = Object.FindAnyObjectByType<MonitorScreen>();
            var pause = new GamePause(calls, calls, calls);

            var context = new GameContext
            {
                Db = db,
                Clock = clock,
                Scores = scores,
                Clues = new ClueBook(host.NoteText),
                Transfers = new TransferDesk(),
                Plan = plan,
                Roster = plan,
                Unlocks = plan,
                Calls = calls,
                VoiceStatus = calls,
                VoiceDevices = calls,
                Boss = boss,
                BossVoice = boss,
                Launcher = desktop,
                Desktop = desktop,
                Notifier = desktop,
                Pause = pause,
                Settings = new SettingsApplier(pause, calls, audio, view),
                Reloader = new SceneReloader(pause),
                Seats = new CoworkerSeats(db, audio),
                View = view,
                Tv = tv,
                Ambience = audio,
            };
            host.Bind(context, clock, coworkers);

            // 서브 기획 시스템은 씬을 고치지 않고 여기서 붙인다. 붙이는 순서가 Start 와 Update 가 도는 순서다
            var go = host.gameObject;
            var dayCycle = Attach<DayCycle>(go);
            var mule = Attach<MuleAccount>(go);
            var director = Attach<EventDirector>(go);
            var endings = Attach<Endings>(go);
            var callLog = Attach<CallLogWriter>(go);
            var kidnap = Attach<KidnapTimer>(go);
            var front = Attach<FrontEnd>(go);
            front.Init(clock, pause, endings, context.Reloader, context.Settings, desktop, () => TitleScene.Create(monitor, view, audio));

            // 붙인 것들과 씬 객체를 서로 이어 준다
            context.Endings = endings;
            var risk = new RiskMeter(boss, endings);
            context.Risk = risk;
            context.DayClose = dayCycle;
            context.Mule = mule;
            context.Kidnap = kidnap;
            if (boss != null) boss.Bind(db, scores, context.Clues, clock, plan, calls, desktop, desktop, endings, view);
            mule.Init(context.Risk, scores, clock, plan, desktop);
            var devMenu = Attach<DevMenu>(go);
            devMenu.Init(context, clock, scores, risk);
            EventAssembly.Compose(director, context, devMenu);
            // 엔딩을 더할 때 고치는 곳은 이 목록이다
            endings.Init(clock, coworkers, calls, pause, scores, db, context.Reloader, new EndingScreen(),
                new IEndingIntro[] { new ArrestIntro(scores, tv, view, context.Ambience), new DisposalIntro(view), new EscapeIntro(), new WhistleIntro(), new LoyalIntro() });
            callLog.Init(calls, calls, clock);
            kidnap.Init(calls, context.Transfers);
            var gameOver = new GameOverScreen(scores, calls);
            dayCycle.Init(clock, scores, calls, mule, boss, context.Risk, desktop, context.Reloader, context.Seats, endings,
                new CullScene(dayCycle, scores, boss, context.Seats, calls, gameOver, view), gameOver, new DevKeys(clock, context.Risk, context.Reloader));

            if (calls != null) CallAssembly.Compose(calls, context);
            if (desktop != null) desktop.Bind(new AppCatalog(context), clock, plan, new MonitorSwap(monitor, view), devMenu.TryOpen);

            // 3D 씬의 객체들
            if (view != null) view.Bind(monitor, calls, front, endings);
            if (monitor != null) monitor.Bind(calls, front);
            if (tv != null) tv.Bind(scores, db, clock);
            if (audio != null) audio.Bind(boss, scores, monitor);
            foreach (var glow in Object.FindObjectsByType<TvGlow>(FindObjectsInactive.Include, FindObjectsSortMode.None)) glow.Bind(tv);
        }

        // 씬을 고치지 않고 진입점 객체에 붙인다. 이미 있으면 그것을 쓴다
        static T Attach<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }
    }
}
