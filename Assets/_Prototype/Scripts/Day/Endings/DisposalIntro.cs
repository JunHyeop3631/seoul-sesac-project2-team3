using System.Collections;
using UnityEngine;

namespace Game.Prototype
{
    // 처리 엔딩(미달 경고 2회, 순찰 적발 3회): 발소리가 커지고 화면이 흔들리며, 의자 소리와 문 소리가 난다. 끝나면 1일차부터 다시 한다.
    public class DisposalIntro : IEndingIntro
    {
        const float BeatDelay = 1.0f;
        const float ShotVolume = 0.63f;

        readonly IDeskCamera view;

        public DisposalIntro(IDeskCamera view)
        {
            this.view = view;
        }

        public string Id => EndingId.Disposal;
        public bool RestartsAtDayOne => true;

        public IEnumerator Play()
        {
            for (int i = 0; i < 3; i++) { ProtoSfx.Play("footsteps_hard_floor", 0.7f + i * 0.15f); yield return new WaitForSeconds(0.9f); }
            view?.Kick(0.6f);
            ProtoSfx.Play("chair_creak", 1f);
            yield return new WaitForSeconds(1.2f);
            ProtoSfx.Play("door_heavy", 1f);
            yield return new WaitForSeconds(1f);
        }

        // 본문의 마지막 두 줄 사이에 화면 밖 총성을 넣는다.
        public IEnumerator PlayBody(EndingScreen screen, string[] lines)
        {
            var color = new Color(0.7f, 0.7f, 0.7f);
            for (int i = 0; i < lines.Length; i++)
            {
                if (i != lines.Length - 2)
                {
                    yield return screen.Line(lines[i], 22, color, 2.6f);
                    continue;
                }

                var shot = screen.AddAudioSource("DisposalShot", ShotVolume);
                shot.clip = Resources.Load<AudioClip>("Proto/Audio/gunshot");
                screen.ShowLine(lines[i], 22, color);
                yield return new WaitForSecondsRealtime(BeatDelay);
                if (shot.clip != null) shot.Play();
                yield return new WaitForSecondsRealtime(BeatDelay);
                screen.ShowLine(lines[++i], 22, color);
                yield return screen.Wait(2.6f);
            }
        }
    }
}
