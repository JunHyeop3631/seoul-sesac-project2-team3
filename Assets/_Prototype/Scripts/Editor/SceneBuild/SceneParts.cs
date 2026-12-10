using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Game.Prototype.Editor
{
    using static SceneAssets;

    // 씬 생성의 공용 부품: 메시 보관, 그룹과 부품 만들기, 3D 글자, 화면용 카메라와 캔버스.
    public static class SceneParts
    {
        internal const int UILayer = 5;

        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static Mesh meshContainer;
        internal static Mesh primSphere, primCapsule;

        internal static void ResetMeshes()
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

        internal static Mesh Keep(Mesh m)
        {
            AssetDatabase.AddObjectToAsset(m, meshContainer);
            return m;
        }

        internal static Mesh Box(float x, float y, float z)
        {
            string key = $"box_{x:0.###}_{y:0.###}_{z:0.###}";
            if (meshes.TryGetValue(key, out var m)) return m;
            return meshes[key] = Keep(MeshKit.Box(new Vector3(x, y, z), key));
        }

        // ------------------------------------------------------------ 씬

        internal static GameObject Group(string name, Transform parent = null, Vector3 pos = default, Vector3 euler = default)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            return go;
        }

        internal static GameObject Part(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 euler = default, Vector3? scale = null, bool shadows = true)
        {
            var go = Group(name, parent, pos, euler);
            if (scale.HasValue) go.transform.localScale = scale.Value;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        internal static TextMeshPro WorldText(Transform parent, string text, TMP_FontAsset font, Vector3 pos, Vector3 euler, float height, Vector2 box, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center)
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

        internal static Camera RigCamera(Transform rig, RenderTexture rt, Color clear)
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

        internal static GameObject RigCanvas(Transform rig, Camera cam, string name, float scale = 1f)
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

        internal static Mesh Cached(string key, System.Func<Mesh> make)
        {
            if (meshes.TryGetValue(key, out var m)) return m;
            return meshes[key] = Keep(make());
        }
    }
}
