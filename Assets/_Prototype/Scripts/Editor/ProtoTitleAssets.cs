using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Game.Prototype.Editor
{
    // 타이틀용 에셋 준비
    // - Resources/Proto/UI 아래 그림(로고 등)은 도트가 번지지 않게 점 필터·무압축으로 가져온다
    // - Neo둥근모(neodgm.ttf)로 도트 TMP 글꼴(Resources/Proto/Fonts/neodgm Pixel)을 만든다
    public class ProtoTitleAssets : AssetPostprocessor
    {
        const string Ttf = "Assets/_Prototype/Fonts/NeoDunggeunmo/neodgm.ttf";
        const string FontAssetPath = "Assets/_Prototype/Resources/Proto/Fonts/neodgm Pixel.asset";
        const string Preload = "새로 시작이어하기설정게임 종료일차아침저장됨-0123456789 ▶";

        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Proto/UI/")) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Default;
            t.alphaIsTransparency = true;
            t.mipmapEnabled = false;
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            t.npotScale = TextureImporterNPOTScale.None;
            t.textureCompression = TextureImporterCompression.Uncompressed;
        }

        [MenuItem("Tools/Game/Prototype/Title/Build Pixel Font (Neo둥근모)")]
        public static void BuildFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(Ttf);
            if (font == null) { Debug.LogError("[ProtoTitleAssets] 글꼴 파일이 없습니다: " + Ttf); return; }
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath) != null) AssetDatabase.DeleteAsset(FontAssetPath);

            // 16px 비트맵(도트) 글꼴. 화면에서 정확히 2배로 그리면 픽셀이 반듯하게 나온다
            var fa = TMP_FontAsset.CreateFontAsset(font, 16, 2, GlyphRenderMode.RASTER_HINTED, 512, 512, AtlasPopulationMode.Dynamic, false);
            fa.name = "neodgm Pixel";
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(FontAssetPath));
            AssetDatabase.CreateAsset(fa, FontAssetPath);

            var atlas = fa.atlasTexture;
            atlas.name = fa.name + " Atlas";
            atlas.filterMode = FilterMode.Point;
            AssetDatabase.AddObjectToAsset(atlas, fa);

            var mat = fa.material;
            mat.name = fa.name + " Material";
            var bitmap = Shader.Find("TextMeshPro/Bitmap");
            if (bitmap != null) mat.shader = bitmap;
            mat.SetTexture("_MainTex", atlas);
            AssetDatabase.AddObjectToAsset(mat, fa);

            fa.TryAddCharacters(Preload, out var missing);
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(FontAssetPath);
            Debug.Log($"[ProtoTitleAssets] 도트 글꼴 생성: {FontAssetPath} (shader: {mat.shader.name}{(string.IsNullOrEmpty(missing) ? "" : ", 없는 글자: " + missing)})");
        }
    }
}
