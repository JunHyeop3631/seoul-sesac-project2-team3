using UnityEngine;

namespace Game.Prototype
{
    // 효과음을 실제로 내는 쪽. ProtoSfx 가 이 한 칸을 본다.
    public interface ISfxPlayer
    {
        void Play(string key, float volume = 1f);
        void PlayAt(string key, Vector3 pos, float volume = 1f);
    }
}
