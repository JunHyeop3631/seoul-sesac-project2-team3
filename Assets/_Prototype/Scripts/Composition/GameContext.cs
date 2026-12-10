using Game.Prototype.Voice;

namespace Game.Prototype
{
    // 조립 결과: 역할별 창구. 조립 지점(Composition)과 Editor 검증 도구만 쓴다.
    public class GameContext
    {
        // 하루 상태
        public ProtoDatabase Db;
        public IWorkClock Clock;
        public IScoreboard Scores;
        public ICoworkerSim Coworkers;
        public IClueBook Clues;
        public ITransferDesk Transfers;
        public IMuleAccount Mule;
        public IKidnapClock Kidnap;
        public IDayClose DayClose;

        // 통화
        public ICallLine Calls;
        public IVoiceLinkStatus VoiceStatus;
        public IVoiceDevices VoiceDevices;

        // 실장님
        public IBossFeed Boss;

        // 데스크톱 셸
        public IAppLauncher Launcher;
        public IDesktopView Desktop;
        public INotifier Notifier;
    }
}
