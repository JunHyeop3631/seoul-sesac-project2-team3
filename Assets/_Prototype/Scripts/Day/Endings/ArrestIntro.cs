using System.Collections;
using UnityEngine;

namespace Game.Prototype
{
    // 검거 엔딩(위험도 100): TV 속보가 뜨고 시선이 TV로 가며, 문 소리와 발소리가 난다.
    public class ArrestIntro : IEndingIntro
    {
        const float SoundVolume = 0.562f;   // -5 dB

        readonly IScoreboard scores;
        readonly ITvBoard tv;
        readonly IDeskCamera view;
        readonly IAmbience audio;

        public ArrestIntro(IScoreboard scores, ITvBoard tv, IDeskCamera view, IAmbience audio)
        {
            this.scores = scores;
            this.tv = tv;
            this.view = view;
            this.audio = audio;
        }

        public string Id => EndingId.Arrest;
        public bool RestartsAtDayOne => false;

        public IEnumerator Play()
        {
            tv?.Breaking($"[속보] 보이스피싱 콜센터 급습... 상담원 '{scores.Player.name}' 등 현장 검거");
            view?.LookAtTv();
            var door = Resources.Load<AudioClip>("Proto/Audio/arrest_door");
            var footsteps = Resources.Load<AudioClip>("Proto/Audio/arrest_footstep");
            audio?.DuckAmbient(0.12f);
            audio?.PlayClip(door, SoundVolume);
            yield return new WaitForSeconds(1.2f);
            audio?.PlayClip(footsteps, SoundVolume);
            yield return new WaitForSeconds(4.0f);
        }
    }
}
