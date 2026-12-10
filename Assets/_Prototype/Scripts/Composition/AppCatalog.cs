using System.Collections.Generic;

namespace Game.Prototype
{
    // 앱 등록: 데스크톱에 올릴 앱을 만든다. 앱을 더할 때 고치는 곳은 여기 한 줄이다.
    public class AppCatalog : IAppSource
    {
        public IReadOnlyList<ProtoApp> CreateApps()
        {
            return new List<ProtoApp>
            {
                new ListApp(),
                new BrowserApp(),
                new NotepadApp(),
                new PhoneApp(),
                new ScriptApp(),
                new TransferApp(),
                new MessengerApp(),
                new MicApp(),
                // 서브 기획 앱(날짜에 따라 열림, 서브 4장)
                new AccountApp(),
                new VoiceChangerApp(),
                new StatsApp(),
                new ChatApp(),
                new SmsApp(),
                new DeepVoiceApp(),
                new DocGenApp(),
                new TrashApp(),
                new MailApp(),
                new NewsApp(),
                new MineApp(),
                new EvidenceApp(),
                new WatchLogApp(),
                new DayEndApp(),
                new LeaveApp(),
                new ShopApp(),
                new ChoiceApp(),
            };
        }
    }
}
