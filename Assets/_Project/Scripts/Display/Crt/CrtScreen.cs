using UnityEngine;

namespace Game.Display.Crt
{
    /// <summary>
    /// 화면 그림을 보여 주는 렌더러에 브라운관 설정값을 넣는다.
    /// 렌더러의 재질은 "Game/CrtScreen" 셰이더를 써야 한다.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Renderer))]
    public sealed class CrtScreen : MonoBehaviour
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

        [SerializeField] CrtSettings settings = CrtSettings.Monitor;

        Renderer target;
        MaterialPropertyBlock block;

        public CrtSettings Settings => settings;

        /// <summary>설정값을 바꾼다. 모니터를 바꿀 때(브라운관에서 LCD로) 부른다.</summary>
        public void Apply(CrtSettings value)
        {
            settings = value;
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
            block.SetFloat(CurvatureId, settings.curvature);
            block.SetFloat(ScanlineId, settings.scanline);
            block.SetFloat(MaskId, settings.mask);
            block.SetFloat(BleedId, settings.bleed);
            block.SetFloat(VignetteId, settings.vignette);
            block.SetFloat(FlickerId, settings.flicker);
            block.SetFloat(GlareId, settings.glare);
            block.SetVector(BezelId, new Vector4(settings.bezel.x, settings.bezel.y, 0f, 0f));
            block.SetFloat(CornerRadiusId, settings.cornerRadius);
            target.SetPropertyBlock(block);
        }
    }
}
