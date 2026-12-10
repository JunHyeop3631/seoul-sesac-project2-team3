using System;
using TMPro;
using UnityEngine;

namespace Game.Prototype
{
    // 작업 표시줄 위 알림 풍선: 몇 초 떠 있다 사라진다. 누르면 메신저를 연다.
    public class BalloonTip
    {
        readonly RectTransform root;
        readonly Action<string> open;
        readonly DesktopCursor cursor;
        RectTransform balloon;
        TextMeshProUGUI balloonTitle, balloonText;
        float balloonTimer;

        public BalloonTip(RectTransform root, Action<string> open, DesktopCursor cursor)
        {
            this.root = root;
            this.open = open;
            this.cursor = cursor;
        }

        public void Build()
        {
            var b = Win98.Panel(root, "Balloon", Win98.Field, Win98.InfoYellow);
            balloon = b.rectTransform;
            balloon.anchorMin = balloon.anchorMax = new Vector2(1, 0);
            balloon.pivot = new Vector2(1, 0);
            balloon.sizeDelta = new Vector2(260, 58);
            balloon.anchoredPosition = new Vector2(-8, Win98Desktop.TaskbarHeight + 4);
            balloonTitle = Win98.Label(balloon, "", Win98.Size, Win98.Ink, true);
            balloonTitle.rectTransform.TopBand(6, 16, 8, 8);
            balloonText = Win98.Label(balloon, "", Win98.Size, Win98.Ink, false, TextAlignmentOptions.TopLeft, true);
            balloonText.rectTransform.Fill(8, 24, 8, 4);
            balloonText.overflowMode = TextOverflowModes.Ellipsis;
            b.gameObject.AddComponent<Win98ClickCatcher>().onClick = () => { balloonTimer = 0; balloon.gameObject.SetActive(false); open("messenger"); };
            balloon.gameObject.SetActive(false);
        }

        public void Show(string title, string text, float seconds)
        {
            balloonTitle.text = title;
            balloonText.text = text;
            balloon.gameObject.SetActive(true);
            balloon.SetAsLastSibling();
            cursor.Raise();
            balloonTimer = seconds;
        }

        // 떠 있는 시간이 지나면 내린다
        public void Tick()
        {
            if (balloonTimer > 0f)
            {
                balloonTimer -= Time.unscaledDeltaTime;
                if (balloonTimer <= 0f) balloon.gameObject.SetActive(false);
            }
        }
    }
}
