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
            if (go.GetComponent<DayCycle>() == null) go.AddComponent<DayCycle>();
            // 서브 기획 시스템은 씬을 고치지 않고 여기서 붙인다
            if (go.GetComponent<MuleAccount>() == null) go.AddComponent<MuleAccount>();
            if (go.GetComponent<EventDirector>() == null) go.AddComponent<EventDirector>();
            if (go.GetComponent<Endings>() == null) go.AddComponent<Endings>();
            if (go.GetComponent<CallLogWriter>() == null) go.AddComponent<CallLogWriter>();
            if (go.GetComponent<KidnapTimer>() == null) go.AddComponent<KidnapTimer>();
            if (go.GetComponent<FrontEnd>() == null) go.AddComponent<FrontEnd>();

            // 씬에 놓인 객체. 이 시점은 그 객체들의 Awake 전이다
            var desktop = Object.FindAnyObjectByType<Win98Desktop>();
            if (desktop != null) desktop.Bind(new AppCatalog(), clock);
        }
    }
}
