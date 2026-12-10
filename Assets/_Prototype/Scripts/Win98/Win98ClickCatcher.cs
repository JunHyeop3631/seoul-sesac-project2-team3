using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Prototype
{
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
}
