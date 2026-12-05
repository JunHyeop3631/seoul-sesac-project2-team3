using System.Collections.Generic;
using System.Linq;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Game.Prototype.Editor
{
    // 개인 테스트 씬 '강한아_Test' 를 처음부터 만든다. 다시 실행하면 생성물을 지우고 새로 만든다.
    // 메뉴: Tools/Game/Prototype/Build Desk Scene
    public static class DeskSceneBuilder
    {
        const string Root = "Assets/_Prototype";
        const string Gen = Root + "/Generated";
        const string TexRoot = Root + "/Textures";
        const string MatRoot = Gen + "/Materials";
        const string MeshAsset = Gen + "/ProtoMeshes.asset";
        const string FontRoot = Root + "/Resources/Proto/Fonts";
        public const string ScenePath = Root + "/Scenes/강한아_Test.unity";
        const int UILayer = 5;

        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static Mesh meshContainer;
        static Mesh primSphere, primCapsule;

        // 재질
        static Material mCarpet, mWall, mCeiling, mFabric, mDesk, mBeige, mBeigeKey, mDarkPlastic, mMetal, mTrim, mTvBody,
            mPaper, mSticky, mBlack, mPanelLight, mLedGreen, mLedRed, mCloth, mSkin, mHair, mMug, mMugInner, mLcd, mPhone, mCoffee, mBlind, mStreet,
            mCork, mDoor, mConcrete, mPinRed, mScreenOff, mMonitorScreen, mTvScreen, mChair, mKeyGray, mKeyWell;
        static TMP_FontAsset kbFont;

        [MenuItem("Tools/Game/Prototype/Open Test Scene")]
        public static void OpenTestScene() => EditorSceneManager.OpenScene(ScenePath);

        [MenuItem("Tools/Game/Prototype/Build Desk Scene")]
        public static void BuildAll()
        {
            EnsureFolders();
            var font = MakeFont(Root + "/Fonts/Galmuri/Galmuri11.ttf", FontRoot + "/Galmuri11.asset");
            var bold = MakeFont(Root + "/Fonts/Galmuri/Galmuri11-Bold.ttf", FontRoot + "/Galmuri11-Bold.asset");
            if (font == null || bold == null)
            {
                // 글꼴을 못 읽은 채로 지으면 월드 글자가 전부 기본 영문 글꼴로 들어가 한글이 네모가 된다
                Debug.LogError("[DeskSceneBuilder] 글꼴 에셋을 읽지 못해 빌드를 멈춤. 에셋 가져오기가 끝난 뒤 다시 실행할 것.");
                return;
            }
            if (bold != null && font != null && (bold.fallbackFontAssetTable == null || !bold.fallbackFontAssetTable.Contains(font)))
            {
                bold.fallbackFontAssetTable = new List<TMP_FontAsset> { font };
                EditorUtility.SetDirty(bold);
            }
            ConfigureTextures();
            ResetMeshes();
            MakeMaterials();

            var monitorRt = MakeRt(Gen + "/MonitorRT.renderTexture", 1600, 1200);
            var tvRt = MakeRt(Gen + "/TvRT.renderTexture", 1280, 720);
            mMonitorScreen = ScreenMaterial("MonitorScreen", monitorRt, 0.03f, 0.13f, 600, 0.06f, 0.8f, 1.35f, 0.05f, 1f / 1600f);
            mTvScreen = ScreenMaterial("TvScreen", tvRt, 0f, 0.05f, 720, 0.06f, 0.25f, 1.5f, 0.03f, 1f / 1280f);
            var profile = MakeVolumeProfile(Gen + "/DeskVolume.asset");

            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // 새 씬을 열면 아무 씬도 안 쓰는 에셋이 메모리에서 내려가 글꼴 참조가 끊긴다. 다시 읽어 온다.
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontRoot + "/Galmuri11.asset");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontRoot + "/Galmuri11-Bold.asset");
            MakeMaterials();
            BuildScene(font, bold, monitorRt, tvRt, profile);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[DeskSceneBuilder] 완료: " + ScenePath);
        }

        // ------------------------------------------------------------ 준비

        static void EnsureFolders()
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

        static TMP_FontAsset MakeFont(string ttf, string path)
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

        static void ConfigureTextures()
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

        static void ResetMeshes()
        {
            meshes.Clear();
            AssetDatabase.DeleteAsset(MeshAsset);
            meshContainer = new Mesh { name = "_ProtoMeshes" };
            AssetDatabase.CreateAsset(meshContainer, MeshAsset);
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            primSphere = s.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(s);
            var c = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            primCapsule = c.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(c);
        }

        static Mesh Keep(Mesh m)
        {
            AssetDatabase.AddObjectToAsset(m, meshContainer);
            return m;
        }

        static Mesh Box(float x, float y, float z)
        {
            string key = $"box_{x:0.###}_{y:0.###}_{z:0.###}";
            if (meshes.TryGetValue(key, out var m)) return m;
            return meshes[key] = Keep(MeshKit.Box(new Vector3(x, y, z), key));
        }

        static RenderTexture MakeRt(string path, int w, int h)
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

        static Material ScreenMaterial(string name, Texture rt, float barrel, float scan, float scanCount, float mask, float bleed, float bright, float glare, float texelX)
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

        static void MakeMaterials()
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

        static VolumeProfile MakeVolumeProfile(string path)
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

        // ------------------------------------------------------------ 씬

        static GameObject Group(string name, Transform parent = null, Vector3 pos = default, Vector3 euler = default)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            return go;
        }

        static GameObject Part(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 euler = default, Vector3? scale = null, bool shadows = true)
        {
            var go = Group(name, parent, pos, euler);
            if (scale.HasValue) go.transform.localScale = scale.Value;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        static TextMeshPro WorldText(Transform parent, string text, TMP_FontAsset font, Vector3 pos, Vector3 euler, float height, Vector2 box, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = Group("Text", parent, pos, euler);
            var t = go.AddComponent<TextMeshPro>();
            t.font = font;
            t.text = text;
            t.fontSize = height * 10f;
            t.color = color;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.rectTransform.sizeDelta = box;
            return t;
        }

        static void BuildScene(TMP_FontAsset font, TMP_FontAsset bold, RenderTexture monitorRt, RenderTexture tvRt, VolumeProfile profile)
        {
            kbFont = font;
            // 환경
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.15f, 0.16f, 0.18f);
            var sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(RenderSettings.ambientLight);
            RenderSettings.ambientProbe = sh;
            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.03f;
            RenderSettings.fogColor = new Color(0.035f, 0.042f, 0.05f);
            RenderSettings.reflectionIntensity = 0.7f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;

            // 시스템
            var systems = Group("Systems");
            systems.AddComponent<ProtoGame>();
            systems.AddComponent<CallController>();
            systems.AddComponent<BossScript>();

            var room = Group("Room").transform;
            BuildShell(room, font, bold);
            var lights = Group("Lights").transform;
            BuildCeilingLights(lights);

            // 칸막이 줄. 플레이어는 A줄 가운데.
            var office = Group("Cubicles").transform;
            var heads = new List<Transform>();
            float[] xs = { -3.04f, -1.52f, 0f, 1.52f, 3.04f };
            float[] rows = { 0.55f, 2.0f, 4.4f };
            var seats = new Dictionary<(int, int), string>
            {
                { (0, 1), "03번" }, { (0, 3), "07번" },
                { (1, 0), "11번" }, { (1, 1), "14번" }, { (1, 2), "22번" },
                { (2, 1), "26번" }, { (2, 3), "31번" },
            };
            Transform playerCube = null;
            for (int r = 0; r < rows.Length; r++)
            for (int i = 0; i < xs.Length; i++)
            {
                bool player = r == 0 && i == 2;
                seats.TryGetValue((r, i), out var who);
                var cube = Cubicle(office, new Vector3(xs[i], 0, rows[r]), player, who, i == xs.Length - 1, r * 10 + i, font, heads);
                if (player) playerCube = cube;
            }

            // 플레이어 자리 소품
            var desk = playerCube;
            var crt = desk.Find("CRT");
            var screen = crt.Find("Screen");
            var phone = desk.Find("Phone");
            var screenCollider = screen.gameObject.AddComponent<MeshCollider>();
            screenCollider.sharedMesh = screen.GetComponent<MeshFilter>().sharedMesh;
            BuildPlayerClutter(desk, font, bold);

            // TV
            var tv = BuildTv(room);

            // 모니터 속 화면, TV 속 화면
            var monitorRig = Group("MonitorUIRig", null, new Vector3(0, -50, 0));
            var monitorCam = RigCamera(monitorRig.transform, monitorRt, new Color(0.137f, 0.278f, 0.29f));
            var desktopCanvas = RigCanvas(monitorRig.transform, monitorCam, "DesktopCanvas", 2f);
            desktopCanvas.AddComponent<GraphicRaycaster>();
            var desktop = desktopCanvas.AddComponent<Win98Desktop>();
            desktop.font = font;
            desktop.boldFont = bold;

            var tvRig = Group("TvUIRig", null, new Vector3(0, -80, 0));
            var tvCam = RigCamera(tvRig.transform, tvRt, Color.black);
            var tvCanvas = RigCanvas(tvRig.transform, tvCam, "TvCanvas");
            tvCanvas.AddComponent<LeaderboardTv>();

            // 카메라와 시점
            var screenCenter = screen.position;
            var cameraGo = Group("Main Camera", null, screenCenter + new Vector3(0, 0, -0.27f));
            cameraGo.tag = "MainCamera";
            var cam = cameraGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 40f;
            cam.fieldOfView = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = ~(1 << UILayer);
            cam.allowHDR = true;
            var camData = cameraGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.stopNaN = true;   // NaN 픽셀이 블룸으로 번지는 것 방지
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camData.antialiasingQuality = AntialiasingQuality.High;
            cameraGo.AddComponent<AudioListener>();

            var poses = Group("ViewPoses").transform;
            var eye = new Vector3(0f, 1.17f, -0.2f);
            var pMonitor = Group("Pose_Monitor", poses, screenCenter + new Vector3(0, 0, -0.245f)).transform;
            pMonitor.rotation = Quaternion.LookRotation(screenCenter - pMonitor.position);
            var pDesk = Group("Pose_Desk", poses, eye).transform;
            pDesk.rotation = Quaternion.LookRotation(screenCenter + new Vector3(0.05f, 0.16f, 0) - eye);
            var tvEye = eye + new Vector3(0.04f, -0.03f, 0.0f);
            var pTv = Group("Pose_Tv", poses, tvEye).transform;
            pTv.rotation = Quaternion.LookRotation(tv.screen.position - tvEye);

            var view = cameraGo.AddComponent<DeskView>();
            view.cam = cam;
            view.monitorPose = pMonitor;
            view.deskPose = pDesk;
            view.tvPose = pTv;

            var ms = screen.gameObject.AddComponent<MonitorScreen>();
            ms.viewCamera = cam;
            ms.screenCollider = screenCollider;
            ms.desktop = desktop;
            ms.barrel = 0.03f;
            ms.border = new Vector2(0.04f, 0.047f);

            // 소리
            var audioGo = Group("Audio");
            var audio = audioGo.AddComponent<ProtoAudio>();
            audio.phone = phone;
            audio.tv = tv.screen;
            audio.computer = crt;
            audio.coworkerSpots = heads.ToArray();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Audio" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                if (clip == null) continue;
                audio.clips.Add(new ProtoAudio.Entry { key = Path.GetFileNameWithoutExtension(p).ToLowerInvariant(), clip = clip, volume = 1f });
            }

            // 후처리 볼륨, 반사 프로브
            var volumeGo = Group("PostVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            volume.priority = 10;

            var probeGo = Group("ReflectionProbe", null, new Vector3(0, 1.4f, 2.2f));
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.size = new Vector3(10f, 2.8f, 9f);
            probe.boxProjection = true;
            probe.resolution = 128;
            probe.cullingMask = ~(1 << UILayer);
            probe.intensity = 0.8f;

            // 모니터 빛이 키보드와 책상에 비침
            var fill = Group("MonitorGlow", lights, screenCenter + new Vector3(0, -0.02f, -0.14f));
            var fl = fill.AddComponent<Light>();
            fl.type = LightType.Point;
            fl.color = new Color(0.62f, 0.86f, 0.9f);
            fl.intensity = 0.07f;
            fl.range = 0.7f;
            fl.shadows = LightShadows.None;
        }

        static Camera RigCamera(Transform rig, RenderTexture rt, Color clear)
        {
            var go = Group("Camera", rig);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 10f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = clear;
            cam.cullingMask = 1 << UILayer;
            cam.targetTexture = rt;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.antialiasing = AntialiasingMode.None;
            return cam;
        }

        static GameObject RigCanvas(Transform rig, Camera cam, string name, float scale = 1f)
        {
            var go = Group(name, rig);
            go.layer = UILayer;
            go.AddComponent<RectTransform>();
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            canvas.pixelPerfect = true;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = scale;
            return go;
        }

        // ------------------------------------------------------------ 방

        static void BuildShell(Transform room, TMP_FontAsset font, TMP_FontAsset bold)
        {
            const float x0 = -5f, x1 = 5f, z0 = -2.2f, z1 = 6.8f, h = 2.75f;
            float w = x1 - x0, d = z1 - z0, cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;

            Part("Floor", room, Box(w, 0.04f, d), mCarpet, new Vector3(cx, -0.02f, cz));
            var ceil = Part("Ceiling", room, Box(w, 0.04f, d), mCeiling, new Vector3(cx, h + 0.02f, cz), default, null, false);
            Part("Wall_Front", room, Box(w, h, 0.1f), mWall, new Vector3(cx, h / 2, z1 + 0.05f), default, null, false);
            Part("Wall_Back", room, Box(w, h, 0.1f), mWall, new Vector3(cx, h / 2, z0 - 0.05f), default, null, false);
            Part("Wall_Left", room, Box(0.1f, h, d), mWall, new Vector3(x0 - 0.05f, h / 2, cz), default, null, false);
            Part("Wall_Right", room, Box(0.1f, h, d), mWall, new Vector3(x1 + 0.05f, h / 2, cz), default, null, false);
            // 걸레받이
            Part("Base_Front", room, Box(w, 0.1f, 0.015f), mDarkPlastic, new Vector3(cx, 0.05f, z1 - 0.008f));
            Part("Base_Left", room, Box(0.015f, 0.1f, d), mDarkPlastic, new Vector3(x0 + 0.008f, 0.05f, cz));
            Part("Base_Right", room, Box(0.015f, 0.1f, d), mDarkPlastic, new Vector3(x1 - 0.008f, 0.05f, cz));

            // 왼쪽 벽 창문: 내린 블라인드 틈으로 가로등 빛이 샘
            foreach (float z in new[] { 1.0f, 4.1f })
            {
                var win = Group("Window", room, new Vector3(x0 + 0.02f, 1.55f, z), new Vector3(0, -90, 0)).transform;
                Part("Frame", win, Box(1.7f, 1.4f, 0.03f), mTrim, new Vector3(0, 0, 0.01f));
                Part("Street", win, Box(1.6f, 1.3f, 0.01f), mStreet, new Vector3(0, 0, -0.005f), default, null, false);
                var slats = new List<(Vector3, Vector3)>();
                for (int i = 0; i < 30; i++) slats.Add((new Vector3(0, 0.63f - i * 0.0435f, 0), new Vector3(1.62f, 0.036f, 0.004f)));
                var slatMesh = Keep(MeshKit.Boxes(slats, "Blinds"));
                Part("Blinds", win, slatMesh, mBlind, new Vector3(0, 0, -0.03f), new Vector3(0, 0, 0), null, true);
                Part("Rail", win, Box(1.7f, 0.05f, 0.05f), mBlind, new Vector3(0, 0.69f, -0.03f));
            }

            // 앞벽: 게시판, 표어, 시계
            var front = Group("FrontWall", room, new Vector3(0, 0, z1 - 0.02f)).transform;
            Part("Cork", front, Box(2.4f, 1.1f, 0.025f), mCork, new Vector3(-1.4f, 1.5f, 0));
            Part("CorkFrame", front, Box(2.48f, 1.18f, 0.015f), mTrim, new Vector3(-1.4f, 1.5f, 0.01f));
            var rnd = new System.Random(7);
            for (int i = 0; i < 9; i++)
            {
                float px = -2.4f + (i % 5) * 0.46f + (float)rnd.NextDouble() * 0.08f;
                float py = 1.78f - (i / 5) * 0.52f - (float)rnd.NextDouble() * 0.06f;
                float rz = ((float)rnd.NextDouble() - 0.5f) * 8f;
                Part("Sheet", front, Box(0.21f, 0.297f, 0.002f), mPaper, new Vector3(px, py, -0.015f), new Vector3(0, 0, rz));
                Part("Pin", front, primSphere, mPinRed, new Vector3(px, py + 0.12f, -0.02f), default, Vector3.one * 0.014f);
            }
            Part("Banner", front, Box(2.8f, 0.36f, 0.004f), mPaper, new Vector3(1.55f, 2.2f, -0.01f));
            WorldText(front, "오늘도 목표 달성", bold ?? font, new Vector3(1.55f, 2.2f, -0.016f), Vector3.zero, 0.2f, new Vector2(2.7f, 0.3f), new Color(0.55f, 0.08f, 0.06f));
            var clock = Group("Clock", front, new Vector3(1.55f, 1.62f, -0.02f), new Vector3(-90, 0, 0)).transform;
            Part("Rim", clock, Keep(MeshKit.Cylinder(0.17f, 0.04f, 32, "ClockRim")), mDarkPlastic, Vector3.zero);
            Part("Face", clock, Keep(MeshKit.Cylinder(0.155f, 0.042f, 32, "ClockFace")), mPaper, Vector3.zero);
            Part("Hour", clock, Box(0.012f, 0.005f, 0.08f), mBlack, new Vector3(0.02f, 0.046f, 0.03f), new Vector3(0, -30, 0));
            Part("Minute", clock, Box(0.008f, 0.005f, 0.12f), mBlack, new Vector3(-0.0f, 0.047f, 0.06f), new Vector3(0, 5, 0));

            // 오른쪽 벽: 철문, 서류함
            var door = Group("Door", room, new Vector3(x1 - 0.03f, 0, 5.4f), new Vector3(0, 90, 0)).transform;
            Part("Leaf", door, Box(0.95f, 2.1f, 0.05f), mDoor, new Vector3(0, 1.05f, 0));
            Part("FrameL", door, Box(0.06f, 2.16f, 0.08f), mMetal, new Vector3(-0.5f, 1.08f, 0));
            Part("FrameR", door, Box(0.06f, 2.16f, 0.08f), mMetal, new Vector3(0.5f, 1.08f, 0));
            Part("FrameT", door, Box(1.06f, 0.06f, 0.08f), mMetal, new Vector3(0, 2.16f, 0));
            Part("Handle", door, Box(0.14f, 0.025f, 0.04f), mTrim, new Vector3(0.33f, 1.0f, -0.05f));
            for (int i = 0; i < 3; i++)
            {
                var cab = Group("Cabinet", room, new Vector3(x1 - 0.33f, 0, 1.2f + i * 0.5f), new Vector3(0, 90, 0)).transform;
                Part("Body", cab, Box(0.47f, 1.32f, 0.62f), mMetal, new Vector3(0, 0.66f, 0));
                for (int k = 0; k < 4; k++)
                {
                    Part("Drawer", cab, Box(0.43f, 0.29f, 0.01f), mMetal, new Vector3(0, 0.18f + k * 0.32f, -0.315f));
                    Part("Pull", cab, Box(0.12f, 0.02f, 0.025f), mTrim, new Vector3(0, 0.27f + k * 0.32f, -0.33f));
                }
            }
            // 기둥
            Part("Pillar", room, Box(0.5f, h, 0.5f), mConcrete, new Vector3(-4.2f, h / 2, 2.9f));
        }

        static void BuildCeilingLights(Transform parent)
        {
            float[] xs = { -2.6f, 0.2f, 3.0f };
            float[] zs = { 0.35f, 3.0f, 5.6f };
            for (int i = 0; i < 3; i++)
            for (int k = 0; k < 3; k++)
            {
                var pos = new Vector3(xs[i], 2.735f, zs[k]);
                bool dead = (i == 0 && k == 0) || (i == 1 && k == 2);
                bool unstable = i == 0 && k == 1;
                bool main = i == 1 && k == 0;
                var g = Group("CeilingLight", parent, pos).transform;
                Part("Housing", g, Box(0.64f, 0.03f, 1.24f), mTrim, new Vector3(0, 0.01f, 0), default, null, false);
                var panel = Part("Panel", g, Box(0.58f, 0.012f, 1.18f), dead ? mPaper : mPanelLight, new Vector3(0, -0.01f, 0), default, null, false);
                if (dead) continue;
                var lgo = Group("Spot", g, new Vector3(0, -0.05f, 0), new Vector3(90, 0, 0));
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Spot;
                l.spotAngle = 140f;
                l.innerSpotAngle = 70f;
                l.range = 6.5f;
                l.intensity = main ? 2.6f : 4.2f;
                l.color = new Color(0.93f, 0.96f, 1f);
                l.shadows = main || unstable ? LightShadows.Soft : LightShadows.None;
                l.shadowStrength = 0.85f;
                l.shadowNearPlane = 0.1f;
                var f = g.gameObject.AddComponent<FluorescentFlicker>();
                f.lamp = l;
                f.panel = panel.GetComponent<Renderer>();
                f.unstable = unstable;
            }
        }

        // ------------------------------------------------------------ 칸막이 한 칸

        static Transform Cubicle(Transform parent, Vector3 o, bool player, string worker, bool lastInRow, int seed, TMP_FontAsset font, List<Transform> heads)
        {
            var cube = Group(player ? "PlayerDesk" : "Cubicle", parent, o).transform;
            var rnd = new System.Random(seed * 31 + 5);
            Part("DeskTop", cube, Box(1.4f, 0.03f, 0.75f), mDesk, new Vector3(0, 0.735f, 0));
            Part("DeskEdge", cube, Box(1.4f, 0.03f, 0.012f), mDarkPlastic, new Vector3(0, 0.735f, -0.38f));
            Part("SideL", cube, Box(0.03f, 0.72f, 0.7f), mMetal, new Vector3(-0.68f, 0.36f, 0));
            Part("SideR", cube, Box(0.03f, 0.72f, 0.7f), mMetal, new Vector3(0.68f, 0.36f, 0));
            Part("Modesty", cube, Box(1.33f, 0.4f, 0.02f), mMetal, new Vector3(0, 0.5f, 0.33f));

            Part("PartFront", cube, Box(1.52f, 1.15f, 0.05f), mFabric, new Vector3(0, 0.575f, 0.41f));
            Part("TrimFront", cube, Box(1.54f, 0.03f, 0.07f), mTrim, new Vector3(0, 1.165f, 0.41f));
            Part("PartLeft", cube, Box(0.05f, 1.25f, 1.25f), mFabric, new Vector3(-0.76f, 0.625f, -0.2f));
            Part("TrimLeft", cube, Box(0.07f, 0.03f, 1.27f), mTrim, new Vector3(-0.76f, 1.265f, -0.2f));
            if (lastInRow)
            {
                Part("PartRight", cube, Box(0.05f, 1.25f, 1.25f), mFabric, new Vector3(0.76f, 0.625f, -0.2f));
                Part("TrimRight", cube, Box(0.07f, 0.03f, 1.27f), mTrim, new Vector3(0.76f, 1.265f, -0.2f));
            }

            bool occupied = player || !string.IsNullOrEmpty(worker);
            Crt(cube, new Vector3(0, 0.75f, 0.12f), player, occupied);
            Keyboard(cube, new Vector3(0, 0.75f, -0.19f), player, player ? kbFont : null);
            Part("MousePad", cube, Box(0.21f, 0.003f, 0.18f), mDarkPlastic, new Vector3(0.355f, 0.7515f, -0.16f));
            Mouse(cube, new Vector3(0.355f, 0.753f, -0.17f), -8f);
            Phone(cube, new Vector3(-0.47f, 0.75f, -0.02f), player);

            if (!player && string.IsNullOrEmpty(worker))
            {
                Chair(cube, new Vector3(((float)rnd.NextDouble() - 0.5f) * 0.1f, 0, -0.62f), ((float)rnd.NextDouble() - 0.5f) * 30f);
                // 종이 더미
                Part("Papers", cube, Box(0.22f, 0.02f, 0.3f), mPaper, new Vector3(0.5f, 0.76f, 0.1f), new Vector3(0, (float)rnd.NextDouble() * 20f - 10f, 0));
            }
            if (!string.IsNullOrEmpty(worker))
            {
                var head = Coworker(cube, new Vector3(0, 0, -0.6f), seed);
                heads.Add(head);
                // 칸막이 위 사번 명패
                Part("Plate", cube, Box(0.16f, 0.05f, 0.005f), mPaper, new Vector3(0.55f, 1.1f, 0.38f));
            }
            if (player)
            {
                Part("Plate", cube, Box(0.16f, 0.05f, 0.005f), mPaper, new Vector3(0.55f, 1.1f, 0.38f));
                WorldText(cube, "19", font, new Vector3(0.55f, 1.1f, 0.376f), Vector3.zero, 0.035f, new Vector2(0.15f, 0.05f), new Color(0.1f, 0.1f, 0.1f));
            }
            return cube;
        }

        // 90년대 베이지 15인치 CRT. 사진 기준: 두꺼운 베젤, 둥근 모서리, 유리 쪽으로 기울어진 안쪽 테두리,
        // 화면보다 작은 영상(셰이더가 검은 관 테두리를 그림), 턱의 버튼 줄과 사각 전원 버튼, 둥근 회전 받침.
        public const float CrtFrontZ = -0.20f;

        static void Crt(Transform parent, Vector3 pos, bool player, bool on)
        {
            var c = Group("CRT", parent, pos).transform;
            const float fz = CrtFrontZ, W = 0.40f, H = 0.343f, yb = 0.05f, gw = 0.306f, gh = 0.233f, yg = 0.23f;
            const float cyO = yb + H / 2;

            Vector3 Radial(Vector3 p, float zBias) => new Vector3(p.x, p.y - cyO, 0).normalized + new Vector3(0, 0, zBias);

            // 받침: 납작한 원판, 볼록한 윗면, 회전 목
            Part("StandBase", c, Keep(MeshKit.Cylinder(0.12f, 0.012f, 40, "CrtStandBase", 0.113f)), mBeige, new Vector3(0, 0, -0.09f));
            Part("StandDome", c, Keep(MeshKit.Cylinder(0.113f, 0.013f, 40, "CrtStandDome", 0.08f)), mBeige, new Vector3(0, 0.012f, -0.09f));
            Part("StandNeck", c, Keep(MeshKit.Cylinder(0.055f, 0.026f, 32, "CrtStandNeck", 0.062f)), mBeige, new Vector3(0, 0.025f, -0.1f));

            // 앞 껍데기 옆면과 둥근 앞 모서리
            var shell = Keep(MeshKit.Loft(new[]
            {
                MeshKit.RoundRect(W - 0.012f, H - 0.012f, 0.028f, 0, cyO, fz + 0.075f),
                MeshKit.RoundRect(W, H, 0.03f, 0, cyO, fz + 0.012f),
                MeshKit.RoundRect(W - 0.004f, H - 0.004f, 0.028f, 0, cyO, fz + 0.004f),
                MeshKit.RoundRect(W - 0.012f, H - 0.012f, 0.024f, 0, cyO, fz + 0.0008f),
                MeshKit.RoundRect(W - 0.02f, H - 0.02f, 0.02f, 0, cyO, fz),
            }, p => Radial(p, -0.5f), "CrtShell"));
            Part("Shell", c, shell, mBeige, Vector3.zero);

            // 앞면(평평), 화면 둘레 턱과 유리 쪽으로 기운 안쪽 테두리
            var face = Keep(MeshKit.Loft(new[]
            {
                MeshKit.RoundRect(W - 0.02f, H - 0.02f, 0.02f, 0, cyO, fz),
                MeshKit.RoundRect(gw + 0.034f, gh + 0.034f, 0.016f, 0, yg, fz),
            }, p => Vector3.back, "CrtFace"));
            Part("Face", c, face, mBeige, Vector3.zero);
            var bevel = Keep(MeshKit.Loft(new[]
            {
                MeshKit.RoundRect(gw + 0.034f, gh + 0.034f, 0.016f, 0, yg, fz),
                MeshKit.RoundRect(gw + 0.030f, gh + 0.030f, 0.014f, 0, yg, fz + 0.002f),
                MeshKit.RoundRect(gw + 0.026f, gh + 0.026f, 0.013f, 0, yg, fz + 0.0045f),
                MeshKit.RoundRect(gw + 0.002f, gh + 0.002f, 0.008f, 0, yg, fz + 0.026f),
            }, p => Vector3.back, "CrtBevel"));
            Part("Bevel", c, bevel, mBeige, Vector3.zero);

            // 앞 껍데기와 뒤 몸통 사이 이음새, 뒤로 갈수록 좁아지는 몸통
            var seam = Keep(MeshKit.Loft(new[]
            {
                MeshKit.RoundRect(W - 0.012f, H - 0.012f, 0.028f, 0, cyO, fz + 0.075f),
                MeshKit.RoundRect(W - 0.026f, H - 0.026f, 0.024f, 0, cyO, fz + 0.075f),
            }, p => Vector3.forward, "CrtSeam"));
            Part("Seam", c, seam, mDarkPlastic, Vector3.zero);
            var body = Keep(MeshKit.Loft(new[]
            {
                MeshKit.RoundRect(W - 0.026f, H - 0.026f, 0.024f, 0, cyO, fz + 0.075f),
                MeshKit.RoundRect(W - 0.03f, H - 0.03f, 0.026f, 0, cyO, fz + 0.09f),
                MeshKit.RoundRect(0.34f, 0.29f, 0.035f, 0, cyO + 0.008f, fz + 0.17f),
                MeshKit.RoundRect(0.25f, 0.215f, 0.04f, 0, cyO + 0.015f, fz + 0.35f),
            }, p => Radial(p, 0.3f), "CrtBody", Vector3.forward));
            Part("Body", c, body, mBeige, Vector3.zero);
            // 윗면 뒤쪽 환풍구
            for (int i = 0; i < 7; i++)
                Part("Vent", c, Box(0.16f, 0.002f, 0.006f), mDarkPlastic, new Vector3(0, cyO + 0.148f - i * 0.0085f, fz + 0.2f + i * 0.02f), new Vector3(-22, 0, 0), null, false);

            // 유리. 영상은 셰이더가 안쪽에만 그리고 둘레는 검은 관 유리로 남긴다.
            var screenMesh = Keep(MeshKit.CurvedScreen(gw, gh, 0.007f, 24, 18, "CrtScreen"));
            var mat = player ? mMonitorScreen : (on ? mScreenOff : mBlack);
            Part("Screen", c, screenMesh, mat, new Vector3(0, yg, fz + 0.026f), default, null, false);

            // 턱: 둥근 버튼 네 개, 가운데 타원 버튼, 다시 네 개, 그리고 표시등과 사각 전원 버튼
            float chin = (yb + (yg - gh / 2 - 0.017f)) / 2f;
            var btn = Keep(MeshKit.Disc(0.0045f, 0.0032f, 16, "CrtButton"));
            float[] xs = { -0.072f, -0.06f, -0.048f, -0.036f, 0.004f, 0.016f, 0.028f, 0.04f };
            foreach (var x in xs) Part("Btn", c, btn, mMetal, new Vector3(x, chin, fz), default, null, false);
            Part("BtnOval", c, btn, mMetal, new Vector3(-0.016f, chin, fz), default, new Vector3(2.4f, 1f, 1f), false);
            var led = Keep(MeshKit.Disc(0.0016f, 0.001f, 10, "CrtLed"));
            Part("Led", c, led, on ? mLedGreen : mBlack, new Vector3(0.085f, chin, fz), default, null, false);
            Part("PowerRing", c, Box(0.018f, 0.018f, 0.0012f), mDarkPlastic, new Vector3(0.11f, chin, fz - 0.0004f), default, null, false);
            Part("Power", c, Box(0.0145f, 0.0145f, 0.004f), mBeigeKey, new Vector3(0.11f, chin, fz - 0.0018f), default, null, false);
        }

        // ------------------------------------------------------------ 키보드와 마우스 (90년대 베이지 104키, 볼 마우스)

        const float KeyU = 0.019f, KbW = 0.462f, KbD = 0.178f, KbFrontH = 0.016f, KbBackH = 0.034f;
        static float KbSlope => Mathf.Atan2(KbBackH - KbFrontH, KbD) * Mathf.Rad2Deg;
        static float KbTop(float z) => Mathf.Lerp(KbFrontH, KbBackH, (z + KbD / 2) / KbD);

        struct KeyDef { public float x, z, w, d; public bool mod; public string a, b; }

        static Mesh Cached(string key, System.Func<Mesh> make)
        {
            if (meshes.TryGetValue(key, out var m)) return m;
            return meshes[key] = Keep(make());
        }

        // 키 배열. x 는 왼쪽 끝 기준 u, z 는 키보드 중심 기준 미터(+Z 가 모니터 쪽).
        static List<KeyDef> KeyLayout()
        {
            var list = new List<KeyDef>();
            float x0 = -23f * KeyU / 2f;
            float zF = 0.062f, z1 = zF - 1.4f * KeyU, z2 = z1 - KeyU, z3 = z2 - KeyU, z4 = z3 - KeyU, z5 = z4 - KeyU;
            void K(float u, float z, float w, string a, bool mod = false, string b = null, float d = 1f, float zOff = 0f)
                => list.Add(new KeyDef { x = x0 + (u + w / 2f) * KeyU, z = z + zOff, w = w, d = d, mod = mod, a = a, b = b });

            // 펑션 줄
            K(0, zF, 1, "Esc", true);
            for (int i = 0; i < 4; i++) K(2 + i, zF, 1, "F" + (i + 1));
            for (int i = 0; i < 4; i++) K(6.5f + i, zF, 1, "F" + (i + 5));
            for (int i = 0; i < 4; i++) K(11 + i, zF, 1, "F" + (i + 9));
            K(15.5f, zF, 1, "Prt", true); K(16.5f, zF, 1, "Scr", true); K(17.5f, zF, 1, "Pau", true);

            // 숫자 줄
            string[] num = { "`", "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=" };
            for (int i = 0; i < num.Length; i++) K(i, z1, 1, num[i]);
            K(13, z1, 2, "Back", true);
            // 윗줄
            K(0, z2, 1.5f, "Tab", true);
            string[] q = { "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "[", "]" };
            string[] qh = { "ㅂ", "ㅈ", "ㄷ", "ㄱ", "ㅅ", "ㅛ", "ㅕ", "ㅑ", "ㅐ", "ㅔ", null, null };
            for (int i = 0; i < q.Length; i++) K(1.5f + i, z2, 1, q[i], false, qh[i]);
            K(13.5f, z2, 1.5f, "\\", false);
            // 가운데 줄
            K(0, z3, 1.75f, "Caps", true);
            string[] a = { "A", "S", "D", "F", "G", "H", "J", "K", "L", ";", "'" };
            string[] ah = { "ㅁ", "ㄴ", "ㅇ", "ㄹ", "ㅎ", "ㅗ", "ㅓ", "ㅏ", "ㅣ", null, null };
            for (int i = 0; i < a.Length; i++) K(1.75f + i, z3, 1, a[i], false, ah[i]);
            K(12.75f, z3, 2.25f, "Enter", true);
            // 아랫줄
            K(0, z4, 2.25f, "Shift", true);
            string[] zr = { "Z", "X", "C", "V", "B", "N", "M", ",", ".", "/" };
            string[] zh = { "ㅋ", "ㅌ", "ㅊ", "ㅍ", "ㅠ", "ㅜ", "ㅡ", null, null, null };
            for (int i = 0; i < zr.Length; i++) K(2.25f + i, z4, 1, zr[i], false, zh[i]);
            K(12.25f, z4, 2.75f, "Shift", true);
            // 맨 아랫줄
            float u = 0;
            foreach (var (w, l) in new[] { (1.25f, "Ctrl"), (1.25f, "Win"), (1.25f, "Alt"), (6.25f, ""), (1.25f, "한/영"), (1.25f, "Win"), (1.25f, "Menu"), (1.25f, "한자") })
            {
                K(u, z5, w, l, l != "");
                u += w;
            }
            // 편집키와 방향키
            K(15.5f, z1, 1, "Ins", true); K(16.5f, z1, 1, "Home", true); K(17.5f, z1, 1, "PgUp", true);
            K(15.5f, z2, 1, "Del", true); K(16.5f, z2, 1, "End", true); K(17.5f, z2, 1, "PgDn", true);
            K(16.5f, z4, 1, "↑", true);
            K(15.5f, z5, 1, "←", true); K(16.5f, z5, 1, "↓", true); K(17.5f, z5, 1, "→", true);
            // 숫자 패드
            K(19, z1, 1, "Num", true); K(20, z1, 1, "/", true); K(21, z1, 1, "*", true); K(22, z1, 1, "-", true);
            K(19, z2, 1, "7"); K(20, z2, 1, "8"); K(21, z2, 1, "9");
            K(22, z2, 1, "+", true, null, 2f, -KeyU / 2f);
            K(19, z3, 1, "4"); K(20, z3, 1, "5"); K(21, z3, 1, "6");
            K(19, z4, 1, "1"); K(20, z4, 1, "2"); K(21, z4, 1, "3");
            K(22, z4, 1, "Ent", true, null, 2f, -KeyU / 2f);
            K(19, z5, 2, "0"); K(21, z5, 1, ".");
            return list;
        }

        // 위가 좁고 살짝 뒤로 치우친 키캡 하나 (바닥이 y=0)
        static Mesh KeyCap(float w, float d)
        {
            float bw = w * KeyU - 0.0018f, bd = d * KeyU - 0.0018f, h = 0.0085f;
            var f = MeshKit.Frustum(new Vector2(bw, bd), new Vector2(bw - 0.0042f, bd - 0.0048f), h, new Vector2(0, -0.0006f), "Cap");
            return MeshKit.Combine(new[] { (f, Matrix4x4.Rotate(Quaternion.Euler(-90, 0, 0))) }, "Cap");
        }

        static Mesh KeysMesh(bool mod)
        {
            var parts = new List<(Mesh, Matrix4x4)>();
            var capCache = new Dictionary<string, Mesh>();
            var tilt = Quaternion.Euler(-KbSlope, 0, 0);
            foreach (var k in KeyLayout())
            {
                if (k.mod != mod) continue;
                string ck = k.w + "x" + k.d;
                if (!capCache.TryGetValue(ck, out var cap)) capCache[ck] = cap = KeyCap(k.w, k.d);
                parts.Add((cap, Matrix4x4.TRS(new Vector3(k.x, KbTop(k.z) + 0.0012f, k.z), tilt, Vector3.one)));
            }
            return MeshKit.Combine(parts, mod ? "KeysMod" : "KeysAlpha");
        }

        static Mesh KeyboardBody()
            => WedgeBody(KbW, KbD, KbFrontH, KbBackH, 0.016f, "KeyboardBody");

        // 바닥은 평평하고 윗면은 뒤(+Z)로 갈수록 높아지는 둥근 상자. 모서리는 살짝 굴린다.
        static Mesh WedgeBody(float w, float d, float hF, float hB, float r, string name)
        {
            float Top(float z) => Mathf.Lerp(hF, hB, (z + d / 2) / d);
            Vector3[] Ring(float rw, float rd, float rr, System.Func<float, float> y)
            {
                var pts = MeshKit.RoundRect(rw, rd, rr, 0, 0, 0, 6);
                for (int i = 0; i < pts.Length; i++) pts[i] = new Vector3(pts[i].x, y(pts[i].y), pts[i].y);
                return pts;
            }
            float slope = Mathf.Atan2(hB - hF, d) * Mathf.Rad2Deg;
            var slopeN = Quaternion.Euler(-slope, 0, 0) * Vector3.up;
            return MeshKit.Loft(new[]
            {
                Ring(w - 0.008f, d - 0.008f, r - 0.004f, z => 0f),
                Ring(w, d, r, z => 0.004f),
                Ring(w, d, r, z => Top(z) - 0.004f),
                Ring(w - 0.003f, d - 0.003f, r - 0.0015f, z => Top(z) - 0.0008f),
                Ring(w - 0.008f, d - 0.008f, r - 0.004f, z => Top(z)),
            }, p => new Vector3(p.x, 0.15f, p.z * w / d), name, slopeN);
        }

        // 키가 박힌 오목한 판. 키 사이 틈이 어둡게 보이게 한다.
        static void KeyWell(Transform k, float u0, float u1, float zBack, float zFront)
        {
            float x0 = -23f * KeyU / 2f;
            float cx = x0 + (u0 + u1) / 2f * KeyU, w = (u1 - u0) * KeyU + 0.003f;
            float cz = (zBack + zFront) / 2f, d = zBack - zFront + 0.003f;
            Part("Well", k, Box(w, 0.002f, d), mKeyWell, new Vector3(cx, KbTop(cz) + 0.0002f, cz), new Vector3(-KbSlope, 0, 0), null, false);
        }

        static void Keyboard(Transform parent, Vector3 pos, bool legends, TMP_FontAsset font)
        {
            var k = Group("Keyboard", parent, pos).transform;
            Part("Body", k, Cached("kb_body", KeyboardBody), mBeige, Vector3.zero);
            float zF = 0.062f, z1 = zF - 1.4f * KeyU, z5 = z1 - 4 * KeyU, h = KeyU / 2f;
            KeyWell(k, 0, 15, zF + h, zF - h);
            KeyWell(k, 15.5f, 18.5f, zF + h, zF - h);
            KeyWell(k, 0, 15, z1 + h, z5 - h);
            KeyWell(k, 15.5f, 18.5f, z1 + h, z5 - h);
            KeyWell(k, 19, 23, z1 + h, z5 - h);
            Part("KeysAlpha", k, Cached("kb_alpha", () => KeysMesh(false)), mBeigeKey, Vector3.zero);
            Part("KeysMod", k, Cached("kb_mod", () => KeysMesh(true)), mKeyGray, Vector3.zero);
            // 숫자 패드 위 표시등 세 개 (Num Lock 만 켜짐)
            float x0 = -23f * KeyU / 2f;
            for (int i = 0; i < 3; i++)
            {
                var lx = x0 + (19.5f + i) * KeyU;
                Part("LedWindow", k, Box(0.007f, 0.001f, 0.004f), mBlack, new Vector3(lx, KbTop(zF) + 0.0006f, zF), new Vector3(-KbSlope, 0, 0), null, false);
                Part("Led", k, Box(0.004f, 0.0012f, 0.0022f), i == 0 ? mLedGreen : mBlack, new Vector3(lx, KbTop(zF) + 0.0009f, zF), new Vector3(-KbSlope, 0, 0), null, false);
            }
            // 뒤쪽 케이블
            Cable(k, new[] { new Vector3(0.0f, 0.012f, KbD / 2f), new Vector3(0.01f, 0.003f, KbD / 2f + 0.04f), new Vector3(0.06f, 0.003f, KbD / 2f + 0.14f), new Vector3(0.16f, 0.003f, KbD / 2f + 0.32f) });

            if (!legends || font == null) return;
            var tilt = new Vector3(90f - KbSlope, 0, 0);
            var ink = new Color(0.2f, 0.2f, 0.22f);
            var hangul = new Color(0.45f, 0.18f, 0.16f);
            foreach (var key in KeyLayout())
            {
                if (string.IsNullOrEmpty(key.a)) continue;
                float top = KbTop(key.z) + 0.0012f + 0.0086f;
                float tw = key.w * KeyU - 0.006f, td = key.d * KeyU - 0.007f;
                bool small = key.a.Length > 1;
                var t = WorldText(k, key.a, font, new Vector3(key.x, top, key.z), tilt, small ? 0.0032f : 0.0048f, new Vector2(tw, td), ink,
                    key.b != null ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Center);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.overflowMode = TextOverflowModes.Overflow;
                if (key.b != null)
                {
                    var hb = WorldText(k, key.b, font, new Vector3(key.x, top, key.z), tilt, 0.0042f, new Vector2(tw, td), hangul, TextAlignmentOptions.BottomRight);
                    hb.textWrappingMode = TextWrappingModes.NoWrap;
                }
            }
        }

        static void Cable(Transform parent, Vector3[] pts)
        {
            var go = Group("Cable", parent).transform;
            var lr = go.gameObject.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.widthMultiplier = 0.0035f;
            lr.sharedMaterial = mKeyGray;
            lr.numCapVertices = 2;
            lr.shadowCastingMode = ShadowCastingMode.On;
            var smooth = new List<Vector3>();
            for (int i = 0; i < pts.Length - 1; i++)
            for (int s = 0; s < 8; s++)
            {
                var p0 = pts[Mathf.Max(0, i - 1)]; var p1 = pts[i]; var p2 = pts[i + 1]; var p3 = pts[Mathf.Min(pts.Length - 1, i + 2)];
                float t = s / 8f, t2 = t * t, t3 = t2 * t;
                smooth.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
            }
            smooth.Add(pts[pts.Length - 1]);
            lr.positionCount = smooth.Count;
            lr.SetPositions(smooth.ToArray());
        }

        // 마우스: 뒤가 불룩한 달걀형 몸체, 앞쪽 위에 회색 버튼 두 개, 앞으로 나가는 케이블. +Z 가 버튼 쪽.
        const float MouseL = 0.112f, MouseW = 0.062f, MouseH = 0.035f;

        static float MouseHalfW(float s) => MouseW / 2f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(s))), 0.42f) * (1f - 0.1f * s);
        static float MouseHt(float s) => MouseH * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(s))), 0.6f) * (1f - 0.38f * Mathf.Max(0f, s - 0.42f));

        static Vector3 MousePoint(float s, float ang, float grow)
        {
            float w = MouseHalfW(s) + grow, h = MouseHt(s) + grow;
            float sn = Mathf.Sin(ang);
            float y = sn > 0f ? h * Mathf.Pow(sn, 0.85f) : 0f;
            return new Vector3(w * Mathf.Cos(ang), y, -MouseL / 2f + s * MouseL);
        }

        static Mesh MouseShell(float s0, float s1, float a0, float a1, float grow, bool closed, int rings, int seg, string name)
        {
            var list = new List<Vector3[]>();
            for (int j = 0; j <= rings; j++)
            {
                float s = Mathf.Lerp(s0, s1, j / (float)rings);
                var ring = new Vector3[closed ? seg : seg + 1];
                for (int i = 0; i < ring.Length; i++)
                    ring[i] = MousePoint(s, Mathf.Lerp(a0, a1, i / (float)(closed ? seg : seg)), grow);
                list.Add(ring);
            }
            return MeshKit.Loft(list, p => new Vector3(p.x, p.y - MouseH * 0.3f, p.z * 0.6f), name, null, closed);
        }

        static void Mouse(Transform parent, Vector3 pos, float yaw)
        {
            var m = Group("Mouse", parent, pos, new Vector3(0, yaw, 0)).transform;
            Part("Body", m, Cached("mouse_body", () => MouseShell(0f, 1f, 0f, Mathf.PI * 2f, 0f, true, 28, 32, "MouseBody")), mBeige, Vector3.zero);
            // 왼쪽, 오른쪽 버튼 (가운데에 틈)
            Part("BtnL", m, Cached("mouse_btn_l", () => MouseShell(0.56f, 0.995f, Mathf.PI * 0.52f, Mathf.PI * 0.9f, 0.0007f, false, 12, 10, "MouseBtnL")), mKeyGray, Vector3.zero);
            Part("BtnR", m, Cached("mouse_btn_r", () => MouseShell(0.56f, 0.995f, Mathf.PI * 0.1f, Mathf.PI * 0.48f, 0.0007f, false, 12, 10, "MouseBtnR")), mKeyGray, Vector3.zero);
            Cable(m, new[] { new Vector3(0, 0.006f, MouseL / 2f), new Vector3(0, 0.003f, MouseL / 2f + 0.05f), new Vector3(-0.04f, 0.003f, MouseL / 2f + 0.16f), new Vector3(-0.12f, 0.003f, MouseL / 2f + 0.3f) });
        }

        // 90년대 사무실 전화기: 뒤가 높은 쐐기형 몸체, 왼쪽 받침대에 길게 누운 수화기, 오른쪽에 액정과 버튼, 꼬인 줄.
        // -Z 가 앉은 사람 쪽.
        const float PhW = 0.19f, PhD = 0.2f, PhFrontH = 0.03f, PhBackH = 0.068f;
        static float PhSlope => Mathf.Atan2(PhBackH - PhFrontH, PhD) * Mathf.Rad2Deg;
        static float PhTop(float z) => Mathf.Lerp(PhFrontH, PhBackH, (z + PhD / 2) / PhD);

        // 수화기 단면 크기. s 는 앞(입 쪽, 0)에서 뒤(귀 쪽, 1)까지.
        static float HsEnd(float s) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.1f, s)) + Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 0.9f, s));
        const float HsLen = 0.205f, HsTopY = 0.032f;

        static Vector3[] HandsetRing(float s, float shrink)
        {
            float e = HsEnd(s);
            float w = Mathf.Lerp(0.033f, 0.05f, e) - shrink, h = Mathf.Lerp(0.019f, 0.032f, e) - shrink;
            float z = -HsLen / 2f + s * HsLen;
            // 윗면은 평평하게 두고 귀, 입 부분만 아래로 불룩하게
            return MeshKit.RoundRect(w, h, Mathf.Min(w, h) * 0.45f, 0, HsTopY - shrink * 0.5f - h / 2f, z, 5);
        }

        static Mesh HandsetMesh()
        {
            Mesh Half(float from, float to, Vector3 capDir)
            {
                var rings = new List<Vector3[]>();
                int n = 14;
                for (int i = 0; i <= n; i++) rings.Add(HandsetRing(Mathf.Lerp(from, to, i / (float)n), 0f));
                // 끝을 둥글게 오므린다
                float edge = to;
                float dir = Mathf.Sign(to - from);
                rings.Add(HandsetRing(edge, 0.004f).Select(p => p + new Vector3(0, 0, dir * 0.003f)).ToArray());
                rings.Add(HandsetRing(edge, 0.011f).Select(p => p + new Vector3(0, 0, dir * 0.0052f)).ToArray());
                return MeshKit.Loft(rings, p => new Vector3(p.x, p.y - 0.018f, 0f) + capDir * 0.004f, "HandsetHalf", capDir);
            }
            return MeshKit.Combine(new[]
            {
                (Half(0.5f, 0f, Vector3.back), Matrix4x4.identity),
                (Half(0.5f, 1f, Vector3.forward), Matrix4x4.identity),
            }, "Handset");
        }

        static Mesh PhoneKeysMesh(bool dark)
        {
            var parts = new List<(Mesh, Matrix4x4)>();
            var tilt = Quaternion.Euler(-PhSlope, 0, 0);
            var cap = MeshKit.Combine(new[] { (MeshKit.Frustum(new Vector2(0.0155f, 0.012f), new Vector2(0.0125f, 0.009f), 0.0045f, Vector2.zero, "K"), Matrix4x4.Rotate(Quaternion.Euler(-90, 0, 0))) }, "PhoneKey");
            var wide = MeshKit.Combine(new[] { (MeshKit.Frustum(new Vector2(0.024f, 0.009f), new Vector2(0.021f, 0.0065f), 0.0035f, Vector2.zero, "K"), Matrix4x4.Rotate(Quaternion.Euler(-90, 0, 0))) }, "PhoneKeyWide");
            void Add(Mesh m, float x, float z) => parts.Add((m, Matrix4x4.TRS(new Vector3(x, PhTop(z) - 0.0005f, z), tilt, Vector3.one)));
            if (!dark)
            {
                // 숫자 버튼 4줄 3칸
                for (int r = 0; r < 4; r++)
                for (int c = 0; c < 3; c++)
                    Add(cap, 0.011f + c * 0.0195f, 0.026f - r * 0.0185f);
            }
            else
            {
                // 오른쪽 기능 버튼 한 줄과 아래 넓은 버튼 세 개 (재다이얼, 보류, 스피커)
                for (int r = 0; r < 4; r++) Add(cap, 0.077f, 0.026f - r * 0.0185f);
                for (int c = 0; c < 3; c++) Add(wide, 0.018f + c * 0.028f, -0.058f);
            }
            return MeshKit.Combine(parts, dark ? "PhoneKeysDark" : "PhoneKeys");
        }

        static void Phone(Transform parent, Vector3 pos, bool player)
        {
            var p = Group("Phone", parent, pos, new Vector3(0, 18, 0)).transform;
            var deck = new Vector3(-PhSlope, 0, 0);
            Part("Body", p, Cached("phone_body", () => WedgeBody(PhW, PhD, PhFrontH, PhBackH, 0.018f, "PhoneBody")), mPhone, Vector3.zero);
            // 수화기 받침: 귀, 입 자리에 낮은 받침 두 개와 가운데 훅 스위치
            float hx = -0.052f;
            foreach (float z in new[] { -0.07f, 0.07f })
                Part("Cradle", p, Box(0.054f, 0.008f, 0.04f), mPhone, new Vector3(hx, PhTop(z) + 0.002f, z), deck);
            Part("Hook", p, Box(0.012f, 0.006f, 0.008f), mKeyGray, new Vector3(hx, PhTop(0.04f) + 0.001f, 0.04f), deck, null, false);
            // 액정 (테두리와 화면)
            Part("LcdBezel", p, Box(0.066f, 0.002f, 0.026f), mBlack, new Vector3(0.038f, PhTop(0.066f) + 0.0004f, 0.066f), deck, null, false);
            Part("Lcd", p, Box(0.058f, 0.002f, 0.018f), mLcd, new Vector3(0.038f, PhTop(0.066f) + 0.0008f, 0.066f), deck, null, false);
            Part("Keys", p, Cached("phone_keys", () => PhoneKeysMesh(false)), mBeigeKey, Vector3.zero);
            Part("KeysDark", p, Cached("phone_keys_dark", () => PhoneKeysMesh(true)), mDarkPlastic, Vector3.zero);
            // 앞쪽 스피커 구멍
            for (int i = 0; i < 6; i++)
                Part("Grille", p, Box(0.022f, 0.0012f, 0.0016f), mBlack, new Vector3(0.05f, PhTop(-0.081f + i * 0.0032f) + 0.0002f, -0.081f + i * 0.0032f), deck, null, false);
            var led = Part("Led", p, Box(0.006f, 0.003f, 0.004f), mLedRed, new Vector3(0.0f, PhTop(0.084f) + 0.001f, 0.084f), deck, null, false);

            // 수화기는 받침 위에 길게 눕는다. 원점이 귀, 입 부분의 바닥.
            var hs = Group("Handset", p, new Vector3(hx, PhTop(0f) + 0.006f, 0f), deck).transform;
            Part("Shell", hs, Cached("phone_handset", HandsetMesh), mPhone, Vector3.zero);

            // 꼬인 줄: 수화기 입 쪽 끝에서 나와 책상 위로 늘어졌다가 몸체 왼쪽 옆으로 들어간다
            var guide = MeshKit.Spline(new[]
            {
                new Vector3(hx, PhFrontH + 0.01f, -0.104f),
                new Vector3(hx - 0.012f, 0.006f, -0.135f),
                new Vector3(-0.13f, 0.005f, -0.155f),
                new Vector3(-0.165f, 0.005f, -0.09f),
                new Vector3(-0.13f, 0.006f, -0.035f),
                new Vector3(-PhW / 2f - 0.002f, 0.012f, -0.04f),
            }, 288);
            var coil = new List<Vector3>();
            float len = 0f;
            for (int i = 0; i < guide.Count; i++)
            {
                if (i > 0) len += Vector3.Distance(guide[i], guide[i - 1]);
                var t = (guide[Mathf.Min(i + 1, guide.Count - 1)] - guide[Mathf.Max(i - 1, 0)]).normalized;
                var side = Vector3.Cross(Vector3.up, t).normalized;
                var up = Vector3.Cross(t, side);
                float a = len / 0.0045f * Mathf.PI * 2f;
                coil.Add(guide[i] + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * 0.0038f + Vector3.up * 0.0035f);
            }
            var cord = Group("Cord", p).transform;
            var lr = cord.gameObject.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.widthMultiplier = 0.0022f;
            lr.sharedMaterial = mPhone;
            lr.shadowCastingMode = ShadowCastingMode.On;
            lr.positionCount = coil.Count;
            lr.SetPositions(coil.ToArray());

            if (player)
            {
                var vis = p.gameObject.AddComponent<DeskPhoneVisual>();
                vis.led = led.GetComponent<Renderer>();
                vis.handset = hs;
            }
        }

        static void Chair(Transform parent, Vector3 pos, float yaw)
        {
            var c = Group("Chair", parent, pos, new Vector3(0, yaw, 0)).transform;
            Part("Seat", c, Box(0.46f, 0.07f, 0.44f), mChair, new Vector3(0, 0.47f, 0));
            Part("Back", c, Box(0.44f, 0.5f, 0.06f), mChair, new Vector3(0, 0.82f, -0.22f), new Vector3(-8, 0, 0));
            Part("Pole", c, Keep(MeshKit.Cylinder(0.025f, 0.4f, 12, "ChairPole")), mMetal, new Vector3(0, 0.05f, 0));
            for (int i = 0; i < 5; i++)
                Part("Leg", c, Box(0.03f, 0.03f, 0.3f), mDarkPlastic, new Vector3(0, 0.06f, 0), new Vector3(0, i * 72f, 0)).transform.localPosition += Quaternion.Euler(0, i * 72f, 0) * new Vector3(0, 0, 0.15f);
        }

        static Transform Coworker(Transform parent, Vector3 pos, int seed)
        {
            var g = Group("Coworker", parent, pos).transform;
            Chair(parent, pos + new Vector3(0, 0, -0.02f), 0);
            var body = Group("Body", g).transform;
            Part("Torso", body, primCapsule, mCloth, new Vector3(0, 0.86f, 0.02f), new Vector3(10, 0, 0), new Vector3(0.38f, 0.32f, 0.24f));
            Part("Neck", body, primCapsule, mSkin, new Vector3(0, 1.19f, 0.06f), default, new Vector3(0.09f, 0.06f, 0.09f));
            var head = Group("Head", body, new Vector3(0, 1.3f, 0.07f)).transform;
            Part("Skull", head, primSphere, mHair, Vector3.zero, default, new Vector3(0.175f, 0.215f, 0.2f));
            Part("Ears", head, primSphere, mSkin, new Vector3(0, -0.01f, 0.01f), default, new Vector3(0.19f, 0.05f, 0.04f));
            Part("HeadsetBand", head, Box(0.2f, 0.012f, 0.025f), mDarkPlastic, new Vector3(0, 0.1f, 0.0f));
            Part("CupL", head, Keep(MeshKit.Cylinder(0.03f, 0.02f, 12, "Cup")), mDarkPlastic, new Vector3(-0.1f, 0, 0.0f), new Vector3(0, 0, 90));
            Part("CupR", head, Keep(MeshKit.Cylinder(0.03f, 0.02f, 12, "Cup")), mDarkPlastic, new Vector3(0.12f, 0, 0.0f), new Vector3(0, 0, 90));
            Part("Mic", head, Box(0.006f, 0.006f, 0.12f), mDarkPlastic, new Vector3(-0.1f, -0.05f, 0.08f), new Vector3(10, 15, 0));
            Part("ArmL", body, primCapsule, mCloth, new Vector3(-0.2f, 0.92f, 0.2f), new Vector3(70, 10, 0), new Vector3(0.09f, 0.2f, 0.09f));
            Part("ArmR", body, primCapsule, mCloth, new Vector3(0.2f, 0.92f, 0.2f), new Vector3(70, -10, 0), new Vector3(0.09f, 0.2f, 0.09f));
            var idle = body.gameObject.AddComponent<CoworkerIdle>();
            idle.head = head;
            return head;
        }

        static void BuildPlayerClutter(Transform desk, TMP_FontAsset font, TMP_FontAsset bold)
        {
            // 머그잔
            var mug = Group("Mug", desk, new Vector3(0.5f, 0.75f, -0.2f), new Vector3(0, 40f, 0)).transform;
            // 바깥 유약면: 바닥 가운데에서 굽, 옆벽을 지나 입술 위까지
            var outer = new[]
            {
                new Vector2(0f, 0.0015f), new Vector2(0.026f, 0.0015f), new Vector2(0.03f, 0f), new Vector2(0.0332f, 0.0004f),
                new Vector2(0.0348f, 0.0022f), new Vector2(0.0356f, 0.006f), new Vector2(0.0362f, 0.02f), new Vector2(0.0372f, 0.05f),
                new Vector2(0.0382f, 0.08f), new Vector2(0.0388f, 0.09f), new Vector2(0.039f, 0.0938f), new Vector2(0.0385f, 0.0957f),
                new Vector2(0.0375f, 0.0963f),
            };
            // 안쪽 흰 면: 입술 안쪽에서 바닥까지
            var inner = new[]
            {
                new Vector2(0.0375f, 0.0963f), new Vector2(0.0364f, 0.0955f), new Vector2(0.036f, 0.0925f), new Vector2(0.0345f, 0.05f),
                new Vector2(0.0334f, 0.016f), new Vector2(0.0322f, 0.0105f), new Vector2(0.029f, 0.0088f), new Vector2(0f, 0.0085f),
            };
            Part("Cup", mug, Keep(MeshKit.Lathe(outer, 40, "MugOuter")), mMug, Vector3.zero);
            Part("Inside", mug, Keep(MeshKit.Lathe(inner, 40, "MugInner")), mMugInner, Vector3.zero, default, null, false);
            Part("Coffee", mug, Keep(MeshKit.Disc(0.0357f, 0.001f, 40, "MugCoffee")), mCoffee, new Vector3(0, 0.08f, 0), new Vector3(90, 0, 0), null, false);
            // 손잡이: 위가 조금 더 크게 튀어나온 C 자, 납작한 타원 단면
            var handlePath = MeshKit.Spline(new[]
            {
                new Vector3(0.0355f, 0.079f, 0), new Vector3(0.05f, 0.081f, 0), new Vector3(0.0605f, 0.07f, 0),
                new Vector3(0.0618f, 0.05f, 0), new Vector3(0.055f, 0.031f, 0), new Vector3(0.0345f, 0.024f, 0),
            }, 8);
            Part("Handle", mug, Keep(MeshKit.Tube(handlePath, 0.0068f, 0.0042f, 14, Vector3.forward, "MugHandle")), mMug, Vector3.zero);
            // 커피 자국
            Part("Ring", desk, Keep(MeshKit.Lathe(new[] { new Vector2(0.0312f, 0f), new Vector2(0.0296f, 0f) }, 40, "CoffeeRing")), mCoffee, new Vector3(0.42f, 0.7503f, -0.28f), default, null, false);
            // 출력한 명단과 대본
            Part("PaperA", desk, Box(0.21f, 0.002f, 0.297f), mPaper, new Vector3(0.43f, 0.752f, 0.12f), new Vector3(0, -8, 0));
            Part("PaperB", desk, Box(0.21f, 0.002f, 0.297f), mPaper, new Vector3(0.46f, 0.755f, 0.1f), new Vector3(0, 6, 0));
            var sheet = Group("ScriptSheet", desk, new Vector3(0.46f, 0.7575f, 0.1f), new Vector3(90, 6, 0)).transform;
            WorldText(sheet, "상담 대본\n\n1. 본인 확인\n2. 상황 주입\n3. 정보 획득\n4. 송금 유도\n\n승인번호 받아 적을 것", font,
                Vector3.zero, Vector3.zero, 0.011f, new Vector2(0.17f, 0.25f), new Color(0.12f, 0.12f, 0.14f), TextAlignmentOptions.TopLeft);
            // 모니터 베젤 오른쪽 위 포스트잇
            var note = Group("StickyNote", desk.Find("CRT"), new Vector3(0.165f, 0.372f, CrtFrontZ - 0.002f), new Vector3(0, 0, -6)).transform;
            Part("Note", note, Box(0.075f, 0.075f, 0.002f), mSticky, Vector3.zero);
            WorldText(note, "목표\n5,000", font, new Vector3(0, 0, -0.0015f), Vector3.zero, 0.016f, new Vector2(0.07f, 0.07f), new Color(0.1f, 0.1f, 0.25f));
        }

        struct TvRefs { public Transform screen; }

        static TvRefs BuildTv(Transform room)
        {
            var tv = Group("CeilingTV", room, new Vector3(0.6f, 2.16f, 3.05f), new Vector3(8, 11, 0)).transform;
            Part("Pole", room, Keep(MeshKit.Cylinder(0.025f, 0.4f, 12, "TvPole")), mMetal, new Vector3(0.6f, 2.36f, 3.1f));
            Part("Mount", tv, Box(0.3f, 0.2f, 0.04f), mMetal, new Vector3(0, 0.12f, 0.06f));
            Part("Body", tv, Box(1.46f, 0.86f, 0.06f), mTvBody, Vector3.zero);
            var screenMesh = Keep(MeshKit.CurvedScreen(1.40f, 0.7875f, 0f, 1, 1, "TvScreen"));
            var screen = Part("Screen", tv, screenMesh, mTvScreen, new Vector3(0, 0.01f, -0.031f), default, null, false);
            Part("Logo", tv, Box(0.06f, 0.012f, 0.002f), mTrim, new Vector3(0, -0.415f, -0.031f));

            var glowGo = Group("TvGlow", tv, new Vector3(0, -0.1f, -0.35f));
            var l = glowGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 3.6f;
            l.intensity = 0.8f;
            l.color = new Color(0.55f, 0.75f, 0.85f);
            l.shadows = LightShadows.None;
            var glow = tv.gameObject.AddComponent<TvGlow>();
            glow.glow = l;
            glow.screen = screen.GetComponent<Renderer>();
            glow.intensity = 2.5f;
            return new TvRefs { screen = screen.transform };
        }
    }
}
