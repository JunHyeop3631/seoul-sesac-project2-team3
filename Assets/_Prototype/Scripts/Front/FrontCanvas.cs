using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 타이틀, 오프닝, 일시정지, 설정이 올라가는 화면 위 캔버스와, 그 화면들이 같이 쓰는 조각(검은 가림, 창, 큰 버튼).
    public class FrontCanvas
    {
        Canvas canvas;

        public RectTransform Root { get; private set; }
        public bool Built => canvas != null;

        // parent 아래에 화면 위 캔버스를 만든다
        public void Build(Transform parent)
        {
            var go = new GameObject("FrontEnd", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1100;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 1f;
            Root = (RectTransform)go.transform;
        }

        public static Image Black(Transform parent, float alpha)
        {
            var bg = Win98.Panel(parent, "Black", null, new Color(0, 0, 0, alpha));
            bg.rectTransform.Fill();
            return bg;
        }

        // Win98 창 한 장(타이틀 바 + 본문). 본문 RectTransform 을 돌려준다.
        public static RectTransform Window(Transform parent, string titleText, Vector2 size)
        {
            var win = Win98.Panel(parent, "Window", Win98.Window);
            var rt = win.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            var bar = Win98.Panel(win.transform, "Title", Win98.TitleOn);
            bar.rectTransform.TopBand(3, 22, 3, 3);
            var t = Win98.Label(bar.transform, titleText, 14, Color.white, true, TextAlignmentOptions.Left);
            t.rectTransform.Fill(6, 0, 0, 0);
            return Win98.Rect(win.transform, "Body").Fill(10, 32, 10, 10);
        }

        public static Button Big(RectTransform body, string text, Action a, float y)
        {
            var b = Win98.Button(body, text, a, 16, true);
            b.GetComponent<RectTransform>().TopBand(y, 34);
            return b;
        }
    }
}
