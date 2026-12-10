using UnityEngine;

namespace Game.Display.Surface
{
    /// <summary>
    /// 화면 그림을 보여 주는 렌더러에 화면 겉면의 모습(<see cref="ScreenLook"/>)을 넣는다.
    /// 렌더러의 재질은 "Game/ScreenSurface" 셰이더를 써야 한다.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Renderer))]
    public sealed class ScreenSurface : MonoBehaviour
    {
        static readonly int CurvatureId = Shader.PropertyToID("_Curvature");
        static readonly int ScanlineId = Shader.PropertyToID("_Scanline");
        static readonly int MaskId = Shader.PropertyToID("_Mask");
        static readonly int BleedId = Shader.PropertyToID("_Bleed");
        static readonly int VignetteId = Shader.PropertyToID("_Vignette");
        static readonly int FlickerId = Shader.PropertyToID("_Flicker");
        static readonly int GlareId = Shader.PropertyToID("_Glare");
        static readonly int BezelId = Shader.PropertyToID("_Bezel");
        static readonly int CornerRadiusId = Shader.PropertyToID("_CornerRadius");

        [SerializeField] ScreenLook look = ScreenLook.Crt;

        Renderer target;
        MaterialPropertyBlock block;

        public ScreenLook Look => look;

        /// <summary>모습을 바꾼다. 모니터를 바꿀 때(브라운관에서 LCD로) 부른다.</summary>
        public void Apply(ScreenLook value)
        {
            look = value;
            Push();
        }

        void OnEnable()
        {
            Push();
        }

        void OnValidate()
        {
            Push();
        }

        void Push()
        {
            if (target == null) target = GetComponent<Renderer>();
            if (target == null) return;
            if (block == null) block = new MaterialPropertyBlock();

            target.GetPropertyBlock(block);
            block.SetFloat(CurvatureId, look.curvature);
            block.SetFloat(ScanlineId, look.scanline);
            block.SetFloat(MaskId, look.mask);
            block.SetFloat(BleedId, look.bleed);
            block.SetFloat(VignetteId, look.vignette);
            block.SetFloat(FlickerId, look.flicker);
            block.SetFloat(GlareId, look.glare);
            block.SetVector(BezelId, new Vector4(look.bezel.x, look.bezel.y, 0f, 0f));
            block.SetFloat(CornerRadiusId, look.cornerRadius);
            target.SetPropertyBlock(block);
        }
    }
}
