using System.Collections;
using UnityEngine;

namespace Game.Prototype
{
    // 탈출 엔딩(5일차 선택): 달리기, 뒷문, 숨을 고르며 거는 전화.
    public class EscapeIntro : IEndingIntro
    {
        const float DoorDelay = 1.0f;
        const float BreathFadeSeconds = 2.6f;

        public string Id => EndingId.Escape;
        public bool RestartsAtDayOne => false;

        public IEnumerator Play() { yield break; }

        public IEnumerator PlayEnding(EndingScreen screen, EndingText text)
        {
            var titleColor = new Color(0.85f, 0.85f, 0.85f);
            var bodyColor = new Color(0.7f, 0.7f, 0.7f);
            var lines = text.lines;
            if (lines.Length < 4)
            {
                yield return screen.Line(text.title, 40, titleColor, 1.2f);
                foreach (var line in lines) yield return screen.Line(line, 22, bodyColor, 2.6f);
                yield break;
            }

            var steps = screen.AddAudioSource("EscapeRun", 0.65f);
            var breath = screen.AddAudioSource("EscapeBreath", 0.72f);
            var doorClose = Resources.Load<AudioClip>("Proto/Audio/escape_door_creak");
            steps.clip = Resources.Load<AudioClip>("Proto/Audio/escape_run");
            breath.clip = Resources.Load<AudioClip>("Proto/Audio/escape_breath");

            screen.ShowLine(text.title, 40, titleColor);
            if (steps.clip != null) steps.Play();
            if (breath.clip != null) breath.Play();
            yield return new WaitForSecondsRealtime(2.0f);

            steps.Stop();
            screen.ShowLine(lines[0], 22, bodyColor);
            yield return new WaitForSecondsRealtime(DoorDelay);
            steps.volume = ProtoSettings.Master * 0.92f;
            if (doorClose != null) steps.PlayOneShot(doorClose);
            yield return new WaitForSecondsRealtime(DoorDelay);

            screen.ShowLine(lines[1], 22, bodyColor);
            screen.ShowLine(lines[2], 22, bodyColor);
            float startVolume = breath.volume;
            for (float t = 0f; t < BreathFadeSeconds; t += Time.unscaledDeltaTime)
            {
                breath.volume = Mathf.SmoothStep(startVolume, 0f, t / BreathFadeSeconds);
                yield return null;
            }
            breath.volume = 0f;
            breath.Stop();

            for (int i = 3; i < lines.Length; i++)
                yield return screen.Line(lines[i], 22, bodyColor, 2.6f);
        }
    }
}
