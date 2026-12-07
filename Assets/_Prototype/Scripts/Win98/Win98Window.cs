using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 창 하나: 제목 표시줄(끌기, 최소화, 닫기) + 본문. 닫힌 창도 오브젝트는 살아 있다(앱이 이벤트를 계속 받도록).
    public class Win98Window : MonoBehaviour, IPointerDownHandler
    {
        public ProtoApp App { get; private set; }
        public RectTransform Body { get; private set; }
        public RectTransform Rect => (RectTransform)transform;
        public bool IsOpen { get; private set; }
        public bool Minimized { get; private set; }
        public bool Visible => IsOpen && !Minimized;

        Win98Desktop desktop;
        CanvasGroup group;
        Image title;
        TextMeshProUGUI titleText;

        public event Action StateChanged;

        public static Win98Window Create(Win98Desktop desktop, RectTransform parent, ProtoApp app)
        {
            var size = app.DefaultSize;
            var pos = app.DefaultPosition;
            // 와이드 모니터에서는 800 기준 자리를 가로로 펼친다
            float wide = Win98Desktop.ScreenSize.x;
            if (wide > 800f) pos.x = Mathf.Min(Mathf.Round(pos.x * wide / 800f), wide - size.x - 4f);
            var root = Win98.Panel(parent, "Window_" + app.Id, Win98.Window);
            root.rectTransform.TL(pos.x, pos.y, size.x, size.y);
            var w = root.gameObject.AddComponent<Win98Window>();
            w.desktop = desktop;
            w.App = app;
            w.group = root.gameObject.AddComponent<CanvasGroup>();

            // 제목 표시줄
            w.title = Win98.Panel(root.transform, "TitleBar", Win98.TitleOn);
            w.title.rectTransform.TopBand(3, 18, 3, 3);
            w.title.gameObject.AddComponent<Win98DragHandle>().window = w;

            var icon = Win98.Panel(w.title.transform, "Icon", Win98Icons.Get(app.IconKey));
            icon.rectTransform.TL(2, 1, 16, 16);
            icon.raycastTarget = false;

            w.titleText = Win98.Label(w.title.transform, app.Title, Win98.Size, Color.white, true, TextAlignmentOptions.Left);
            w.titleText.rectTransform.Fill(21, 0, 40, 0);

            var close = TitleButton(w.title.transform, "close", 2, () => w.Close());
            var min = TitleButton(w.title.transform, "min", 20, () => w.Minimize());

            var body = Win98.Rect(root.transform, "Body").Fill(4, 24, 4, 4);
            w.Body = body;

            app.Window = w;
            app.Build(body);
            w.SetShown(false);
            return w;
        }

        static Button TitleButton(Transform parent, string icon, float right, Action onClick)
        {
            var img = Win98.Panel(parent, "Btn_" + icon, Win98.Raised);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1, 0.5f);
            rt.pivot = new Vector2(1, 0.5f);
            rt.sizeDelta = new Vector2(16, 14);
            rt.anchoredPosition = new Vector2(-right, 0);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState { pressedSprite = Win98.Pressed };
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            b.onClick.AddListener(() => { ProtoSfx.Click(); onClick(); });
            var g = Win98.Panel(img.transform, "Glyph", Win98Icons.Get(icon));
            g.raycastTarget = false;
            var grt = g.rectTransform;
            grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 0.5f);
            grt.sizeDelta = new Vector2(8, 7);
            grt.anchoredPosition = new Vector2(0, 0);
            return b;
        }

        void SetShown(bool shown)
        {
            group.alpha = shown ? 1f : 0f;
            group.interactable = shown;
            group.blocksRaycasts = shown;
        }

        public void Open()
        {
            bool was = IsOpen;
            IsOpen = true;
            Minimized = false;
            SetShown(true);
            Focus();
            if (!was) { App.OnOpened(); ProtoSfx.Play("window_open", 0.4f); }
            StateChanged?.Invoke();
        }

        public void Close()
        {
            if (IsOpen) ProtoSfx.Play("window_close", 0.4f);
            IsOpen = false;
            Minimized = false;
            SetShown(false);
            App.OnClosed();
            desktop.FocusTop();
            StateChanged?.Invoke();
        }

        public void Minimize()
        {
            Minimized = true;
            SetShown(false);
            desktop.FocusTop();
            StateChanged?.Invoke();
        }

        public void Focus()
        {
            transform.SetSiblingIndex(desktop.TopWindowIndex);
            desktop.SetFocused(this);
        }

        public void SetActiveLook(bool active)
        {
            title.sprite = active ? Win98.TitleOn : Win98.TitleOff;
            titleText.color = active ? Color.white : Win98.Light;
        }

        public void SetTitle(string text) => titleText.text = text;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (desktop.Focused != this) Focus();
        }

        public void ClampToDesktop()
        {
            var parent = (RectTransform)Rect.parent;
            var ps = parent.rect.size;
            var p = Rect.anchoredPosition;
            var s = Rect.sizeDelta;
            p.x = Mathf.Clamp(p.x, -s.x + 60, ps.x - 60);
            p.y = Mathf.Clamp(p.y, -ps.y + 22, 0);
            Rect.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
        }
    }

    public class Win98DragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IPointerDownHandler
    {
        public Win98Window window;
        Vector2 grab;

        public void OnPointerDown(PointerEventData e) => window.Focus();

        public void OnBeginDrag(PointerEventData e)
        {
            var parent = (RectTransform)window.Rect.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, e.pressEventCamera, out var local);
            grab = window.Rect.anchoredPosition - LocalToAnchored(parent, local);
        }

        public void OnDrag(PointerEventData e)
        {
            var parent = (RectTransform)window.Rect.parent;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, e.pressEventCamera, out var local)) return;
            window.Rect.anchoredPosition = LocalToAnchored(parent, local) + grab;
            window.ClampToDesktop();
        }

        // 창의 앵커가 부모의 왼쪽 위이므로 로컬 좌표를 그 기준으로 바꾼다.
        static Vector2 LocalToAnchored(RectTransform parent, Vector2 local)
        {
            var r = parent.rect;
            return new Vector2(local.x - r.xMin, local.y - r.yMax);
        }
    }
}
