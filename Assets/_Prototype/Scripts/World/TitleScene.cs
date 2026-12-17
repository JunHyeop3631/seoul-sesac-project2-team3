using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Prototype
{
    // 타이틀 배경: 불 꺼진 사무실, 책상 위 모니터만 은은하게 빛나는 장면을 낮은 해상도(픽셀 카메라)로 찍는다.
    // 타이틀이 닫히면 조명·주변광·메인 카메라를 원래대로 돌린다.
    public class TitleScene : MonoBehaviour
    {
        public const int Width = 384, Height = 216;
        // 모니터가 화면의 이 지점(뷰포트, 왼쪽 아래 0,0)에 오도록 카메라 방향만 돌린다 → 왼쪽에 로고·메뉴 자리
        const float MonitorX = 0.73f, MonitorY = 0.56f;

        public RenderTexture Texture { get; private set; }

        Camera cam, mainCam;
        int mainMask;
        CameraClearFlags mainClear;
        Color mainBg;
        bool mainPost;
        UniversalAdditionalCameraData mainData;

        readonly List<(Light light, float intensity)> lights = new List<(Light, float)>();
        readonly List<Behaviour> paused = new List<Behaviour>();
        readonly List<Renderer> panels = new List<Renderer>();
        SphericalHarmonicsL2 ambientProbe;
        Color ambientLight;
        float reflection;
        Light glow;
        Vector3 screenCenter;
        bool restored;
        ProtoAudio sound;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public static TitleScene Create(MonitorScreen ms, DeskView dv, ProtoAudio audio)
        {
            if (ms == null || dv == null || dv.cam == null || ms.screenCollider == null) return null;
            var go = new GameObject("TitleScene");
            var t = go.AddComponent<TitleScene>();
            t.sound = audio;
            t.Setup(ms, dv);
            return t;
        }

        void Setup(MonitorScreen ms, DeskView dv)
        {
            var b = ms.screenCollider.bounds;
            screenCenter = b.center;
            var up = Vector3.up;
            var fwd = Vector3.ProjectOnPlane(dv.monitorPose.forward, up).normalized;   // 앉은 자리에서 모니터 쪽
            var right = Vector3.Cross(up, fwd).normalized;

            // 카메라: 의자 뒤 오른쪽 위에서 책상과 모니터를 비스듬히 내려다봄
            var target = screenCenter - up * 0.13f + right * 0.06f;
            var pos = screenCenter - fwd * 1.15f + right * 0.62f + up * 0.16f;

            mainCam = dv.cam;
            var go = new GameObject("TitleCam");
            go.transform.SetParent(transform, false);
            cam = go.AddComponent<Camera>();
            cam.CopyFrom(mainCam);
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(target - pos, up);
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.03f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;

            Texture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32)
            {
                name = "TitlePixels",
                filterMode = FilterMode.Point,
                antiAliasing = 1,
                useMipMap = false,
            };
            Texture.Create();
            cam.targetTexture = Texture;
            Aim(cam, screenCenter, MonitorX, MonitorY);
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.None;
            data.stopNaN = true;

            // 메인 카메라는 타이틀 동안 아무것도 안 그림(겹쳐 그리는 비용 절약)
            mainMask = mainCam.cullingMask;
            mainClear = mainCam.clearFlags;
            mainBg = mainCam.backgroundColor;
            mainCam.cullingMask = 0;
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = Color.black;
            mainData = mainCam.GetComponent<UniversalAdditionalCameraData>();
            if (mainData != null) { mainPost = mainData.renderPostProcessing; mainData.renderPostProcessing = false; }

            Darken();

            var lgo = new GameObject("TitleMonitorGlow");
            lgo.transform.SetParent(transform, false);
            lgo.transform.position = screenCenter - fwd * 0.32f - up * 0.04f;
            glow = lgo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(0.55f, 0.78f, 0.95f);
            glow.intensity = 1.1f;
            glow.range = 2.4f;
            glow.shadows = LightShadows.Soft;
        }

        static void Aim(Camera c, Vector3 target, float vx, float vy)
        {
            c.aspect = Width / (float)Height;
            for (int i = 0; i < 8; i++)
            {
                var ray = c.ViewportPointToRay(new Vector3(vx, vy, 0f));
                var want = (target - c.transform.position).normalized;
                var fwd = Quaternion.FromToRotation(ray.direction, want) * c.transform.forward;
                c.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
            }
        }

        // 퇴근 후 빈 사무실처럼: 모든 조명을 거의 끄고 주변광도 낮춘다
        void Darken()
        {
            foreach (var f in FindObjectsByType<FluorescentFlicker>(FindObjectsSortMode.None))
            {
                if (!f.enabled) continue;
                f.enabled = false;
                paused.Add(f);
                if (f.panel)
                {
                    panels.Add(f.panel);
                    var block = new MaterialPropertyBlock();
                    f.panel.GetPropertyBlock(block);
                    block.SetColor(EmissionId, f.emission * 0.02f);
                    f.panel.SetPropertyBlock(block);
                }
            }
            foreach (var g in FindObjectsByType<TvGlow>(FindObjectsSortMode.None))
            {
                if (!g.enabled) continue;
                g.enabled = false;
                paused.Add(g);
            }
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l == null || !l.enabled) continue;
                lights.Add((l, l.intensity));
                l.intensity *= l.name == "MonitorGlow" ? 3f : 0.015f;
            }
            ambientProbe = RenderSettings.ambientProbe;
            ambientLight = RenderSettings.ambientLight;
            reflection = RenderSettings.reflectionIntensity;
            var sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(new Color(0.02f, 0.025f, 0.035f));
            RenderSettings.ambientProbe = sh;
            RenderSettings.ambientLight = new Color(0.02f, 0.025f, 0.035f);
            RenderSettings.reflectionIntensity = 0.15f;
            sound?.DuckAmbient(0.25f);
        }

        void Update()
        {
            if (glow == null) return;
            // 화면 밝기가 아주 조금씩 흔들림
            float n = Mathf.PerlinNoise(Time.unscaledTime * 1.7f, 0.37f);
            float hum = Mathf.Sin(Time.unscaledTime * 47f) * 0.006f;
            glow.intensity = 1.1f * (0.93f + 0.1f * n + hum);
        }

        public void Restore()
        {
            if (restored) return;
            restored = true;
            foreach (var (l, i) in lights) if (l) l.intensity = i;
            lights.Clear();
            foreach (var p in panels)
            {
                if (!p) continue;
                var block = new MaterialPropertyBlock();
                p.GetPropertyBlock(block);
                block.Clear();
                p.SetPropertyBlock(block);
            }
            foreach (var b in paused) if (b) b.enabled = true;
            RenderSettings.ambientProbe = ambientProbe;
            RenderSettings.ambientLight = ambientLight;
            RenderSettings.reflectionIntensity = reflection;
            sound?.DuckAmbient(1f);
            if (mainCam)
            {
                mainCam.cullingMask = mainMask;
                mainCam.clearFlags = mainClear;
                mainCam.backgroundColor = mainBg;
                if (mainData != null) mainData.renderPostProcessing = mainPost;
            }
            if (cam) cam.targetTexture = null;
            if (Texture) { Texture.Release(); Destroy(Texture); }
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (!restored) Restore();
        }
    }
}
