using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 글자 입력칸의 커서. TMP 기본 커서는 1픽셀이라 모니터 화면을 거치면 거의 안 보여서 따로 그린다.
    public class Win98Caret : MonoBehaviour
    {
        public TMP_InputField field;
        public Color color = Color.black;
        public float width = 2f;

        Image bar;
        float blink;
        int lastPos = -1;
        string lastText;

        void Start()
        {
            if (field == null) field = GetComponent<TMP_InputField>();
            var tc = field.textComponent;
            var rt = Win98.Rect(tc.rectTransform, "Win98Caret");
            bar = rt.gameObject.AddComponent<Image>();
            bar.sprite = Win98.White;
            bar.raycastTarget = false;
            bar.enabled = false;
            // TMP 기본 커서는 숨긴다
            field.customCaretColor = true;
            field.caretColor = new Color(0, 0, 0, 0);
        }

        void LateUpdate()
        {
            if (bar == null) return;
            if (field == null || !field.isFocused || !field.interactable || !field.gameObject.activeInHierarchy)
            {
                bar.enabled = false;
                blink = 0f;
                return;
            }

            int pos = field.caretPosition;
            if (pos != lastPos || field.text != lastText) { blink = 0f; lastPos = pos; lastText = field.text; }
            blink += Time.unscaledDeltaTime;
            bar.enabled = (blink % 1.06f) < 0.6f;
            bar.color = color;

            var tc = field.textComponent;
            var r = tc.rectTransform.rect;
            var info = tc.textInfo;
            float size = tc.fontSize;
            float x, top, bottom;
            bool topAligned = (tc.alignment & (TextAlignmentOptions)0x0F00) == (TextAlignmentOptions)0x0100;

            if (info == null || info.characterCount == 0 || string.IsNullOrEmpty(field.text))
            {
                x = r.xMin;
                float mid = topAligned ? r.yMax - size * 0.62f : r.center.y;
                top = mid + size * 0.6f;
                bottom = mid - size * 0.6f;
            }
            else
            {
                int n = info.characterCount;
                pos = Mathf.Clamp(pos, 0, n);
                if (pos < n)
                {
                    var ci = info.characterInfo[pos];
                    var line = info.lineInfo[ci.lineNumber];
                    x = ci.origin;
                    top = line.ascender;
                    bottom = line.descender;
                }
                else
                {
                    var ci = info.characterInfo[n - 1];
                    var line = info.lineInfo[ci.lineNumber];
                    top = line.ascender;
                    bottom = line.descender;
                    if (ci.character == '\n')
                    {
                        // 줄바꿈 뒤라면 다음 줄 맨 앞
                        float h = line.lineHeight > 0 ? line.lineHeight : size * 1.2f;
                        x = r.xMin;
                        top -= h;
                        bottom -= h;
                    }
                    else x = ci.xAdvance;
                }
            }

            var brt = bar.rectTransform;
            brt.anchorMin = brt.anchorMax = tc.rectTransform.pivot;
            brt.pivot = new Vector2(0.5f, 0.5f);
            brt.sizeDelta = new Vector2(width, Mathf.Max(4f, top - bottom));
            brt.anchoredPosition = new Vector2(x + width * 0.5f, (top + bottom) * 0.5f);
        }
    }
}
