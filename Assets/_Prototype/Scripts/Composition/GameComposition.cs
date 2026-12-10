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
            var scores = new Scoreboard(db, quotaBonus);
            var coworkers = new CoworkerSim(scores, host.coworkerInterval, host.coworkersActive);
            var clock = new WorkClock(host.startMinutes, host.endMinutes, host.gameMinutesPerSecond, host.Paused, coworkers);
            var context = new GameContext
            {
                Db = db,
                Clock = clock,
                Scores = scores,
                Coworkers = coworkers,
                Clues = new ClueBook(host.NoteText),
                Transfers = new TransferDesk(),
            };
            host.Bind(context, clock, coworkers);

            var go = host.gameObject;
            context.DayClose = Attach<DayCycle>(go);
            // 서브 기획 시스템은 씬을 고치지 않고 여기서 붙인다
            context.Mule = Attach<MuleAccount>(go);
            Attach<EventDirector>(go);
            Attach<Endings>(go);
            Attach<CallLogWriter>(go);
            context.Kidnap = Attach<KidnapTimer>(go);
            Attach<FrontEnd>(go);

            // 씬에 놓인 객체. 이 시점은 그 객체들의 Awake 전이다
            var calls = Object.FindAnyObjectByType<CallController>();
            context.Calls = calls;
            context.VoiceStatus = calls;
            context.VoiceDevices = calls;
            var boss = Object.FindAnyObjectByType<BossScript>();
            context.Boss = boss;
            context.BossVoice = boss;
            var desktop = Object.FindAnyObjectByType<Win98Desktop>();
            context.Launcher = desktop;
            context.Desktop = desktop;
            context.Notifier = desktop;
            if (desktop != null) desktop.Bind(new AppCatalog(context), clock);
        }

        // 씬을 고치지 않고 진입점 객체에 붙인다. 이미 있으면 그것을 쓴다
        static T Attach<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }
    }
}
