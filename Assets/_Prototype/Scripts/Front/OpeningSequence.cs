using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Game.Prototype
{
    // 오프닝: 첫 출근 아침. 검은 화면 자막 뒤 형광등이 켜진다. 아무 키나 누르면 건너뛴다.
    public class OpeningSequence
    {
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
            var black = FrontCanvas.Black(layer.transform, 1f);
            var text = Win98.Label(layer.transform, "", 24, Win98.Hex(0xC8C8C8), false, TextAlignmentOptions.Center, true);
            text.rectTransform.Fill(200, 0, 200, 0);
            text.lineSpacing = 18;

            string[] lines =
            {
                GameDate.Text(1) + "  오전 8시 58분",
                "'고액 알바. 상담 업무. 숙식 제공.'",
                "첫 출근이다.",
            };
            bool skip = false;
            foreach (var l in lines)
            {
                text.text = l;
                text.alpha = 0f;
                for (float t = 0; t < 0.7f && !skip; t += Time.unscaledDeltaTime) { text.alpha = t / 0.7f; skip |= AnyKey(); yield return null; }
                text.alpha = 1f;
                for (float t = 0; t < 1.8f && !skip; t += Time.unscaledDeltaTime) { skip |= AnyKey(); yield return null; }
                if (skip) break;
            }
            text.text = "";
            // 형광등이 몇 번 깜빡이며 켜진다
            ProtoSfx.Play("crt_power_on", 0.7f);
            float[] flicker = { 0.55f, 1f, 0.3f, 1f, 0.15f, 0.6f, 0f };
            foreach (var a in flicker)
            {
                black.color = new Color(0, 0, 0, a);
                yield return new WaitForSecondsRealtime(skip ? 0.03f : UnityEngine.Random.Range(0.06f, 0.16f));
            }
            ProtoSfx.Play("chair_creak", 0.6f);
            Object.Destroy(layer);
            DayRecord.OpeningShown = true;
            Running = false;
            block(false);
        }

        static bool AnyKey()
        {
            var kb = Keyboard.current;
            return (kb != null && kb.anyKey.wasPressedThisFrame) || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
        }
    }
}
