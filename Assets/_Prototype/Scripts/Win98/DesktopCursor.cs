using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 모니터 안의 마우스 커서. 항상 화면 맨 위 층(Overlay)에 그린다.
    public class DesktopCursor
    {
        readonly RectTransform root;
        RectTransform overlay;
        Image cursor;

        public DesktopCursor(RectTransform root)
        {
            this.root = root;
        }

        public void Build()
        {
            overlay = Win98.Rect(root, "Overlay").Fill();
            cursor = Win98.Panel(overlay, "Cursor", Win98Icons.Cursor(false));
            cursor.raycastTarget = false;
            var crt = cursor.rectTransform;
            crt.anchorMin = crt.anchorMax = Vector2.zero;
            crt.pivot = new Vector2(0, 1);
            crt.sizeDelta = new Vector2(12, 19);
            cursor.enabled = false;
        }

        // 다른 것이 앞으로 나온 뒤에 커서 층을 다시 맨 위로 올린다
        public void Raise()
        {
            if (overlay) overlay.SetAsLastSibling();
        }

        public void Set(Vector2 pixel, bool visible, bool busy)
        {
            if (cursor == null) return;
            cursor.enabled = visible;
            if (!visible) return;
            cursor.sprite = Win98Icons.Cursor(busy);
            cursor.rectTransform.sizeDelta = busy ? new Vector2(12, 16) : new Vector2(12, 19);
            cursor.rectTransform.anchoredPosition = new Vector2(Mathf.Round(pixel.x), Mathf.Round(pixel.y));
        }
    }
}
