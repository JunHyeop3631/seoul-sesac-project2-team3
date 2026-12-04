using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Prototype
{
    // 형광등: 평소엔 아주 약하게 떨리고, 가끔 몇 번 깜빡인다.
    public class FluorescentFlicker : MonoBehaviour
    {
        public Light lamp;
        public Renderer panel;
        public Color emission = new Color(1f, 0.97f, 0.9f) * 2.2f;
        public bool unstable;
        public Vector2 burstEvery = new Vector2(7f, 18f);

        float baseIntensity, next, burstEnd;
        MaterialPropertyBlock block;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseId = Shader.PropertyToID("_BaseColor");

        void Start()
        {
            if (lamp) baseIntensity = lamp.intensity;
            block = new MaterialPropertyBlock();
            next = Time.time + Random.Range(burstEvery.x * 0.3f, burstEvery.y);
        }

        void Update()
        {
            float v = 1f - 0.015f * Mathf.PerlinNoise(Time.time * 9f, transform.position.x);
            if (unstable)
            {
                if (Time.time >= next)
                {
                    burstEnd = Time.time + Random.Range(0.25f, 1.1f);
                    next = Time.time + Random.Range(burstEvery.x, burstEvery.y);
                    ProtoSfx.PlayAt("fluorescent_flicker", transform.position, 0.6f); // 파일이 없으면 조용히 넘어감
                }
                if (Time.time < burstEnd)
                    v = Mathf.PerlinNoise(Time.time * 40f, 3.1f) > 0.45f ? 1f : 0.08f;
            }
            if (lamp) lamp.intensity = baseIntensity * v;
            if (panel)
            {
                if (block == null) block = new MaterialPropertyBlock();
                panel.GetPropertyBlock(block);
                block.SetColor(EmissionId, emission * v);
                block.SetColor(BaseId, Color.Lerp(new Color(0.35f, 0.35f, 0.35f), Color.white, v));
                panel.SetPropertyBlock(block);
            }
        }
    }
}
