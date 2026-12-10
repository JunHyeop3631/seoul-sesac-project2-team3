using UnityEngine;

namespace Game.Prototype
{
    // 어디서든 효과음을 부르는 짧은 입구
    public static class ProtoSfx
    {
        public static void Click() => Play("click", 0.5f);
        public static void Play(string key, float volume = 1f) { if (ProtoAudio.I != null) ProtoAudio.I.Play(key, volume); }
        public static void PlayAt(string key, Vector3 pos, float volume = 1f) { if (ProtoAudio.I != null) ProtoAudio.I.PlayAt(key, pos, volume); }
    }
}
