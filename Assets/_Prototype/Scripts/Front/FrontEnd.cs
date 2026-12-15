using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Prototype
{
    // 타이틀, 오프닝, 일시정지, 설정(서브 12장).
    // - 타이틀: 불 꺼진 사무실에서 모니터만 빛나는 장면(픽셀 카메라) + 픽셀 글꼴 메뉴(새로 시작, 이어하기, 설정, 게임 종료)
    // - 오프닝: 타격음 뒤 눈을 뜨고 사무실에서 근무 지시를 듣는다
    // - 일시정지: Esc. 근무 시계가 멈추고 통화 중이면 상대가 잠깐 기다린다
    // - 저장은 하루가 끝날 때만(DayCycle). 근무 중에는 저장하지 않는다
    // 여기에는 부팅 순서, Esc 처리, 화면이 가려져 있는지, 자동 캡처용 창구만 있다. 화면 하나하나는 TitleMenu, OpeningSequence, PauseMenu, SettingsPanel 이다.
    public class FrontEnd : MonoBehaviour, IFrontEndState
    {
        public static FrontEnd I { get; private set; }
        // 자동 캡처가 읽는다. 게임 코드는 IFrontEndState 로 받는다
        public static bool Blocking => I != null && I.BlockingNow;

        bool BlockingNow => title.Open || opening.Running;
        bool IFrontEndState.Blocking => BlockingNow;
        bool IFrontEndState.OverlayPointer => BlockingNow || pauseMenu.Paused || settings.IsOpen || DevMenu.Visible;

        IWorkClock clock;
        IEndingTrigger endings;
        SettingsApplier applier;
        FrontCanvas canvas;
        TitleMenu title;
        OpeningSequence opening;
        PauseMenu pauseMenu;
        SettingsPanel settings;

        void Awake() => I = this;

        // 조립 지점이 붙인 직후에 부른다
        public void Init(IWorkClock clock, IGamePause pause, IEndingTrigger endings, ISceneReloader reloader, SettingsApplier applier, IAppLauncher launcher, System.Func<TitleScene> createTitleScene)
        {
            this.clock = clock;
            this.endings = endings;
            this.applier = applier;
            canvas = new FrontCanvas();
            settings = new SettingsPanel(canvas, applier, launcher, () => { if (pauseMenu.Paused) SetPaused(false); });
            opening = new OpeningSequence(canvas, Block);
            pauseMenu = new PauseMenu(canvas, pause, reloader, settings, Block, Quit);
            title = new TitleMenu(canvas, clock, reloader, settings, Block, () => StartCoroutine(opening.Run()), Quit, createTitleScene);
        }

        // 자동 캡처에서 타이틀·오프닝·일시정지도 찍을 때(-qaFrontEnd)
        public static bool QaFrontEnd => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-qaFrontEnd") >= 0;
        public void QaNewGame() => title.NewGame();
        public void QaTitleSelect(int i, bool activate = false) => title.Select(i, activate);

        IEnumerator Start()
        {
            applier.Apply();
            applier.ApplyLook();
            if (Application.isBatchMode && !QaFrontEnd) { DayRecord.Booted = true; DayRecord.OpeningShown = true; yield break; }
            yield return null;   // 데스크톱과 폰트가 먼저 만들어지게
            canvas.Build(transform);
            if (!DayRecord.Booted) title.Show();
            else if (!DayRecord.OpeningShown && DayRecord.Day == 1) StartCoroutine(opening.Run());
        }

        void Update()
        {
            title.Tick();
            var kb = Keyboard.current;
            if (kb == null || !canvas.Built || DevMenu.Visible) return;
            if (title.Open) title.Keys(kb);
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (settings.IsOpen) { settings.Close(); return; }
                if (title.Open || opening.Running || endings.Running) return;
                SetPaused(!pauseMenu.Paused);
            }
        }

        public void SetPaused(bool on) => pauseMenu.Set(on);

        // 타이틀, 오프닝, 일시정지가 떠 있는 동안 근무 시계를 멈춘다
        void Block(bool on)
        {
            if (clock != null) clock.Paused = on || pauseMenu.Paused;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
