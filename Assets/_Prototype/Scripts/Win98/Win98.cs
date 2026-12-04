using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 윈도우 98 스타일 UI 부품. 스프라이트는 코드로 만든다(베벨 9-slice).
    // 모니터 캔버스는 800x600 렌더 텍스처에 1:1 픽셀로 그려지므로 글자는 12px 기준.
    public static class Win98
    {
        public static readonly Color Face = Hex(0xC0C0C0);
        public static readonly Color Light = Hex(0xDFDFDF);
        public static readonly Color Shadow = Hex(0x808080);
        public static readonly Color Dark = Hex(0x0A0A0A);
        public static readonly Color Navy = Hex(0x000080);
        public static readonly Color NavyLight = Hex(0x1084D0);
        public static readonly Color Ink = Hex(0x000000);
        public static readonly Color Wallpaper = Hex(0x23474A);
        public static readonly Color Selection = Hex(0x000080);
        public static readonly Color InfoYellow = Hex(0xFFFFE1);

        public const float Size = 12f;

        public static TMP_FontAsset Font;
        public static TMP_FontAsset Bold;

        static Sprite raised, pressed, sunken, field, window, thin, titleOn, titleOff, white, scan, vignette;

        public static Color Hex(int rgb, float a = 1f) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

        public static Sprite Raised => raised ? raised : raised = Bevel(Color.white, Light, Dark, Shadow, Face);
        public static Sprite Pressed => pressed ? pressed : pressed = Bevel(Dark, Shadow, Color.white, Face, Face);
        public static Sprite Sunken => sunken ? sunken : sunken = Bevel(Shadow, Dark, Color.white, Light, Face);
        public static Sprite Field => field ? field : field = Bevel(Shadow, Dark, Color.white, Light, Color.white);
        public static Sprite Window => window ? window : window = Bevel(Light, Color.white, Dark, Shadow, Face);
        public static Sprite Thin => thin ? thin : thin = ThinBevel(Shadow, Color.white, Face);
        public static Sprite TitleOn => titleOn ? titleOn : titleOn = Gradient(Navy, NavyLight);
        public static Sprite TitleOff => titleOff ? titleOff : titleOff = Gradient(Shadow, Hex(0xB5B5B5));
        public static Sprite White => white ? white : white = Solid(Color.white);

        static Texture2D NewTex(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.hideFlags = HideFlags.DontSave;
            return t;
        }

        static Sprite Bevel(Color tlOuter, Color tlInner, Color brOuter, Color brInner, Color face)
        {
            const int n = 8;
            var t = NewTex(n, n);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int dl = x, dr = n - 1 - x, db = y, dt = n - 1 - y;
                Color c;
                if (dr == 0 || db == 0) c = brOuter;
                else if (dl == 0 || dt == 0) c = tlOuter;
                else if (dr == 1 || db == 1) c = brInner;
                else if (dl == 1 || dt == 1) c = tlInner;
                else c = face;
                t.SetPixel(x, y, c);
            }
            t.Apply();
            return Sprite.Create(t, new UnityEngine.Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(2, 2, 2, 2));
        }

        static Sprite ThinBevel(Color tl, Color br, Color face)
        {
            const int n = 4;
            var t = NewTex(n, n);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                t.SetPixel(x, y, (x == n - 1 || y == 0) ? br : (x == 0 || y == n - 1) ? tl : face);
            t.Apply();
            return Sprite.Create(t, new UnityEngine.Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(1, 1, 1, 1));
        }

        static Sprite Gradient(Color a, Color b)
        {
            var t = NewTex(64, 1);
            t.filterMode = FilterMode.Bilinear;
            for (int x = 0; x < 64; x++) t.SetPixel(x, 0, Color.Lerp(a, b, x / 63f));
            t.Apply();
            return Sprite.Create(t, new UnityEngine.Rect(0, 0, 64, 1), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite Solid(Color c)
        {
            var t = NewTex(4, 4);
            for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) t.SetPixel(x, y, c);
            t.Apply();
            return Sprite.Create(t, new UnityEngine.Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(1, 1, 1, 1));
        }

        // ---------- 레이아웃 도우미 ----------

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        // 부모의 왼쪽 위 기준 고정 위치
        public static RectTransform TL(this RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        // 부모를 채우되 여백(왼, 위, 오른, 아래)
        public static RectTransform Fill(this RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        // 위쪽에 붙는 가로 띠
        public static RectTransform TopBand(this RectTransform rt, float top, float height, float l = 0, float r = 0)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(l, -top - height);
            rt.offsetMax = new Vector2(-r, -top);
            return rt;
        }

        // 아래쪽에 붙는 가로 띠
        public static RectTransform BottomBand(this RectTransform rt, float bottom, float height, float l = 0, float r = 0)
        {
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.offsetMin = new Vector2(l, bottom);
            rt.offsetMax = new Vector2(-r, bottom + height);
            return rt;
        }

        public static Image Panel(Transform parent, string name, Sprite sprite, Color? color = null)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color ?? Color.white;
            img.raycastTarget = true;
            return img;
        }

        public static TextMeshProUGUI Label(Transform parent, string text, float size = Size, Color? color = null,
            bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, bool wrap = false)
        {
            var rt = Rect(parent, "Text");
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = bold && Bold != null ? Bold : Font;
            t.fontSize = size;
            t.color = color ?? Ink;
            t.alignment = align;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.richText = true;
            t.raycastTarget = false;
            t.extraPadding = false;
            t.text = text;
            return t;
        }

        public static Button Button(Transform parent, string text, Action onClick, float size = Size, bool bold = false)
        {
            var img = Panel(parent, "Button", Raised);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState { pressedSprite = Pressed, highlightedSprite = Raised, selectedSprite = Raised };
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            var label = Label(img.transform, text, size, Ink, bold, TextAlignmentOptions.Center);
            label.rectTransform.Fill(2, 2, 2, 2);
            if (onClick != null) b.onClick.AddListener(() => { ProtoSfx.Click(); onClick(); });
            return b;
        }

        public static TMP_InputField Input(Transform parent, string placeholder, bool multiline = false, float size = Size)
        {
            var bg = Panel(parent, "Input", Field);
            var area = Rect(bg.transform, "Text Area").Fill(4, 3, 4, 3);
            area.gameObject.AddComponent<RectMask2D>();
            var ph = Label(area, placeholder, size, Shadow, false, multiline ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Left, multiline);
            ph.rectTransform.Fill();
            var tx = Label(area, "", size, Ink, false, multiline ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Left, multiline);
            tx.rectTransform.Fill();
            var f = bg.gameObject.AddComponent<TMP_InputField>();
            f.textViewport = area;
            f.textComponent = tx;
            f.placeholder = ph;
            f.fontAsset = Font;
            f.pointSize = size;
            f.lineType = multiline ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
            f.caretColor = Ink;
            f.customCaretColor = true;
            f.caretWidth = 1;
            f.caretBlinkRate = 1.06f;
            f.selectionColor = new Color(0f, 0f, 0.5f, 0.45f);
            f.richText = false;
            var nav = f.navigation; nav.mode = Navigation.Mode.None; f.navigation = nav;
            var caret = bg.gameObject.AddComponent<Win98Caret>();
            caret.field = f;
            caret.color = Ink;
            return f;
        }

        public static RectTransform ScrollList(Transform parent, out ScrollRect scroll, Sprite background = null, float spacing = 2f, float padding = 4f)
        {
            var bg = Panel(parent, "List", background ? background : Field);
            var viewport = Rect(bg.transform, "Viewport").Fill(2, 2, 18, 2);
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(1, 1, 1, 0);
            var content = Rect(viewport, "Content");
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = spacing;
            vl.padding = new RectOffset((int)padding, (int)padding, (int)padding, (int)padding);
            vl.childControlHeight = true;
            vl.childControlWidth = true;
            vl.childForceExpandHeight = false;
            vl.childForceExpandWidth = true;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // 스크롤바 (Win98 모양)
            var track = Panel(bg.transform, "Scrollbar", Thin, Hex(0xDADADA));
            var trt = track.rectTransform;
            trt.anchorMin = new Vector2(1, 0); trt.anchorMax = new Vector2(1, 1); trt.pivot = new Vector2(1, 0.5f);
            trt.offsetMin = new Vector2(-18, 2); trt.offsetMax = new Vector2(-2, -2);
            var sb = track.gameObject.AddComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;
            var area = Rect(track.transform, "Sliding Area").Fill(0, 0, 0, 0);
            var handle = Panel(area, "Handle", Raised);
            handle.rectTransform.Fill();
            sb.handleRect = handle.rectTransform;
            sb.targetGraphic = handle;
            var nav = sb.navigation; nav.mode = Navigation.Mode.None; sb.navigation = nav;

            scroll = bg.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f;
            scroll.verticalScrollbar = sb;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            return content;
        }

        public static LayoutElement Layout(this Component c, float preferredHeight = -1, float minHeight = -1, float preferredWidth = -1)
        {
            if (!c.TryGetComponent<LayoutElement>(out var le)) le = c.gameObject.AddComponent<LayoutElement>();
            if (preferredHeight >= 0) le.preferredHeight = preferredHeight;
            if (minHeight >= 0) le.minHeight = minHeight;
            if (preferredWidth >= 0) le.preferredWidth = preferredWidth;
            return le;
        }

        // 값 0~1 게이지 (움푹 들어간 칸 + 채움)
        public static Image Gauge(Transform parent, Color fill, out RectTransform fillRect)
        {
            var bg = Panel(parent, "Gauge", Field);
            var f = Panel(bg.transform, "Fill", White, fill);
            f.raycastTarget = false;
            fillRect = f.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(0.5f, 1f);
            fillRect.offsetMin = new Vector2(2, 2);
            fillRect.offsetMax = new Vector2(-2, -2);
            return bg;
        }

        public static void SetGauge(RectTransform fill, float v01)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(v01), 1f);
            fill.offsetMax = new Vector2(v01 >= 0.99f ? -2 : 0, -2);
        }

        public static Image Separator(Transform parent)
        {
            var img = Panel(parent, "Separator", ThinLine());
            img.raycastTarget = false;
            img.Layout(2, 2);
            return img;
        }

        static Sprite line;
        static Sprite ThinLine()
        {
            if (line) return line;
            var t = NewTex(1, 2);
            t.SetPixel(0, 0, Color.white);
            t.SetPixel(0, 1, Shadow);
            t.Apply();
            return line = Sprite.Create(t, new UnityEngine.Rect(0, 0, 1, 2), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
