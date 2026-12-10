using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Prototype
{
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
