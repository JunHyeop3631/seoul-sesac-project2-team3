using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.Prototype
{
    // 오프닝: 눈을 감은 상태에서 두 번의 타격음을 듣고 사무실에서 깨어난다.
    public class OpeningSequence
    {
        const float ImpactAt = 1.0f;
        static readonly (string line, float seconds, float gapAfter)[] Dialogue =
        {
            ("일어나.", 1.45f, 1.05f),
            ("빨리 일어나.", 2.90f, 0.95f),
            ("오늘부터 여기서 일해야해. 9 to 6 알지?", 3.3f, 0.8f),
            ("시작해", 1.2f, 0f),
        };

        readonly FrontCanvas canvas;
        readonly Action<bool> block;   // 오프닝 동안 근무 시계를 멈춘다

        public OpeningSequence(FrontCanvas canvas, Action<bool> block)
        {
            this.canvas = canvas;
            this.block = block;
        }

        public bool Running { get; private set; }

        public IEnumerator Run()
        {
            Running = true;
            block(true);
            var layer = new GameObject("Opening", typeof(RectTransform));
            layer.transform.SetParent(canvas.Root, false);
            ((RectTransform)layer.transform).Fill();
            var blackout = FrontCanvas.Black(layer.transform, 1f);
            var texture = CreateEyelidTexture();
            var upper = CreateEyelid(layer.transform, texture, true);
            var lower = CreateEyelid(layer.transform, texture, false);
            SetEyes(upper, lower, 0f);

            var audio = layer.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            var impact = Resources.Load<AudioClip>("Proto/Audio/opening_impact");
            var ambience = ProtoAudio.I;
            if (ambience != null) ambience.DuckAmbient(0.25f);

            var text = Win98.Label(layer.transform, "", 24, Win98.Hex(0xC8C8C8), false, TextAlignmentOptions.Center, true);
            text.rectTransform.Fill(100, 0, 100, 0);
            text.lineSpacing = 18;
            Image subtitleBackground = null;

            // 새 게임을 선택한 입력이 오프닝까지 건너뛰지 않도록 다음 프레임부터 받는다.
            yield return null;
            bool skip = false;
            for (int i = 0; i < Dialogue.Length && !skip; i++)
            {
                var (line, seconds, gapAfter) = Dialogue[i];
                text.text = line;
                if (i == 2)
                {
                    subtitleBackground = FrontCanvas.Black(layer.transform, 0.68f);
                    subtitleBackground.rectTransform.BottomBand(64, 57, 100, 100);
                    text.rectTransform.SetAsLastSibling();
                    text.rectTransform.BottomBand(64, 57, 112, 112);
                }
                if (subtitleBackground != null) subtitleBackground.enabled = true;

                bool hit = false;
                for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
                {
                    if (AnyKey()) { skip = true; break; }

                    text.alpha = Mathf.Clamp01(elapsed / 0.14f);
                    if (i < 2 && !hit && elapsed >= ImpactAt)
                    {
                        hit = true;
                        audio.pitch = i == 0 ? 1f : 0.91f;
                        if (impact != null) audio.PlayOneShot(impact, i == 0 ? 0.92f : 1f);
                    }

                    if (i == 1 && hit)
                    {
                        SetEyes(upper, lower, EyeOpening(elapsed - ImpactAt));
                        blackout.color = Color.clear;
                    }
                    yield return null;
                }
                if (i == 1 && !skip)
                {
                    blackout.color = Color.clear;
                    SetEyes(upper, lower, 1f);
                }

                text.alpha = 0f;
                if (subtitleBackground != null) subtitleBackground.enabled = false;
                for (float elapsed = 0f; elapsed < gapAfter && !skip; elapsed += Time.unscaledDeltaTime)
                {
                    if (AnyKey()) { skip = true; break; }
                    yield return null;
                }
            }

            if (ambience != null) ambience.DuckAmbient(1f);
            layer.SetActive(false);
            Object.Destroy(layer);
            Object.Destroy(texture);
            DayRecord.OpeningShown = true;
            Running = false;
            block(false);
        }

        static float EyeOpening(float seconds)
        {
            if (seconds < 0.91f) return Mathf.SmoothStep(0f, 0.58f, (seconds - 0.5f) / 0.41f);
            if (seconds < 1.09f) return Mathf.SmoothStep(0.58f, 0.08f, (seconds - 0.91f) / 0.18f);
            return Mathf.SmoothStep(0.08f, 1f, (seconds - 1.09f) / 0.68f);
        }

        static RectTransform CreateEyelid(Transform parent, Texture2D texture, bool upper)
        {
            var rect = Win98.Rect(parent, upper ? "UpperEyelid" : "LowerEyelid");
            var eyelid = rect.gameObject.AddComponent<RawImage>();
            eyelid.texture = texture;
            eyelid.raycastTarget = false;
            if (!upper) eyelid.uvRect = new Rect(0f, 1f, 1f, -1f);
            return rect;
        }

        static void SetEyes(RectTransform upper, RectTransform lower, float openness)
        {
            float height = Mathf.Lerp(0.65f, 0f, openness);
            upper.anchorMin = new Vector2(0f, 1f - height);
            upper.anchorMax = Vector2.one;
            lower.anchorMin = Vector2.zero;
            lower.anchorMax = new Vector2(1f, height);
            upper.offsetMin = upper.offsetMax = lower.offsetMin = lower.offsetMax = Vector2.zero;
        }

        static Texture2D CreateEyelidTexture()
        {
            const int width = 128, height = 64;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "OpeningEyelid",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float across = x * 2f / (width - 1) - 1f;
                float edge = 0.03f + 0.18f * (1f - across * across);
                float alpha = Mathf.SmoothStep(0f, 1f, (y / (float)(height - 1) - edge) / 0.08f);
                pixels[y * width + x] = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(alpha * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        static bool AnyKey()
        {
            var kb = Keyboard.current;
            return (kb != null && kb.anyKey.wasPressedThisFrame) || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
        }
    }
}
