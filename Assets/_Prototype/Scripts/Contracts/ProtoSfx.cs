using UnityEngine;

namespace Game.Prototype
{
    // 어디서든 효과음을 부르는 짧은 입구
    public static class ProtoSfx
    {
        static ISfxPlayer player;

        // 소리를 낼 쪽. 깨어날 때 자기를 넣고 사라질 때 뺀다. 그 사이가 아니면 소리가 나지 않는다
        public static void Bind(ISfxPlayer p) => player = p;
        public static void Unbind(ISfxPlayer p) { if (player == p) player = null; }

        public static void Click() => Play("click", 0.5f);
        public static void Play(string key, float volume = 1f) { if (player != null) player.Play(key, volume); }
        public static void PlayAt(string key, Vector3 pos, float volume = 1f) { if (player != null) player.PlayAt(key, pos, volume); }
    }
}
