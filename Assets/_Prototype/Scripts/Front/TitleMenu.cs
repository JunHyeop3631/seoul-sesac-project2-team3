using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.Prototype
{
    // 타이틀: 불 꺼진 사무실에서 모니터만 빛나는 장면(픽셀 카메라) 위에
    // 왼쪽 위 로고(Scam to Scam), Neo둥근모 메뉴 네 줄(새로 시작, 이어하기, 설정, 게임 종료)과 도트 화살표.
    // 위치는 1920x1080 시안 기준 픽셀값을 캔버스(1280x720) 단위로 옮긴 것(× 2/3).
    public class TitleMenu
    {
        readonly FrontCanvas canvas;
        readonly IWorkClock clock;
        readonly ISceneReloader reloader;
        readonly SettingsPanel settings;
        readonly Action<bool> block;      // 타이틀이 떠 있는 동안 근무 시계를 멈춘다
        readonly Action startOpening;
        readonly Action quit;
        readonly Func<TitleScene> createScene;
        GameObject title;

        public TitleMenu(FrontCanvas canvas, IWorkClock clock, ISceneReloader reloader, SettingsPanel settings, Action<bool> block, Action startOpening, Action quit, Func<TitleScene> createScene)
        {
            this.canvas = canvas;
            this.clock = clock;
            this.reloader = reloader;
            this.settings = settings;
            this.block = block;
            this.startOpening = startOpening;
            this.quit = quit;
            this.createScene = createScene;
        }

        public bool Open { get; private set; }

        // 타이틀 장면이 어둠에서 밝아진다
        public void Tick()
        {
            if (titleView != null && titleTime < 1.8f)
            {
                titleTime += Time.unscaledDeltaTime;
                float v = Mathf.SmoothStep(0f, 1f, titleTime / 1.8f);
                titleView.color = new Color(v, v, v, 1f);
                if (logo != null) logo.color = new Color(1f, 1f, 1f, v);
            }
        }

        // i 번째 줄을 고른다. activate 면 실행까지(자동 캡처용)
        public void Select(int i, bool activate = false)
        {
            if (i < 0 || i >= items.Count) return;
            selected = i;
            RefreshItems();
            if (activate) Activate(i);
        }

        TitleScene titleScene;
        RawImage titleView, logo;
        float titleTime;
        int selected;
        struct Item { public TextMeshProUGUI label; public RawImage arrow; public string text; public Action act; public bool enabled; }
        readonly List<Item> items = new List<Item>();

        static readonly Color ItemOn = new Color(0.96f, 0.97f, 0.92f);
        static readonly Color ItemOff = new Color(0.52f, 0.58f, 0.64f);
        static readonly Color ItemDead = new Color(0.26f, 0.28f, 0.31f);
        const float ItemSize = 28f, ItemStep = 160f / 3f;          // 1080p에서 글자 42px, 줄 간격 80px
        const float TextIndent = 76f / 3f;                          // 화살표 → 글자 간격(1080p 38px)

        public void Show()
        {
            Open = true;
            block(true);
            title = new GameObject("Title", typeof(RectTransform));
            title.transform.SetParent(canvas.Root, false);
            ((RectTransform)title.transform).Fill();
            FrontCanvas.Black(title.transform, 1f);
            ProtoSfx.Play("crt_power_on", 0.8f);
            titleTime = 0f;

            titleScene = createScene();
            if (titleScene != null)
            {
                var view = new GameObject("PixelView", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
                view.transform.SetParent(title.transform, false);
                var vr = (RectTransform)view.transform;
                vr.anchorMin = vr.anchorMax = vr.pivot = new Vector2(0.5f, 0.5f);
                titleView = view.GetComponent<RawImage>();
                titleView.texture = titleScene.Texture;
                titleView.color = Color.black;
                titleView.raycastTarget = false;
                var fit = view.GetComponent<AspectRatioFitter>();
                fit.aspectRatio = TitleScene.Width / (float)TitleScene.Height;
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            }

            // 메뉴 뒤 왼쪽을 살짝 어둡게
            var shade = new GameObject("Shade", typeof(RectTransform), typeof(RawImage));
            shade.transform.SetParent(title.transform, false);
            var shr = (RectTransform)shade.transform;
            shr.anchorMin = Vector2.zero;
            shr.anchorMax = new Vector2(0f, 1f);
            shr.pivot = Vector2.zero;
            shr.sizeDelta = new Vector2(620, 0);
            var shi = shade.GetComponent<RawImage>();
            shi.texture = ShadeTexture();
            shi.raycastTarget = false;

            // 로고: 시안 1920 기준 (220, 219), 528x221
            var tex = Resources.Load<Texture2D>("Proto/UI/TitleLogo");
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                var lg = new GameObject("Logo", typeof(RectTransform), typeof(RawImage));
                lg.transform.SetParent(title.transform, false);
                var lr = (RectTransform)lg.transform;
                lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(0f, 1f);
                lr.anchoredPosition = new Vector2(220f, -219f) * (2f / 3f);
                lr.sizeDelta = new Vector2(tex.width, tex.height) * (2f / 3f);
                logo = lg.GetComponent<RawImage>();
                logo.texture = tex;
                logo.color = new Color(1f, 1f, 1f, 0f);
                logo.raycastTarget = false;
            }

            // 메뉴: 첫 줄 글자 중심 1080p 기준 y 600
            var menu = Win98.Rect(title.transform, "Menu");
            menu.anchorMin = menu.anchorMax = menu.pivot = new Vector2(0f, 1f);
            menu.anchoredPosition = new Vector2(222f * (2f / 3f), -600f * (2f / 3f) + ItemStep * 0.5f);
            menu.sizeDelta = new Vector2(420, ItemStep * 4);
            items.Clear();
            AddItem(menu, "새로 시작", NewGame, true);
            AddItem(menu, SaveFile.HasSave ? $"이어하기 <size=60%><color=#7F8A94>{SavedDayText()}</color></size>" : "이어하기", Continue, SaveFile.HasSave);
            AddItem(menu, "설정", settings.Open, true);
            AddItem(menu, "게임 종료", quit, true);
            selected = 0;
            RefreshItems();

            var note = Win98.Label(title.transform, "이 게임은 보이스피싱 수법과 피해를 다루는 허구의 이야기입니다.", 13, new Color(0.36f, 0.39f, 0.43f), false, TextAlignmentOptions.Right);
            note.rectTransform.BottomBand(18, 20, 0, 28);
        }

        void AddItem(RectTransform menu, string text, Action act, bool enabled)
        {
            int index = items.Count;
            var l = Win98.Label(menu, text, ItemSize, ItemOff, false, TextAlignmentOptions.Left);
            UsePixelFont(l);
            var r = l.rectTransform;
            r.anchorMin = new Vector2(0f, 1f);
            r.anchorMax = new Vector2(1f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(TextIndent, -index * ItemStep);
            r.sizeDelta = new Vector2(-TextIndent, ItemStep);
            l.raycastTarget = true;
            var hit = l.gameObject.AddComponent<TitleItem>();
            hit.enter = () => { if (enabled && selected != index) { selected = index; ProtoSfx.Play("click", 0.25f); RefreshItems(); } };
            hit.click = () => Activate(index);

            // 도트 화살표(시안 21x31px)
            var ag = new GameObject("Arrow", typeof(RectTransform), typeof(RawImage));
            ag.transform.SetParent(menu, false);
            var ar = (RectTransform)ag.transform;
            ar.anchorMin = ar.anchorMax = new Vector2(0f, 1f);
            ar.pivot = new Vector2(0f, 0.5f);
            ar.anchoredPosition = new Vector2(0f, -index * ItemStep - ItemStep * 0.5f);
            ar.sizeDelta = new Vector2(ArrowW, ArrowH) * ArrowPx * (2f / 3f);
            var arrow = ag.GetComponent<RawImage>();
            arrow.texture = ArrowTexture();
            arrow.color = ItemOn;
            arrow.raycastTarget = false;

            items.Add(new Item { label = l, arrow = arrow, text = text, act = act, enabled = enabled });
        }

        void RefreshItems()
        {
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                bool on = i == selected && it.enabled;
                it.label.text = it.text;
                it.label.color = !it.enabled ? ItemDead : on ? ItemOn : ItemOff;
                if (it.arrow) it.arrow.enabled = on;
            }
        }

        // Neo둥근모(에디터 메뉴로 만든 TMP 글꼴). 없으면 기본 글꼴 그대로
        static TMP_FontAsset pixelFont;
        static bool pixelFontTried;
        static void UsePixelFont(TextMeshProUGUI t)
        {
            if (!pixelFontTried) { pixelFontTried = true; pixelFont = Resources.Load<TMP_FontAsset>("Proto/Fonts/neodgm Pixel"); }
            if (pixelFont != null) t.font = pixelFont;
        }

        // 오른쪽을 가리키는 도트 삼각형: 6x11칸, 한 칸 = 1080p에서 3.5px
        const int ArrowW = 6, ArrowH = 11;
        const float ArrowPx = 3.5f;
        static Texture2D arrowTex;
        static Texture2D ArrowTexture()
        {
            if (arrowTex) return arrowTex;
            arrowTex = new Texture2D(ArrowW, ArrowH, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point, name = "TitleArrow" };
            for (int y = 0; y < ArrowH; y++)
            {
                int w = ArrowW - Mathf.Abs(y - ArrowH / 2);   // 1,2,3,4,5,6,5,4,3,2,1
                for (int x = 0; x < ArrowW; x++) arrowTex.SetPixel(x, y, x < w ? Color.white : Color.clear);
            }
            arrowTex.Apply();
            return arrowTex;
        }

        void Activate(int i)
        {
            if (!Open || settings.IsOpen || i < 0 || i >= items.Count) return;
            var it = items[i];
            if (!it.enabled) return;
            ProtoSfx.Click();
            it.act();
        }

        // 위아래로 고르고 Enter, Space 로 실행한다
        public void Keys(Keyboard kb)
        {
            if (settings.IsOpen) return;
            int dir = kb.downArrowKey.wasPressedThisFrame ? 1 : kb.upArrowKey.wasPressedThisFrame ? -1 : 0;
            if (dir != 0)
            {
                int n = items.Count;
                for (int k = 1; k <= n; k++)
                {
                    int j = ((selected + dir * k) % n + n) % n;
                    if (items[j].enabled) { selected = j; break; }
                }
                ProtoSfx.Play("click", 0.25f);
                RefreshItems();
            }
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) Activate(selected);
        }

        static Texture2D shadeTex;
        static Texture2D ShadeTexture()
        {
            if (shadeTex) return shadeTex;
            shadeTex = new Texture2D(128, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "TitleShade" };
            for (int x = 0; x < 128; x++)
            {
                float t = x / 127f;
                shadeTex.SetPixel(x, 0, new Color(0f, 0f, 0f, 0.72f * (1f - t * t * (3f - 2f * t))));
            }
            shadeTex.Apply();
            return shadeTex;
        }

        static string SavedDayText()
        {
            string day = SaveFile.PeekDay();
            return day != null ? day + "일차 아침" : "저장됨";
        }

        public void NewGame()
        {
            SaveFile.DeleteSave();
            bool fresh = DayRecord.Day == 1 && clock != null && clock.Minutes <= clock.StartMinutes + 1f;
            DayRecord.Reset();
            Watch.Entries.Clear();
            DayRecord.Booted = true;
            DayRecord.OpeningShown = false;
            CloseTitle();
            if (!fresh) { reloader.Reload(); return; }
            startOpening();
        }

        void Continue()
        {
            if (!SaveFile.Load()) return;
            DayRecord.Booted = true;
            DayRecord.OpeningShown = true;
            CloseTitle();
            reloader.Reload();
        }

        void CloseTitle()
        {
            Open = false;
            if (titleScene != null) { titleScene.Restore(); titleScene = null; }
            titleView = null;
            logo = null;
            items.Clear();
            if (title) Object.Destroy(title);
            block(false);
        }
    }
}
