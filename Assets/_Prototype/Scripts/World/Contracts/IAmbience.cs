using UnityEngine;

namespace Game.Prototype
{
    // 사무실 배경 소리의 크기를 바꾸고, 합성한 소리를 트는 쪽.
    public interface IAmbience
    {
        // 설정의 사무실 소리 볼륨(서브 12장)
        void SetAmbientScale(float k);
        // 정전처럼 사무실 소리를 잠깐 죽인다
        void DuckAmbient(float k);
        // 효과음 파일이 없을 때 쓰는 짧은 합성음(사내 방송 차임 등)
        void PlayClip(AudioClip clip, float volume = 1f);
    }
}
