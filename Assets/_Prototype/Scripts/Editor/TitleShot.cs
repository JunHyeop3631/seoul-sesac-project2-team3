using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Prototype.Editor
{
    // 타이틀 배경만 따로 찍는 에디터 도구 (UI 메뉴 없이, 게임 진행에 영향 없음)
    // 플레이 모드에서 타이틀이 떠 있을 때: Tools > Game > Prototype > Capture Title Background
    // 타이틀 카메라와 같은 위치·조명에서 방향만 돌려 모니터가 화면의 (MonitorX, MonitorY) 지점에 오게 한다.
    // 결과: 프로젝트 폴더/Captures/ 에 픽셀 버전(384x216을 1920x1080로 확대)과 고해상도 버전 PNG
    public static class TitleShot
    {
        // 뷰포트 좌표: (0,0) 왼쪽 아래, (1,1) 오른쪽 위 → 우하단
        const float MonitorX = 0.73f, MonitorY = 0.56f;
        const float Fov = 40f;   // 타이틀 카메라는 40, 작을수록 확대
        const int OutW = 1920, OutH = 1080;

        [MenuItem("Tools/Game/Prototype/Capture Title Background (Monitor Bottom-Right)")]
        static void Capture()
        {
            if (!Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Title Shot", "플레이 모드에서 타이틀 화면이 떠 있을 때 실행하세요.", "확인");
                return;
            }
            var ts = UnityEngine.Object.FindFirstObjectByType<TitleScene>();
            if (ts == null)
            {
                EditorUtility.DisplayDialog("Title Shot", "TitleScene을 찾지 못했습니다. 타이틀 화면에서 실행하세요.", "확인");
                return;
            }

            const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
            var src = (Camera)typeof(TitleScene).GetField("cam", F).GetValue(ts);
            var center = (Vector3)typeof(TitleScene).GetField("screenCenter", F).GetValue(ts);

            var go = new GameObject("TitleShotCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(src);
            cam.targetTexture = null;
            cam.enabled = false;
            cam.fieldOfView = Fov;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.None;
            data.stopNaN = true;

            Aim(cam, center);

            string dir = Path.GetFullPath("Captures");
            Directory.CreateDirectory(dir);
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string pixel = Path.Combine(dir, $"title_monitorBR_pixel_{stamp}.png");
            string hd = Path.Combine(dir, $"title_monitorBR_hd_{stamp}.png");
            Save(cam, TitleScene.Width, TitleScene.Height, pixel);
            Save(cam, OutW, OutH, hd);
            UnityEngine.Object.DestroyImmediate(go);

            Debug.Log($"[TitleShot] 저장: {pixel}\n{hd}");
            EditorUtility.RevealInFinder(hd);
        }

        // 카메라 위치는 그대로, 모니터 중심이 원하는 뷰포트 지점에 오도록 회전 (수평 유지)
        static void Aim(Camera cam, Vector3 target)
        {
            cam.aspect = (float)OutW / OutH;
            for (int i = 0; i < 8; i++)
            {
                var ray = cam.ViewportPointToRay(new Vector3(MonitorX, MonitorY, 0f));
                var want = (target - cam.transform.position).normalized;
                var fwd = Quaternion.FromToRotation(ray.direction, want) * cam.transform.forward;
                cam.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
            }
        }

        static void Save(Camera cam, int w, int h, string path)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.filterMode = FilterMode.Point;
            cam.aspect = (float)w / h;
            cam.targetTexture = rt;
            var req = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
            else cam.Render();
            cam.targetTexture = null;

            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var small = new Texture2D(w, h, TextureFormat.RGB24, false);
            small.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            small.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);

            // 작은 해상도는 픽셀을 그대로 복제해(최근접) 1920x1080까지 키워 픽셀 느낌 유지
            var tex = small;
            if (w != OutW || h != OutH)
            {
                var src = small.GetPixels32();
                var dst = new Color32[OutW * OutH];
                for (int y = 0; y < OutH; y++)
                {
                    int sy = y * h / OutH;
                    for (int x = 0; x < OutW; x++) dst[y * OutW + x] = src[sy * w + x * w / OutW];
                }
                tex = new Texture2D(OutW, OutH, TextureFormat.RGB24, false);
                tex.SetPixels32(dst);
                tex.Apply();
                UnityEngine.Object.DestroyImmediate(small);
            }
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
