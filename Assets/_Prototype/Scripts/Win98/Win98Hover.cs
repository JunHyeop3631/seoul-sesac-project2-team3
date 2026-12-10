using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Prototype
{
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
