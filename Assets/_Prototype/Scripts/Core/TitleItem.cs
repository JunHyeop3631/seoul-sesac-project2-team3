using System;
using UnityEngine;

namespace Game.Prototype
{
    // 타이틀 메뉴 한 줄: 마우스를 올리면 고르고, 누르면 실행
    public class TitleItem : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerClickHandler
    {
        public Action enter, click;
        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => enter?.Invoke();
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e) { if (e.button == UnityEngine.EventSystems.PointerEventData.InputButton.Left) click?.Invoke(); }
    }
}
