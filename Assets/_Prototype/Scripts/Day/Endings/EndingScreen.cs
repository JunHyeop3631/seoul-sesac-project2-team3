using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 엔딩의 검은 화면과 글자: 한 줄씩 떠오르고, 아무 키나 누르면 기다림을 건너뛴다.
    public class EndingScreen
    {
        CanvasGroup group;
        Transform panel;

        // 화면이 덮인 정도(0~1)
        public float Alpha { set => group.alpha = value; }

        public void Build()
        {
            var go = new GameObject("Ending", typeof(Canvas), typeof(CanvasGroup), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1001;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            group = go.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = true;
            var bg = new GameObject("Black", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            bg.GetComponent<Image>().color = Color.black;
            ((RectTransform)bg.transform).Fill();
            var p = new GameObject("Panel", typeof(RectTransform));
            p.transform.SetParent(go.transform, false);
            ((RectTransform)p.transform).Fill(260, 120, 260, 120);
            var vl = p.AddComponent<VerticalLayoutGroup>();
            vl.childAlignment = TextAnchor.MiddleCenter;
            vl.spacing = 26;
            vl.childControlHeight = true; vl.childControlWidth = true;
            vl.childForceExpandHeight = false; vl.childForceExpandWidth = true;
            panel = p.transform;
        }

        internal AudioSource AddAudioSource(string name, float volume)
        {
            var go = new GameObject(name, typeof(AudioSource));
            go.transform.SetParent(group.transform, false);
            var source = go.GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.ignoreListenerVolume = true;   // 장면 암전의 배경음 감소와 별도로 마스터 음량을 적용한다.
            source.volume = ProtoSettings.Master * volume;
            return source;
        }

        internal TextMeshProUGUI ShowLine(string s, float size, Color c)
        {
            var o = new GameObject("Line", typeof(RectTransform));
            o.transform.SetParent(panel, false);
            var t = o.AddComponent<TextMeshProUGUI>();
            if (Win98.Font) t.font = Win98.Font;
            t.text = s;
            t.fontSize = size;
            t.color = c;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.lineSpacing = 12;
            var le = o.AddComponent<LayoutElement>();
            le.preferredWidth = 1200;
            return t;
        }

        public IEnumerator Line(string s, float size, Color c, float hold, bool wrap = false)
        {
            var t = ShowLine(s, size, c);
            t.alpha = 0f;
            float a = 0f;
            while (a < 0.8f) { a += Time.unscaledDeltaTime; t.alpha = a / 0.8f; yield return null; }
            t.alpha = 1f;
            yield return Wait(hold);
        }

        public IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds && !AnyKey()) { t += Time.unscaledDeltaTime; yield return null; }
            yield return null;
        }

        public void Clear()
        {
            for (int i = panel.childCount - 1; i >= 0; i--) Object.Destroy(panel.GetChild(i).gameObject);
        }

        public static bool AnyKey()
        {
            var kb = Keyboard.current;
            return (kb != null && kb.anyKey.wasPressedThisFrame) || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
        }
    }
}
