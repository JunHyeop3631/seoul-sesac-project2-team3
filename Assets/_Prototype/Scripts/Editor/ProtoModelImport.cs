using UnityEditor;

namespace Game.Prototype.Editor
{
    // 외부 모델(Resources/Proto/Models) 가져오기 설정: 재질은 코드에서 만들고, 화면 위치 계산을 위해 메시를 읽을 수 있게 둔다.
    public class ProtoModelImport : AssetPostprocessor
    {
        const string Root = "Assets/_Prototype/Resources/Proto/Models/";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root)) return;
            var m = (ModelImporter)assetImporter;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.isReadable = true;
            m.importAnimation = false;
            m.importCameras = false;
            m.importLights = false;
            m.globalScale = 1f;
            m.useFileScale = true;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            var t = (TextureImporter)assetImporter;
            if (assetPath.Contains("_normal")) t.textureType = TextureImporterType.NormalMap;
            else if (assetPath.Contains("_metallic") || assetPath.Contains("_occlusion")) t.sRGBTexture = false;
            t.maxTextureSize = 2048;
        }
    }
}
