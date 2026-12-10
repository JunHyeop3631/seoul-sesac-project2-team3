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
            var pause = new GamePause(calls, calls, calls);

            var context = new GameContext
            {
                Db = db,
                Clock = clock,
                Scores = scores,
                Coworkers = coworkers,
                Clues = new ClueBook(host.NoteText),
                Transfers = new TransferDesk(),
                Plan = plan,
                Roster = plan,
                Unlocks = plan,
                Risk = new RiskMeter(boss),
                Calls = calls,
                VoiceStatus = calls,
                VoiceDevices = calls,
                Boss = boss,
                BossVoice = boss,
                Launcher = desktop,
                Desktop = desktop,
                Notifier = desktop,
                Pause = pause,
                Settings = new SettingsApplier(pause, calls),
                Reloader = new SceneReloader(pause),
                Seats = new CoworkerSeats(db, audio),
            };
            host.Bind(context, clock, coworkers);
            if (boss != null) boss.Bind(db, scores, context.Clues, clock, plan, calls, desktop, desktop);

            var go = host.gameObject;
            var dayCycle = Attach<DayCycle>(go);
            context.DayClose = dayCycle;
            // 서브 기획 시스템은 씬을 고치지 않고 여기서 붙인다
            var mule = Attach<MuleAccount>(go);
            mule.Init(context.Risk, scores, clock, plan, desktop);
            context.Mule = mule;
            EventAssembly.Compose(Attach<EventDirector>(go), context);
            Attach<Endings>(go);
            Attach<CallLogWriter>(go).Init(calls, calls, clock);
            var kidnap = Attach<KidnapTimer>(go);
            kidnap.Init(calls, context.Transfers);
            context.Kidnap = kidnap;
            Attach<FrontEnd>(go);

            var gameOver = new GameOverScreen(scores, calls);
            dayCycle.Init(clock, scores, calls, context.Mule, boss, context.Risk, desktop, context.Reloader, context.Seats,
                new CullScene(dayCycle, scores, boss, context.Seats, calls, gameOver), gameOver, new DevKeys(clock, context.Risk, context.Reloader));

            if (calls != null) CallAssembly.Compose(calls, context);
            if (desktop != null) desktop.Bind(new AppCatalog(context), clock, plan);
        }

        // 씬을 고치지 않고 진입점 객체에 붙인다. 이미 있으면 그것을 쓴다
        static T Attach<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }
    }
}
