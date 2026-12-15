using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Prototype
{
    // 모니터 화면 전체: 화면 조각을 겹치는 순서대로 만들고, 창을 열고 찾고, 초점을 관리한다.
    // 조각 하나하나는 DesktopIcons, Taskbar, StartMenu, BalloonTip, DesktopCursor 다.
    // 1600x1200 렌더 텍스처에 2배 크기로(UI 좌표는 800x600) 그려지는 Screen Space - Camera 캔버스에 붙는다.
    [RequireComponent(typeof(Canvas))]
    public class Win98Desktop : MonoBehaviour, IAppLauncher, IDesktopView, INotifier
    {
        public static Win98Desktop I { get; private set; }

        public TMP_FontAsset font;
        public TMP_FontAsset boldFont;
        public const float TaskbarHeight = 28f;
        public string[] openAtStart = { "list", "messenger" };

        public RectTransform Root { get; private set; }
        public IReadOnlyList<ProtoApp> Apps => apps;
        public Win98Window Focused { get; private set; }
        public int TopWindowIndex => windowsLayer.childCount - 1;

        readonly List<ProtoApp> apps = new List<ProtoApp>();
        readonly Dictionary<string, ProtoApp> byId = new Dictionary<string, ProtoApp>();

        RectTransform windowsLayer;
        DesktopIcons icons;
        Taskbar taskbar;
        StartMenu startMenu;
        BalloonTip balloon;
        DesktopCursor cursor;
        bool built;

        public event Action<ProtoApp> AppOpened;

        IAppSource appSource;
        IWorkClock workClock;
        IUnlocks unlocks;
        IMonitorSwap monitorSwap;

        // 조립 지점이 Awake 전에 부른다
        System.Action openDevMenu;

        public void Bind(IAppSource appSource, IWorkClock workClock, IUnlocks unlocks, IMonitorSwap monitorSwap, System.Action openDevMenu = null)
        {
            this.openDevMenu = openDevMenu;
            this.monitorSwap = monitorSwap;
            this.unlocks = unlocks;
            this.appSource = appSource;
            this.workClock = workClock;
        }

        void Awake()
        {
            I = this;
            if (font) Win98.Font = font;
            if (boldFont) Win98.Bold = boldFont;
            if (!Win98.Font) Win98.Font = Resources.Load<TMP_FontAsset>("Proto/Fonts/Galmuri11");
            if (!Win98.Bold) Win98.Bold = Resources.Load<TMP_FontAsset>("Proto/Fonts/Galmuri11-Bold");
            Build();
        }

        void Start()
        {
            // 2일차부터 16:9 와이드 모니터(앱이 늘어 화면이 좁다는 피드백)
            if (ScreenMode.Due) monitorSwap.Apply();
            foreach (var id in openAtStart) Open(id);
            if (ScreenMode.Applied && DayRecord.Day == ScreenMode.FromDay)
                Invoke(nameof(AnnounceMonitor), 4f);
        }

        void AnnounceMonitor() => ShowBalloon("새 모니터", "실장님: 일 늘었으니까 넓은 모니터로 바꿔 놨다. 창 넓게 써.", 7f);

        // 화면 크기(UI 좌표). 1일차 800x600, 와이드 모니터 1067x600
        public static Vector2 ScreenSize => ScreenMode.Applied ? new Vector2(ScreenMode.Width / 2f, ScreenMode.Height / 2f) : new Vector2(800, 600);

        void OnDestroy()
        {
            if (unlocks != null) unlocks.Unlocked -= RefreshIcons;
            foreach (var a in apps) a.Dispose();
            if (I == this) I = null;
        }

        void Build()
        {
            if (built) return;
            built = true;
            Root = (RectTransform)transform;

            var wall = Win98.Panel(Root, "Wallpaper", Win98.White, Win98.Wallpaper);
            wall.rectTransform.Fill();
            wall.gameObject.AddComponent<Win98ClickCatcher>().onDown = () => { CloseStartMenu(); icons.Select(-1); };

            var desktopArea = Win98.Rect(Root, "DesktopArea").Fill(0, 0, 0, TaskbarHeight);
            windowsLayer = Win98.Rect(Root, "Windows").Fill(0, 0, 0, TaskbarHeight);

            RegisterApps();
            cursor = new DesktopCursor(Root);
            taskbar = new Taskbar(Root, apps, () => startMenu.Toggle(), OnTaskClicked, id => Open(id));
            startMenu = new StartMenu(Root, apps, id => Open(id), taskbar.SetStartPressed, cursor, openDevMenu);
            balloon = new BalloonTip(Root, id => Open(id), cursor);
            icons = new DesktopIcons(desktopArea, apps, id => Open(id), CloseStartMenu);

            // 아래 순서가 화면에 겹치는 순서다: 아이콘, 창, 작업 표시줄, 시작 메뉴, 풍선, 커서
            icons.Build();
            unlocks.Unlocked += RefreshIcons;
            foreach (var a in apps)
            {
                a.Desktop = this;
                Win98Window.Create(this, windowsLayer, a);
                a.Window.StateChanged += RefreshTaskbar;
            }
            taskbar.Build();
            startMenu.Build();
            balloon.Build();
            cursor.Build();
        }

        void RegisterApps()
        {
            foreach (var a in appSource.CreateApps()) Add(a);
        }

        void Add(ProtoApp a)
        {
            apps.Add(a);
            byId[a.Id] = a;
        }

        public T Get<T>() where T : ProtoApp
        {
            foreach (var a in apps) if (a is T t) return t;
            return null;
        }

        public ProtoApp Find(string id) => byId.TryGetValue(id, out var a) ? a : null;

        public ProtoApp Open(string id)
        {
            if (!byId.TryGetValue(id, out var a)) return null;
            if (!a.Unlocked) return null;
            CloseStartMenu();
            Watch.Log($"'{a.Title}' 열기");
            a.Window.Open();
            a.Attention = false;
            AppOpened?.Invoke(a);
            return a;
        }

        public T Open<T>() where T : ProtoApp
        {
            var a = Get<T>();
            if (a != null) Open(a.Id);
            return a;
        }

        // 날짜가 지나 새 앱이 열리거나(감시 로그) 하면 아이콘과 시작 메뉴를 다시 그린다
        public void RefreshIcons()
        {
            icons.Rebuild();
            startMenu.Rebuild();
            cursor.Raise();
        }

        void CloseStartMenu() => startMenu.Close();

        void OnTaskClicked(ProtoApp a)
        {
            var w = a.Window;
            if (w.Visible && Focused == w) w.Minimize();
            else Open(a.Id);
        }

        void RefreshTaskbar() => taskbar.Refresh(Focused);

        public void SetFocused(Win98Window w)
        {
            Focused = w;
            foreach (var a in apps) a.Window.SetActiveLook(a.Window == w);
            if (w != null) w.App.Attention = false;
            RefreshTaskbar();
        }

        public void FocusTop()
        {
            for (int i = windowsLayer.childCount - 1; i >= 0; i--)
            {
                var w = windowsLayer.GetChild(i).GetComponent<Win98Window>();
                if (w != null && w.Visible) { SetFocused(w); return; }
            }
            SetFocused(null);
        }

        public void ShowBalloon(string title, string text, float seconds = 5f) => balloon.Show(title, text, seconds);

        public void SetCursor(Vector2 pixel, bool visible, bool busy) => cursor?.Set(pixel, visible, busy);

        void Update()
        {
            if (workClock != null) taskbar.SetClock(workClock.ClockText);

            taskbar.Tick();
            foreach (var a in apps)
            {
                a.Tick();
                taskbar.ShowAttention(a);
            }

            balloon.Tick();
        }

        // 지금 키보드 입력을 받는 칸이 있는지(시점 전환 키를 막기 위해)
        public static bool Typing
        {
            get
            {
                var es = EventSystem.current;
                if (es == null || es.currentSelectedGameObject == null) return false;
                var f = es.currentSelectedGameObject.GetComponent<TMP_InputField>();
                return f != null && f.isFocused;
            }
        }
    }
}
