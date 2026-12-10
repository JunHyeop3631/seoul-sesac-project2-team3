using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;

namespace Game.Prototype.Editor
{
    // 씬 생성에 쓰는 에셋: 폴더, 글꼴, 텍스처 설정, 렌더 텍스처, 재질, 후처리 프로필.
    public static class SceneAssets
    {
        internal const string Root = "Assets/_Prototype";
        internal const string Gen = Root + "/Generated";
        const string TexRoot = Root + "/Textures";
        const string MatRoot = Gen + "/Materials";
        internal const string MeshAsset = Gen + "/ProtoMeshes.asset";
        internal const string FontRoot = Root + "/Resources/Proto/Fonts";

        // 재질
        internal static Material mCarpet, mWall, mCeiling, mFabric, mDesk, mBeige, mBeigeKey, mDarkPlastic, mMetal, mTrim, mTvBody,
            mPaper, mSticky, mBlack, mPanelLight, mLedGreen, mLedRed, mCloth, mSkin, mHair, mMug, mMugInner, mLcd, mPhone, mCoffee, mBlind, mStreet,
            mCork, mDoor, mConcrete, mPinRed, mScreenOff, mMonitorScreen, mTvScreen, mChair, mKeyGray, mKeyWell;

        // ------------------------------------------------------------ 준비

        internal static void EnsureFolders()
        {
            foreach (var p in new[] { Gen, MatRoot, FontRoot, Root + "/Scenes" })
            {
                if (AssetDatabase.IsValidFolder(p)) continue;
                var parent = Path.GetDirectoryName(p).Replace('\\', '/');
                var name = Path.GetFileName(p);
                if (!AssetDatabase.IsValidFolder(parent))
                {
                    var gp = Path.GetDirectoryName(parent).Replace('\\', '/');
                    AssetDatabase.CreateFolder(gp, Path.GetFileName(parent));
                }
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        internal static TMP_FontAsset MakeFont(string ttf, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null) return existing;
            var font = AssetDatabase.LoadAssetAtPath<Font>(ttf);
            if (font == null) { Debug.LogError("폰트 없음: " + ttf); return null; }
            // 갈무리11은 12px 격자에 맞춘 픽셀 글꼴. 12pt 래스터로 굽고 점 필터로 확대해야 또렷하다.
            var fa = TMP_FontAsset.CreateFontAsset(font, 12, 2, GlyphRenderMode.RASTER_HINTED, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(fa, path);
            var tex = fa.atlasTextures[0];
            tex.name = fa.name + " Atlas";
            tex.filterMode = FilterMode.Point;
            AssetDatabase.AddObjectToAsset(tex, fa);
            fa.material.name = fa.name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            // 자주 쓰는 글자는 미리 넣어 둔다
            fa.TryAddCharacters("0123456789,.:-()[]/%원만억번 가나다라마바사아자차카타파하오전후시분" +
                                "명단인터넷메모장상담전화대본송금확인메신저실장님통화끊기신뢰도기분단계금일실적할당량뉴스입", out _);
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }

        internal static void ConfigureTextures()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexRoot }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool changed = false;
                if (path.Contains("_Normal") && imp.textureType != TextureImporterType.NormalMap)
                {
                    imp.textureType = TextureImporterType.NormalMap;
                    changed = true;
                }
                if ((path.Contains("_MetalSmooth") || path.Contains("_AO")) && imp.sRGBTexture)
                {
                    imp.sRGBTexture = false;
                    changed = true;
                }
                if (imp.anisoLevel < 4) { imp.anisoLevel = 4; changed = true; }
                if (changed) imp.SaveAndReimport();
            }
        }

        internal static RenderTexture MakeRt(string path, int w, int h)
        {
            var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
            if (rt != null)
            {
                if (rt.width != w || rt.height != h)
                {
                    rt.Release();
                    rt.width = w;
                    rt.height = h;
                    EditorUtility.SetDirty(rt);
                }
                return rt;
            }
            rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = Path.GetFileNameWithoutExtension(path),
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1,
                useMipMap = false,
            };
            AssetDatabase.CreateAsset(rt, path);
            return rt;
        }

        // ------------------------------------------------------------ 재질

        static Material Lit(string name, string set, Color tint, float tile, float smooth = 1f, float bump = 1f, float metallic = 0f)
        {
            var path = $"{MatRoot}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smooth);
            if (!string.IsNullOrEmpty(set))
            {
                string b = $"{TexRoot}/{set}/{set}";
                var col = Load(b + "_Color.jpg");
                var nrm = Load(b + "_Normal.png");
                var ms = Load(b + "_MetalSmooth.png");
                var ao = Load(b + "_AO.jpg");
                if (col) mat.SetTexture("_BaseMap", col);
                if (nrm) { mat.SetTexture("_BumpMap", nrm); mat.SetFloat("_BumpScale", bump); mat.EnableKeyword("_NORMALMAP"); }
                if (ms) { mat.SetTexture("_MetallicGlossMap", ms); mat.EnableKeyword("_METALLICSPECGLOSSMAP"); }
                if (ao) { mat.SetTexture("_OcclusionMap", ao); mat.SetFloat("_OcclusionStrength", 1f); mat.EnableKeyword("_OCCLUSIONMAP"); }
                mat.SetTextureScale("_BaseMap", Vector2.one / Mathf.Max(0.01f, tile));
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material Emissive(string name, Color baseColor, Color emission)
        {
            var mat = Lit(name, null, baseColor, 1f, 0.3f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Texture2D Load(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        internal static Material ScreenMaterial(string name, Texture rt, float barrel, float scan, float scanCount, float mask, float bleed, float bright, float glare, float texelX)
        {
            var path = $"{MatRoot}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Game/Prototype/Screen");
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.SetTexture("_MainTex", rt);
            mat.SetFloat("_Barrel", barrel);
            mat.SetFloat("_Scan", scan);
            mat.SetFloat("_ScanCount", scanCount);
            mat.SetFloat("_Mask", mask);
            mat.SetFloat("_Bleed", bleed);
            mat.SetFloat("_Brightness", bright);
            mat.SetFloat("_Glare", glare);
            mat.SetFloat("_TexelX", texelX);
            if (barrel <= 0f) { mat.SetFloat("_Vignette", 0.25f); mat.SetFloat("_Flicker", 0f); mat.SetFloat("_Edge", 0.0008f); mat.SetVector("_Border", Vector4.zero); mat.SetFloat("_Corner", 0f); }
            else { mat.SetVector("_Border", new Vector4(0.04f, 0.047f, 0, 0)); mat.SetFloat("_Corner", 0.07f); mat.SetFloat("_Edge", 0.004f); }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        internal static void MakeMaterials()
        {
            mCarpet = Lit("Carpet", "Carpet", new Color(0.52f, 0.55f, 0.6f), 1.0f, 0.6f);
            mWall = Lit("Wall", "WallPlaster", new Color(0.72f, 0.71f, 0.66f), 3.0f, 0.8f, 0.6f);
            mCeiling = Lit("Ceiling", "CeilingTile", new Color(0.78f, 0.78f, 0.76f), 3.85f, 0.6f);
            mFabric = Lit("PartitionFabric", "PartitionFabric", new Color(0.40f, 0.44f, 0.50f), 0.5f, 0.5f, 0.8f);
            mDesk = Lit("DeskLaminate", "DeskLaminate", new Color(0.64f, 0.62f, 0.58f), 1.4f, 0.9f, 0.4f);
            mBeige = Lit("CrtPlastic", "PlasticRough", new Color(0.64f, 0.59f, 0.48f), 0.6f, 0.75f, 0.35f);
            mBeigeKey = Lit("KeyPlastic", "PlasticRough", new Color(0.6f, 0.57f, 0.5f), 0.4f, 0.55f, 0.3f);
            mKeyGray = Lit("KeyPlasticGray", "PlasticRough", new Color(0.43f, 0.43f, 0.41f), 0.4f, 0.55f, 0.3f);
            mKeyWell = Lit("KeyWell", null, new Color(0.22f, 0.21f, 0.19f), 1f, 0.2f);
            mDarkPlastic = Lit("DarkPlastic", "PlasticRough", new Color(0.16f, 0.16f, 0.17f), 0.6f, 0.8f, 0.3f);
            mMetal = Lit("MetalPainted", "MetalPainted", new Color(0.36f, 0.38f, 0.42f), 1.0f, 0.8f, 0.5f);
            mChair = Lit("ChairFabric", "PartitionFabric", new Color(0.10f, 0.11f, 0.13f), 0.3f, 0.4f, 1f);
            mTrim = Lit("AluminiumTrim", null, new Color(0.62f, 0.64f, 0.66f), 1f, 0.55f, 1f, 0.85f);
            mTvBody = Lit("TvBody", "MetalPainted", new Color(0.09f, 0.09f, 0.1f), 1f, 1.0f, 0.2f);
            mPaper = Lit("Paper", null, new Color(0.72f, 0.72f, 0.68f), 1f, 0.15f);
            mSticky = Lit("Sticky", null, new Color(0.93f, 0.82f, 0.32f), 1f, 0.2f);
            mBlack = Lit("BlackRecess", null, new Color(0.02f, 0.02f, 0.02f), 1f, 0.5f);
            mPanelLight = Emissive("PanelLight", new Color(0.9f, 0.9f, 0.88f), new Color(1f, 0.97f, 0.9f) * 2.2f);
            mLedGreen = Emissive("LedGreen", new Color(0.1f, 0.3f, 0.1f), new Color(0.2f, 1f, 0.3f) * 4f);
            mLedRed = Emissive("LedRed", new Color(0.3f, 0.05f, 0.05f), new Color(1f, 0.1f, 0.05f) * 0.3f);
            mCloth = Lit("Cloth", "PartitionFabric", new Color(0.12f, 0.13f, 0.15f), 0.4f, 0.4f, 1f);
            mSkin = Lit("Skin", null, new Color(0.55f, 0.42f, 0.35f), 1f, 0.35f);
            mHair = Lit("Hair", null, new Color(0.035f, 0.03f, 0.03f), 1f, 0.45f);
            mMug = Lit("Mug", null, new Color(0.58f, 0.16f, 0.12f), 1f, 0.85f);
            mPhone = Lit("PhonePlastic", "PlasticRough", new Color(0.46f, 0.45f, 0.42f), 0.5f, 0.6f, 0.3f);
            mMugInner = Lit("MugInner", null, new Color(0.8f, 0.78f, 0.73f), 1f, 0.88f);
            mLcd = Emissive("PhoneLcd", new Color(0.28f, 0.33f, 0.24f), new Color(0.35f, 0.45f, 0.25f) * 0.25f);
            mCoffee = Lit("Coffee", null, new Color(0.08f, 0.04f, 0.02f), 1f, 0.95f);
            mBlind = Lit("Blind", "PlasticRough", new Color(0.62f, 0.63f, 0.62f), 0.5f, 0.6f, 0.3f);
            mStreet = Emissive("StreetLight", new Color(0.05f, 0.07f, 0.1f), new Color(0.25f, 0.38f, 0.6f) * 0.9f);
            mCork = Lit("Cork", "CorkBoard", new Color(0.8f, 0.72f, 0.62f), 0.5f, 0.5f);
            mDoor = Lit("Door", "DoorMetal", new Color(0.7f, 0.72f, 0.7f), 1.0f, 0.9f);
            mConcrete = Lit("Concrete", "Concrete", new Color(0.6f, 0.6f, 0.6f), 2f, 0.7f);
            mPinRed = Lit("PinRed", null, new Color(0.7f, 0.06f, 0.05f), 1f, 0.7f);
            mScreenOff = Emissive("CrtIdleScreen", new Color(0.02f, 0.04f, 0.05f), new Color(0.03f, 0.18f, 0.2f) * 0.6f);
        }

        // ------------------------------------------------------------ 후처리

        internal static VolumeProfile MakeVolumeProfile(string path)
        {
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            T Add<T>() where T : VolumeComponent
            {
                var c = profile.Add<T>(true);
                c.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(c, profile);
                return c;
            }

            var tone = Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);
            var bloom = Add<Bloom>();
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.85f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(0.85f, 0.95f, 1f));
            var ca = Add<ColorAdjustments>();
            ca.postExposure.Override(0.1f);
            ca.contrast.Override(16f);
            ca.saturation.Override(-35f);
            ca.colorFilter.Override(new Color(0.94f, 0.99f, 1f));
            var wb = Add<WhiteBalance>();
            wb.temperature.Override(-10f);
            wb.tint.Override(4f);
            var lgg = Add<LiftGammaGain>();
            lgg.lift.Override(new Vector4(0.97f, 1.0f, 1.05f, 0f));
            var vig = Add<Vignette>();
            vig.intensity.Override(0.3f);
            vig.smoothness.Override(0.45f);
            var grain = Add<FilmGrain>();
            grain.type.Override(FilmGrainLookup.Medium2);
            grain.intensity.Override(0.2f);
            grain.response.Override(0.75f);
            var chroma = Add<ChromaticAberration>();
            chroma.intensity.Override(0.04f);
            var dof = Add<DepthOfField>();
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(5.5f);
            dof.gaussianEnd.Override(12f);
            dof.gaussianMaxRadius.Override(0.8f);
            EditorUtility.SetDirty(profile);
            return profile;
        }
    }
}
