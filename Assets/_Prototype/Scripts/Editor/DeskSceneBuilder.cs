using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Game.Prototype.Editor
{
    using static ClutterBuilder;
    using static RoomBuilder;
    using static SceneAssets;
    using static SceneParts;

    // 개인 테스트 씬 '강한아_Test' 를 처음부터 만든다. 다시 실행하면 생성물을 지우고 새로 만든다.
    // 메뉴: Tools/Game/Prototype/Build Desk Scene
    public static class DeskSceneBuilder
    {
        public const string ScenePath = Root + "/Scenes/강한아_Test.unity";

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
    }
}
