using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 모니터 화면 전체: 바탕화면 아이콘, 창 관리, 작업 표시줄, 시작 메뉴, 알림 풍선, 커서.
    // 1600x1200 렌더 텍스처에 2배 크기로(UI 좌표는 800x600) 그려지는 Screen Space - Camera 캔버스에 붙는다.
    [RequireComponent(typeof(Canvas))]
    public class Win98Desktop : MonoBehaviour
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
        readonly Dictionary<ProtoApp, (Button button, Image image, TextMeshProUGUI label)> taskButtons = new Dictionary<ProtoApp, (Button, Image, TextMeshProUGUI)>();
        readonly List<(Image bg, TextMeshProUGUI label)> icons = new List<(Image, TextMeshProUGUI)>();
        readonly List<GameObject> iconCells = new List<GameObject>();

        RectTransform desktopArea, windowsLayer, taskList, overlay;
        TextMeshProUGUI clock;
        RectTransform startMenu;
        Image startButtonImage;
        RectTransform balloon;
        TextMeshProUGUI balloonTitle, balloonText;
        float balloonTimer;
        Image cursor;
        float blink;
        bool built;

        public event Action<ProtoApp> AppOpened;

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
            if (MonitorUpgrade.Due) MonitorUpgrade.Apply();
            foreach (var id in openAtStart) Open(id);
            if (MonitorUpgrade.Applied && DayRecord.Day == MonitorUpgrade.FromDay)
                Invoke(nameof(AnnounceMonitor), 4f);
        }

        void AnnounceMonitor() => ShowBalloon("새 모니터", "실장님: 일 늘었으니까 넓은 모니터로 바꿔 놨다. 창 넓게 써.", 7f);

        // 화면 크기(UI 좌표). 1일차 800x600, 와이드 모니터 1067x600
        public static Vector2 ScreenSize => MonitorUpgrade.Applied ? new Vector2(MonitorUpgrade.Width / 2f, MonitorUpgrade.Height / 2f) : new Vector2(800, 600);

        void OnDestroy()
        {
            Campaign.Unlocked -= RefreshIcons;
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
            wall.gameObject.AddComponent<Win98ClickCatcher>().onDown = () => { CloseStartMenu(); SelectIcon(-1); };

            desktopArea = Win98.Rect(Root, "DesktopArea").Fill(0, 0, 0, TaskbarHeight);
            windowsLayer = Win98.Rect(Root, "Windows").Fill(0, 0, 0, TaskbarHeight);

            RegisterApps();
            BuildIcons();
            Campaign.Unlocked += RefreshIcons;
            foreach (var a in apps)
            {
                a.Desktop = this;
                Win98Window.Create(this, windowsLayer, a);
                a.Window.StateChanged += RefreshTaskbar;
            }
            BuildTaskbar();
            BuildStartMenu();
            BuildBalloon();

            overlay = Win98.Rect(Root, "Overlay").Fill();
            cursor = Win98.Panel(overlay, "Cursor", Win98Icons.Cursor(false));
            cursor.raycastTarget = false;
            var crt = cursor.rectTransform;
            crt.anchorMin = crt.anchorMax = Vector2.zero;
            crt.pivot = new Vector2(0, 1);
            crt.sizeDelta = new Vector2(12, 19);
            cursor.enabled = false;
        }

        void RegisterApps()
        {
            Add(new ListApp());
            Add(new BrowserApp());
            Add(new NotepadApp());
            Add(new PhoneApp());
            Add(new ScriptApp());
            Add(new TransferApp());
            Add(new MessengerApp());
            Add(new MicApp());
            // 서브 기획 앱(날짜에 따라 열림, 서브 4장)
            Add(new AccountApp());
            Add(new VoiceChangerApp());
            Add(new StatsApp());
            Add(new ChatApp());
            Add(new SmsApp());
            Add(new DeepVoiceApp());
            Add(new DocGenApp());
            Add(new TrashApp());
            Add(new MailApp());
            Add(new NewsApp());
            Add(new PhotoApp());
            Add(new MineApp());
            Add(new EvidenceApp());
            Add(new WatchLogApp());
            Add(new DayEndApp());
            Add(new LeaveApp());
            Add(new ShopApp());
            Add(new ChoiceApp());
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

        // ---------- 바탕화면 아이콘 ----------

        // 날짜가 지나 새 앱이 열리거나(감시 로그) 하면 아이콘과 시작 메뉴를 다시 그린다
        public void RefreshIcons()
        {
            foreach (var c in iconCells) if (c) Destroy(c);
            iconCells.Clear();
            icons.Clear();
            BuildIcons();
            if (startMenu != null)
            {
                bool open = startMenu.gameObject.activeSelf;
                Destroy(startMenu.gameObject);
                BuildStartMenu();
                if (open) ToggleStartMenu();
            }
            if (overlay) overlay.SetAsLastSibling();
        }

        void BuildIcons()
        {
            const float rowH = 64f, colW = 76f;
            int perCol = Mathf.Max(1, Mathf.FloorToInt((ScreenSize.y - TaskbarHeight - 8f) / rowH));
            int index = 0;
            foreach (var a in apps)
            {
                if (!a.Listed || !a.Unlocked) continue;
                int i = index++;
                var app = a;
                float x = 6 + (i / perCol) * colW, y = 8 + (i % perCol) * rowH;
                var cell = Win98.Rect(desktopArea, "Icon_" + a.Id).TL(x, y, 72, 62);
                iconCells.Add(cell.gameObject);
                var hit = cell.gameObject.AddComponent<Image>();
                hit.color = new Color(0, 0, 0, 0);
                var pic = Win98.Panel(cell, "Pic", Win98Icons.Get(a.IconKey));
                pic.raycastTarget = false;
                var prt = pic.rectTransform;
                prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 1);
                prt.pivot = new Vector2(0.5f, 1);
                prt.sizeDelta = new Vector2(32, 32);
                prt.anchoredPosition = new Vector2(0, -2);

                var labelBg = Win98.Panel(cell, "LabelBg", Win98.White, new Color(0, 0, 0, 0));
                labelBg.raycastTarget = false;
                labelBg.rectTransform.TL(2, 37, 68, 16);
                var label = Win98.Label(labelBg.transform, a.Title, Win98.Size, Color.white, false, TextAlignmentOptions.Center);
                label.rectTransform.Fill();

                var click = cell.gameObject.AddComponent<Win98ClickCatcher>();
                click.onDown = () => { CloseStartMenu(); SelectIcon(i); };
                click.onDouble = () => { SelectIcon(-1); Open(app.Id); };
                icons.Add((labelBg, label));
            }
        }

        void SelectIcon(int index)
        {
            for (int i = 0; i < icons.Count; i++)
            {
                bool on = i == index;
                icons[i].bg.color = on ? Win98.Selection : new Color(0, 0, 0, 0);
            }
        }

        // ---------- 작업 표시줄 ----------

        void BuildTaskbar()
        {
            var bar = Win98.Panel(Root, "Taskbar", Win98.Raised);
            bar.rectTransform.BottomBand(0, TaskbarHeight, -2, -2);

            var start = Win98.Panel(bar.transform, "Start", Win98.Raised);
            start.rectTransform.TL(4, 4, 58, 21);
            startButtonImage = start;
            var sb = start.gameObject.AddComponent<Button>();
            sb.targetGraphic = start;
            sb.transition = Selectable.Transition.None;
            var nav = sb.navigation; nav.mode = Navigation.Mode.None; sb.navigation = nav;
            sb.onClick.AddListener(() => { ProtoSfx.Click(); ToggleStartMenu(); });
            var logo = Win98.Panel(start.transform, "Logo", Win98Icons.Get("start"));
            logo.raycastTarget = false;
            logo.rectTransform.TL(3, 2, 16, 16);
            var st = Win98.Label(start.transform, "시작", Win98.Size, Win98.Ink, true, TextAlignmentOptions.Left);
            st.rectTransform.Fill(22, 0, 2, 0);

            taskList = Win98.Rect(bar.transform, "Tasks");
            taskList.anchorMin = new Vector2(0, 0);
            taskList.anchorMax = new Vector2(1, 1);
            taskList.offsetMin = new Vector2(68, 4);
            taskList.offsetMax = new Vector2(-96, -3);
            var hl = taskList.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 3;
            hl.childControlWidth = true;
            hl.childControlHeight = true;
            hl.childForceExpandWidth = false;
            hl.childForceExpandHeight = true;

            foreach (var a in apps)
            {
                var app = a;
                var img = Win98.Panel(taskList, "Task_" + a.Id, Win98.Raised);
                img.Layout(-1, -1, 112);
                var b = img.gameObject.AddComponent<Button>();
                b.targetGraphic = img;
                b.transition = Selectable.Transition.None;
                var n = b.navigation; n.mode = Navigation.Mode.None; b.navigation = n;
                b.onClick.AddListener(() => { ProtoSfx.Click(); OnTaskClicked(app); });
                var ic = Win98.Panel(img.transform, "Icon", Win98Icons.Get(a.IconKey));
                ic.raycastTarget = false;
                ic.rectTransform.TL(4, 2, 16, 16);
                var t = Win98.Label(img.transform, a.Title, Win98.Size, Win98.Ink, false, TextAlignmentOptions.Left);
                t.rectTransform.Fill(23, 0, 3, 0);
                t.overflowMode = TextOverflowModes.Ellipsis;
                img.gameObject.SetActive(false);
                taskButtons[a] = (b, img, t);
            }

            var tray = Win98.Panel(bar.transform, "Tray", Win98.Thin);
            var trt = tray.rectTransform;
            trt.anchorMin = new Vector2(1, 0); trt.anchorMax = new Vector2(1, 1); trt.pivot = new Vector2(1, 0.5f);
            trt.offsetMin = new Vector2(-92, 4); trt.offsetMax = new Vector2(-4, -3);
            var trayIcon = Win98.Panel(tray.transform, "Messenger", Win98Icons.Get("messenger"));
            trayIcon.rectTransform.TL(4, 2, 16, 16);
            trayIcon.gameObject.AddComponent<Win98ClickCatcher>().onDouble = () => Open("messenger");
            clock = Win98.Label(tray.transform, "", Win98.Size, Win98.Ink, false, TextAlignmentOptions.Right);
            clock.rectTransform.Fill(22, 0, 6, 0);
        }

        void OnTaskClicked(ProtoApp a)
        {
            var w = a.Window;
            if (w.Visible && Focused == w) w.Minimize();
            else Open(a.Id);
        }

        void RefreshTaskbar()
        {
            foreach (var kv in taskButtons)
            {
                var w = kv.Key.Window;
                kv.Value.image.gameObject.SetActive(w.IsOpen);
                kv.Value.image.sprite = w.Visible && Focused == w ? Win98.Pressed : Win98.Raised;
                kv.Value.label.fontStyle = w.Visible && Focused == w ? FontStyles.Bold : FontStyles.Normal;
            }
        }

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

        // ---------- 시작 메뉴 ----------

        void BuildStartMenu()
        {
            var menu = Win98.Panel(Root, "StartMenu", Win98.Window);
            startMenu = menu.rectTransform;
            startMenu.anchorMin = startMenu.anchorMax = Vector2.zero;
            startMenu.pivot = Vector2.zero;
            float itemH = 22f;
            float h = apps.FindAll(x => x.Listed && x.Unlocked).Count * itemH + 8;
            startMenu.sizeDelta = new Vector2(176, h);
            startMenu.anchoredPosition = new Vector2(2, TaskbarHeight - 2);

            var band = Win98.Panel(startMenu, "Band", Win98.White, Win98.Shadow);
            band.raycastTarget = false;
            var brt = band.rectTransform;
            brt.anchorMin = new Vector2(0, 0); brt.anchorMax = new Vector2(0, 1); brt.pivot = new Vector2(0, 0.5f);
            brt.offsetMin = new Vector2(3, 3); brt.offsetMax = new Vector2(23, -3);
            var bandText = Win98.Label(band.transform, "<b>업무용</b> PC", 14, Win98.Light, false, TextAlignmentOptions.Left);
            var btr = bandText.rectTransform;
            btr.anchorMin = btr.anchorMax = new Vector2(0.5f, 0);
            btr.pivot = new Vector2(0, 0.5f);
            btr.sizeDelta = new Vector2(h - 10, 20);
            btr.localEulerAngles = new Vector3(0, 0, 90);
            btr.anchoredPosition = new Vector2(0, 6);

            float y = 4;
            foreach (var a in apps)
            {
                if (!a.Listed || !a.Unlocked) continue;
                var app = a;
                var item = Win98.Panel(startMenu, "Item_" + a.Id, Win98.White, new Color(0, 0, 0, 0));
                item.rectTransform.TL(26, y, 146, itemH - 2);
                var ic = Win98.Panel(item.transform, "Icon", Win98Icons.Get(a.IconKey));
                ic.raycastTarget = false;
                ic.rectTransform.TL(4, (itemH - 2 - 16) / 2, 16, 16);
                var t = Win98.Label(item.transform, a.Title, Win98.Size, Win98.Ink, false, TextAlignmentOptions.Left);
                t.rectTransform.Fill(28, 0, 4, 0);
                var hover = item.gameObject.AddComponent<Win98Hover>();
                hover.background = item;
                hover.label = t;
                item.gameObject.AddComponent<Win98ClickCatcher>().onClick = () => { ProtoSfx.Click(); Open(app.Id); };
                y += itemH;
            }
            startMenu.gameObject.SetActive(false);
        }

        void ToggleStartMenu()
        {
            bool on = !startMenu.gameObject.activeSelf;
            startMenu.gameObject.SetActive(on);
            startMenu.SetAsLastSibling();
            if (overlay) overlay.SetAsLastSibling();
            startButtonImage.sprite = on ? Win98.Pressed : Win98.Raised;
        }

        void CloseStartMenu()
        {
            if (startMenu == null || !startMenu.gameObject.activeSelf) return;
            startMenu.gameObject.SetActive(false);
            startButtonImage.sprite = Win98.Raised;
        }

        // ---------- 알림 풍선 ----------

        void BuildBalloon()
        {
            var b = Win98.Panel(Root, "Balloon", Win98.Field, Win98.InfoYellow);
            balloon = b.rectTransform;
            balloon.anchorMin = balloon.anchorMax = new Vector2(1, 0);
            balloon.pivot = new Vector2(1, 0);
            balloon.sizeDelta = new Vector2(260, 58);
            balloon.anchoredPosition = new Vector2(-8, TaskbarHeight + 4);
            balloonTitle = Win98.Label(balloon, "", Win98.Size, Win98.Ink, true);
            balloonTitle.rectTransform.TopBand(6, 16, 8, 8);
            balloonText = Win98.Label(balloon, "", Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            balloonText.rectTransform.Fill(8, 24, 8, 4);
            balloonText.overflowMode = TextOverflowModes.Ellipsis;
            b.gameObject.AddComponent<Win98ClickCatcher>().onClick = () => { balloonTimer = 0; balloon.gameObject.SetActive(false); Open("messenger"); };
            balloon.gameObject.SetActive(false);
        }

        public void ShowBalloon(string title, string text, float seconds = 5f)
        {
            balloonTitle.text = title;
            balloonText.text = text;
            balloon.gameObject.SetActive(true);
            balloon.SetAsLastSibling();
            if (overlay) overlay.SetAsLastSibling();
            balloonTimer = seconds;
        }

        // ---------- 커서 ----------

        public void SetCursor(Vector2 pixel, bool visible, bool busy)
        {
            if (cursor == null) return;
            cursor.enabled = visible;
            if (!visible) return;
            cursor.sprite = Win98Icons.Cursor(busy);
            cursor.rectTransform.sizeDelta = busy ? new Vector2(12, 16) : new Vector2(12, 19);
            cursor.rectTransform.anchoredPosition = new Vector2(Mathf.Round(pixel.x), Mathf.Round(pixel.y));
        }

        void Update()
        {
            if (ProtoGame.I != null && clock != null) clock.text = ProtoGame.I.ClockText;

            blink += Time.unscaledDeltaTime;
            bool on = Mathf.Repeat(blink, 1f) < 0.5f;
            foreach (var kv in taskButtons)
            {
                var a = kv.Key;
                a.Tick();
                if (a.Attention)
                {
                    kv.Value.image.gameObject.SetActive(true);
                    kv.Value.image.color = on ? Win98.Hex(0x9090FF) : Color.white;
                }
                else kv.Value.image.color = Color.white;
            }

            if (balloonTimer > 0f)
            {
                balloonTimer -= Time.unscaledDeltaTime;
                if (balloonTimer <= 0f) balloon.gameObject.SetActive(false);
            }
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

    // 클릭, 더블클릭, 누름을 받는 작은 부품
    public class Win98ClickCatcher : MonoBehaviour, IPointerClickHandler, IPointerDownHandler
    {
        public Action onClick, onDouble, onDown;

        public void OnPointerDown(PointerEventData e) => onDown?.Invoke();

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            if (e.clickCount >= 2 && onDouble != null) { ProtoSfx.Click(); onDouble(); }
            else onClick?.Invoke();
        }
    }

    // 메뉴 항목 위에 올리면 남색으로 칠한다
    public class Win98Hover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Image background;
        public TextMeshProUGUI label;

        public void OnPointerEnter(PointerEventData e)
        {
            background.color = Win98.Selection;
            if (label) label.color = Color.white;
        }

        public void OnPointerExit(PointerEventData e)
        {
            background.color = new Color(0, 0, 0, 0);
            if (label) label.color = Win98.Ink;
        }

        void OnDisable()
        {
            if (background) background.color = new Color(0, 0, 0, 0);
            if (label) label.color = Win98.Ink;
        }
    }
}
