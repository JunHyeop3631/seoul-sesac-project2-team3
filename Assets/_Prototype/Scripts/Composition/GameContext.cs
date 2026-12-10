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

        // 날짜 표와 위험도
        public IDayPlan Plan;
        public IRoster Roster;
        public IUnlocks Unlocks;
        public IRiskMeter Risk;
        public IBlackoutState Blackout;
        public IEndingTrigger Endings;

        // 통화
        public ICallLine Calls;
        public IVoiceLinkStatus VoiceStatus;
        public IVoiceDevices VoiceDevices;

        // 실장님
        public IBossFeed Boss;
        public IBossVoice BossVoice;

        // 멈춤, 설정 반영, 씬 재로드, 동료 자리
        public IGamePause Pause;
        public IFrontEndState Front;
        public SettingsApplier Settings;
        public ISceneReloader Reloader;
        public ICoworkerSeats Seats;

        // 3D 씬
        public IDeskCamera View;
        public ITvBoard Tv;
        public IAmbience Ambience;

        // 데스크톱 셸
        public IAppLauncher Launcher;
        public IDesktopView Desktop;
        public INotifier Notifier;

        // 다른 쪽이 계약으로 받아 쓰는 앱. 앱을 만들 때(AppCatalog) 채운다
        public IEvidenceCollector Evidence;
        public IMailDrop Mail;
    }
}
