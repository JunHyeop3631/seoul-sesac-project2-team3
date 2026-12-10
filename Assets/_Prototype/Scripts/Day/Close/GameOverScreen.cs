using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 게임 오버 화면: 어두워지고 근무 기록만 남는다.
    public class GameOverScreen
    {
        readonly IScoreboard scores;
        readonly ICallLine calls;
        bool shown;
        CanvasGroup overFade;

        public GameOverScreen(IScoreboard scores, ICallLine calls)
        {
            this.scores = scores;
            this.calls = calls;
        }

        // 화면이 다 어두워져서 아무 키나 받을 수 있는지
        public bool Ready => shown && overFade != null && overFade.alpha >= 0.99f;

        // 경고 2번째(또는 처분): 화면이 어두워지고 기록만 남는다. 아무 키나 누르면 처음부터.
        public IEnumerator Show(bool instant = false)
        {
            shown = true;
            var go = new GameObject("GameOver", typeof(Canvas), typeof(CanvasGroup));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            overFade = go.GetComponent<CanvasGroup>();
            overFade.alpha = 0f;
            overFade.blocksRaycasts = true;

            var bg = new GameObject("Black", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            bg.GetComponent<Image>().color = Color.black;
            ((RectTransform)bg.transform).Fill();

            long total = DayRecord.Total + scores.Player.amount;
            Text(go.transform, "근무 기록 종료", 44, new Color(0.78f, 0.78f, 0.78f), 40);
            Text(go.transform, $"{DayRecord.Day}일 근무   누적 실적 {Money.Won(total)}", 24, new Color(0.5f, 0.5f, 0.5f), -30);
            var hint = Text(go.transform, "아무 키나 누르면 처음부터", 20, new Color(0.35f, 0.35f, 0.35f), -160);

            calls?.HangUp();
            if (instant)
            {
                // 암전 후 소리가 빠져나가고, 잠시 뒤 기록이 뜬다
                var texts = go.GetComponentsInChildren<TextMeshProUGUI>();
                foreach (var x in texts) x.alpha = 0f;
                overFade.alpha = 1f;
                float s = 0f;
                float startVol = AudioListener.volume;
                while (s < 2.5f)
                {
                    s += Time.unscaledDeltaTime;
                    AudioListener.volume = Mathf.Lerp(startVol, 0f, s / 1.5f);
                    yield return null;
                }
                foreach (var x in texts) if (x != hint) x.alpha = 1f;
                yield return new WaitForSecondsRealtime(1.5f);
                hint.alpha = 1f;
                yield break;
            }
            float t = 0f;
            while (t < 2.5f)
            {
                t += Time.unscaledDeltaTime;
                overFade.alpha = Mathf.SmoothStep(0f, 1f, t / 2.5f);
                hint.alpha = 0f;
                yield return null;
            }
            overFade.alpha = 1f;
            yield return new WaitForSecondsRealtime(1f);
            hint.alpha = 1f;
        }

        static TextMeshProUGUI Text(Transform parent, string s, float size, Color c, float y)
        {
            var o = new GameObject("Text", typeof(RectTransform));
            o.transform.SetParent(parent, false);
            var t = o.AddComponent<TextMeshProUGUI>();
            if (Win98.Font) t.font = Win98.Font;
            t.text = s;
            t.fontSize = size;
            t.color = c;
            t.alignment = TextAlignmentOptions.Center;
            var rt = (RectTransform)o.transform;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(0f, size * 2f);
            rt.anchoredPosition = new Vector2(0f, y);
            return t;
        }
    }
}
