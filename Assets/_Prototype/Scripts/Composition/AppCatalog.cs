using System.Collections.Generic;

namespace Game.Prototype
{
    // 앱 등록: 데스크톱에 올릴 앱을 만들고, 앱마다 필요한 것만 골라 넘긴다.
    // 앱을 더할 때 고치는 곳은 여기 한 줄이다.
    public class AppCatalog : IAppSource
    {
        readonly GameContext c;

        public AppCatalog(GameContext context)
        {
            c = context;
        }

        public IReadOnlyList<ProtoApp> CreateApps()
        {
            // 다른 앱이 계약으로 받아 쓰는 앱은 먼저 만든다. 등록 순서는 아래 목록 그대로다
            var evidence = new EvidenceApp(c.Risk, c.Unlocks);
            var mail = new MailApp(c.Db, c.BossVoice, c.Notifier, c.Risk);
            c.Evidence = evidence;
            c.Mail = mail;
            var apps = new List<ProtoApp>
            {
                new ListApp(c.Db, c.Launcher, c.Roster),
                new BrowserApp(c.Db, c.Clues),
                new NotepadApp(c.Clues),
                new PhoneApp(c.Calls, c.VoiceStatus, c.Kidnap, evidence, c.Notifier, c.Plan),
                new ScriptApp(c.Calls, c.Plan),
                new TransferApp(c.Transfers, c.Scores, c.Mule, c.Plan),
                new MessengerApp(c.Db, c.Boss, c.Notifier),
                new MicApp(c.VoiceDevices),
                // 서브 기획 앱(날짜에 따라 열림, 서브 4장)
                new AccountApp(c.Mule, c.Clock, evidence, c.Notifier),
                new VoiceChangerApp(),
                new StatsApp(c.Scores, c.Mule, c.Risk),
                new ChatApp(c.Db, c.Mule, c.Notifier, c.Risk),
                new SmsApp(c.Db, c.Notifier, c.Roster, c.Risk),
                new DeepVoiceApp(c.Db),
                new DocGenApp(c.Calls),
                new TrashApp(c.Db, c.Notifier, c.Unlocks),
                mail,
                new NewsApp(c.Plan),
                new MineApp(),
                evidence,
                new WatchLogApp(evidence, c.Notifier),
                new DayEndApp(c.Scores, c.DayClose),
                new LeaveApp(c.Scores, c.Clock),
                new ShopApp(c.Scores, c.Risk),
                new ChoiceApp(c.Endings),
            };
            foreach (var a in apps) a.Unlocks = c.Unlocks;
            return apps;
        }
    }
}
