using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 화면 아래 자막(서브 12장 자막 설정): 사내 방송과, 모니터를 보고 있지 않을 때의 상대 말.
    public class SubtitleOverlay
    {
        readonly ICallStatus calls;
        readonly IDeskCamera view;
        Canvas subCanvas;
        TextMeshProUGUI subText;
        float subTimer;

        public SubtitleOverlay(ICallStatus calls, IDeskCamera view)
        {
            this.calls = calls;
            this.view = view;
        }

        // 자막 캔버스를 parent 아래에 만들고 통화 대사를 듣기 시작한다
        public void Build(Transform parent)
        {
            var go = new GameObject("Subtitles", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(parent, false);
            subCanvas = go.GetComponent<Canvas>();
            subCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            subCanvas.sortingOrder = 500;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 1f;
            var bg = new GameObject("Bg", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            var brt = (RectTransform)bg.transform;
            brt.anchorMin = new Vector2(0.15f, 0.04f); brt.anchorMax = new Vector2(0.85f, 0.04f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.sizeDelta = new Vector2(0, 90);
            var img = bg.GetComponent<Image>();
            img.color = new Color(0, 0, 0, 0.55f);
            img.raycastTarget = false;
            var tgo = new GameObject("Text", typeof(RectTransform));
            tgo.transform.SetParent(bg.transform, false);
            subText = tgo.AddComponent<TextMeshProUGUI>();
            if (Win98.Font) subText.font = Win98.Font;
            subText.alignment = TextAlignmentOptions.Center;
            subText.color = new Color(0.92f, 0.92f, 0.92f);
            subText.raycastTarget = false;
            ((RectTransform)tgo.transform).Fill(20, 8, 20, 8);
            subCanvas.gameObject.SetActive(false);
            CallEvents.Line += OnCallLine;
        }

        // 띄운 시간이 지나면 자막을 내린다. 일시정지 중에도 흐른다
        public void Tick()
        {
            if (subTimer > 0f)
            {
                subTimer -= Time.unscaledDeltaTime;
                if (subTimer <= 0f && subCanvas != null) subCanvas.gameObject.SetActive(false);
            }
        }

        // 모니터를 보고 있지 않을 때 상대 말을 자막으로 띄운다
        void OnCallLine(bool player, string text)
        {
            if (!ProtoSettings.Subtitles || player || string.IsNullOrEmpty(text) || text.StartsWith("[")) return;
            if (view != null && view.AtMonitor) return;
            var who = calls != null && calls.State != null ? calls.State.Persona.name : "상대";
            ShowSubtitle($"{who}: {text}", 5f);
        }

        public void ShowSubtitle(string text, float seconds)
        {
            if (subCanvas == null) return;
            subText.fontSize = ProtoSettings.SubtitleSizes[ProtoSettings.SubtitleSize];
            subText.text = text;
            var brt = (RectTransform)subText.transform.parent;
            brt.sizeDelta = new Vector2(0, subText.fontSize * 2.6f);
            subCanvas.gameObject.SetActive(true);
            subTimer = seconds;
        }

        // 통화 대사를 더 듣지 않는다
        public void Close() => CallEvents.Line -= OnCallLine;
    }
}
