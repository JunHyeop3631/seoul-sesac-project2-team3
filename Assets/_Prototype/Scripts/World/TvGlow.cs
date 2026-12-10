using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Prototype
{
    // 천장 TV 앞 조명이 화면 밝기를 따라간다.
    public class TvGlow : MonoBehaviour
    {
        public Light glow;
        public Renderer screen;
        public float intensity = 2.5f;
        MaterialPropertyBlock block;
        static readonly int BrightId = Shader.PropertyToID("_Brightness");
        float baseBright = -1f;
        LeaderboardTv tv;

        // 조립 지점이 Awake 전에 부른다
        public void Bind(LeaderboardTv tv)
        {
            this.tv = tv;
        }

        void Update()
        {
            if (tv == null) return;
            if (glow)
            {
                glow.intensity = intensity * tv.Glow;
                glow.color = tv.GlowColor;
            }
            if (screen)
            {
                block ??= new MaterialPropertyBlock();
                if (baseBright < 0f) baseBright = screen.sharedMaterial.HasProperty(BrightId) ? screen.sharedMaterial.GetFloat(BrightId) : 1f;
                screen.GetPropertyBlock(block);
                block.SetFloat(BrightId, baseBright * (1f + Mathf.Max(0f, tv.Glow - 0.32f) * 0.6f));
                screen.SetPropertyBlock(block);
            }
        }
    }
}
