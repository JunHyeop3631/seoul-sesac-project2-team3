using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Prototype.Editor
{
    // 배치 모드 캡처: 씬을 열고 플레이 모드에서 한 판을 자동으로 진행하며 화면을 찍는다.
    // Unity.exe -batchmode -projectPath ... -executeMethod Game.Prototype.Editor.ProtoCapture.Run -captureOut <폴더>
    [InitializeOnLoad]
    public static class ProtoCapture
    {
        const string ActiveKey = "ProtoCapture.Active";
        const string OutKey = "ProtoCapture.Out";
        const string PrefKey = "ProtoCapture.PrevCompilePref";
        const double Timeout = 240;

        static IEnumerator routine;
        static double waitUntil, startedAt;
        static readonly StringBuilder report = new StringBuilder();

        static ProtoCapture()
        {
            if (SessionState.GetBool(ActiveKey, false))
            {
                startedAt = EditorApplication.timeSinceStartup;
                EditorApplication.update += Tick;
            }
        }

        public static void Run()
        {
            string outDir = Path.GetFullPath("ProtoCaptureOut");
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-captureOut") outDir = args[i + 1];
            Directory.CreateDirectory(outDir);
            SessionState.SetString(OutKey, outDir);
            SessionState.SetBool(ActiveKey, true);
            // 플레이 중 재컴파일이 일어나면 싱글턴이 비어 캡처가 멈춘다. 끝날 때 원래 값으로 돌려놓는다.
            SessionState.SetInt(PrefKey, EditorPrefs.GetInt("ScriptCompilationDuringPlay", 0));
            EditorPrefs.SetInt("ScriptCompilationDuringPlay", 1);
            AssetDatabase.DisallowAutoRefresh();
            EditorSceneManager.OpenScene(DeskSceneBuilder.ScenePath);
            startedAt = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Tools/Game/Prototype/Capture Screenshots (Play)")]
        static void RunFromMenu() => Run();

        static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now - startedAt > Timeout)
            {
                Debug.LogError("[ProtoCapture] 시간 초과");
                Finish(2);
                return;
            }
            if (!EditorApplication.isPlaying || ProtoGame.I == null || Win98Desktop.I == null) return;
            if (routine == null) routine = Sequence();
            if (now < waitUntil) return;
            try
            {
                if (!routine.MoveNext()) { Finish(0); return; }
                if (routine.Current is float f) waitUntil = now + f;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Finish(1);
            }
        }

        static void Finish(int code)
        {
            EditorApplication.update -= Tick;
            SessionState.SetBool(ActiveKey, false);
            EditorPrefs.SetInt("ScriptCompilationDuringPlay", SessionState.GetInt(PrefKey, 0));
            try
            {
                File.WriteAllText(Path.Combine(SessionState.GetString(OutKey, "."), "capture_report.txt"), report.ToString());
            }
            catch (Exception e) { Debug.LogException(e); }
            Debug.Log("[ProtoCapture] 종료 코드 " + code + "\n" + report);
            if (Application.isBatchMode) EditorApplication.Exit(code);
            else EditorApplication.isPlaying = false;
        }

        static void Log(string s)
        {
            report.AppendLine(s);
            Debug.Log("[ProtoCapture] " + s);
        }

        static IEnumerator Sequence()
        {
            var view = DeskView.I;
            var desk = Win98Desktop.I;
            yield return 4f;

            // 1. 자리에 앉은 시점
            view.Set(DeskView.Pose.Desk, true);
            yield return 1.2f;
            Shot("01_desk");

            // 1-1. 키보드와 마우스 가까이 (DeskView 를 잠시 끄고 카메라를 직접 놓는다)
            var deskRoot = MonitorScreen.I.transform.parent.parent;
            var closeups = new (string shot, string obj, Vector3 eye, Vector3 look, float fov)[]
            {
                ("01b_keyboard", "Keyboard", new Vector3(0.14f, 0.3f, -0.34f), new Vector3(0.1f, 0f, 0.02f), 42f),
                ("01c_phone", "Phone", new Vector3(0.08f, 0.24f, -0.3f), new Vector3(-0.02f, 0.02f, -0.03f), 38f),
                ("01d_mug", "Mug", new Vector3(-0.1f, 0.16f, -0.24f), new Vector3(0f, 0.045f, 0f), 34f),
            };
            foreach (var c in closeups)
            {
                var target = deskRoot.Find(c.obj);
                if (target == null) { Log("근접 촬영 대상 없음: " + c.obj); continue; }
                var cam = Camera.main;
                float fov0 = cam.fieldOfView;
                view.enabled = false;
                cam.transform.position = target.position + c.eye;
                cam.transform.rotation = Quaternion.LookRotation(target.position + c.look - cam.transform.position);
                cam.fieldOfView = c.fov;
                yield return 0.3f;
                Shot(c.shot);
                cam.fieldOfView = fov0;
                view.enabled = true;
                view.Set(DeskView.Pose.Desk, true);
                yield return 0.3f;
            }

            // 2. SNS 에서 단서를 찾아 메모
            view.Set(DeskView.Pose.Monitor, true);
            var p = ProtoGame.I.Db.FindById("youngsook");
            var web = desk.Open<BrowserApp>();
            web.Search(p.name);
            yield return 0.4f;
            web.OpenProfile(p.id);
            yield return 0.4f;
            foreach (var c in p.clues) ProtoGame.I.AddClue(p, c);
            desk.Open<NotepadApp>();
            MonitorScreen.I.forcedPixel = new Vector2(612, 214);
            yield return 1.0f;
            Shot("02_sns_notes");

            // 2-1. 마이크 설정 창
            var micApp = desk.Open<MicApp>();
            yield return 1.0f;
            Shot("02b_mic");
            micApp.Window.Close();
            yield return 0.2f;

            // 3. 전화
            var phone = desk.Open<PhoneApp>();
            phone.SetNumber(p.phone);
            CallController.I.Mode = Game.Prototype.Voice.VoiceMode.Mock;
            CallController.I.Dial(p.phone);
            for (int i = 0; i < 40 && CallController.I.Phase != CallPhase.InCall; i++) yield return 0.25f;
            Log("통화 연결: " + CallController.I.Phase);
            string[] lines =
            {
                "박영숙 씨 되시죠? 서울중앙지검 김 수사관입니다.",
                "아드님 민준 씨가 화천에서 군 복무 중이시죠? 어머님 명의가 사건에 연루됐습니다.",
                "최근에 적금 만기된 거 있으시죠? 거래하시는 계좌가 범죄에 이용됐습니다.",
                "지금 바로 안전 계좌로 예금을 옮기셔야 보호됩니다. 걱정 마세요, 제가 도와드릴게요.",
            };
            for (int i = 0; i < lines.Length; i++)
            {
                // 상대가 통장을 찾으러 자리를 비운 동안은 기다린다(메인 6-4)
                for (int k = 0; k < 120 && CallController.I.State != null && CallController.I.State.OnHold; k++) yield return 0.25f;
                bool ok = CallController.I.Speak(lines[i]);
                yield return 0.2f;
                for (int k = 0; k < 40 && CallController.I.Busy; k++) yield return 0.2f;
                var s = CallController.I.State;
                Log($"대사 {i + 1} 전송={ok} 단계={s?.Stage} 신뢰도={s?.Trust:0} 기분={s?.Mood:0} 상태={CallController.I.Phase}");
                yield return 0.5f;
                if (i == 1)
                {
                    MonitorScreen.I.forcedPixel = new Vector2(700, 120);
                    phone.DebugType("어머님 걱정 마세요. 지금 확인만 끝나면 아드님 쪽 조사는 바로 마무리되고, 어머님 계좌는 저희가 안전하게 보호해 드릴 거예요.");
                    yield return 0.5f;
                    Shot("03_call");
                }
            }
            Log("입금 대기: " + (ProtoGame.I.Pending != null ? ProtoGame.I.Pending.code : "없음"));

            // 4. 승인번호 입력
            var transfer = desk.Open<TransferApp>();
            transfer.DebugFill();
            yield return 0.6f;
            Shot("04_transfer");
            transfer.Confirm();
            Log("플레이어 실적: " + ProtoGame.Won(ProtoGame.I.Player.amount));

            // 5. 천장 TV
            view.Set(DeskView.Pose.Tv, true);
            yield return 0.55f;
            Shot("05_tv_alert");
            yield return 4.5f;
            Shot("06_tv_board");

            // 6. 다시 자리 시점 (실장님 메시지가 쌓인 뒤)
            view.Set(DeskView.Pose.Desk, true);
            yield return 1.0f;
            Shot("07_desk_after");

            // 8. 서브 기획 앱: 4일차 상태로 바꿔 하나씩 열어 본다(저장은 하지 않음)
            DayRecord.Day = 4;
            DayRecord.Trash.Add("t5");
            CallController.DeepVoiceFor = "kyungsoo";
            CallController.DeepVoiceQuality = "mid";
            Campaign.NotifyUnlocked();
            Log("4일차 열린 앱: " + string.Join(", ", System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(desk.Apps, a => a.Listed && a.Unlocked), a => a.Id)));
            Log("4일차 명단: " + Campaign.Roster().Count + "명, 대본 " + Campaign.Scripts().Count + "종");
            view.Set(DeskView.Pose.Monitor, true);
            yield return 0.6f;
            Shot("08_desktop_day4");
            string[] subApps = { "account", "stats", "voicechanger", "chat", "sms", "deepvoice", "docgen", "trash", "mail", "news", "watch", "photo", "mine", "script", "list" };
            foreach (var id in subApps)
            {
                var app = desk.Open(id);
                if (app == null) { Log("열리지 않음: " + id); continue; }
                yield return 0.5f;
                Shot("09_" + id);
                app.Window.Close();
                yield return 0.1f;
            }
            var shop = desk.Open<ShopApp>();
            yield return 0.5f;
            Shot("10_shop");
            shop.Window.Close();
            desk.Open<ChoiceApp>();
            yield return 0.5f;
            Shot("11_choice");

            // 성능 참고치
            int frames = 0;
            double t0 = EditorApplication.timeSinceStartup;
            float sum = 0;
            while (EditorApplication.timeSinceStartup - t0 < 2.0)
            {
                sum += Time.unscaledDeltaTime;
                frames++;
                yield return 0f;
            }
            Log($"평균 프레임 시간(배치 모드 참고치) {sum / Mathf.Max(1, frames) * 1000f:0.0} ms, 프레임 {frames}");
            int renderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Length;
            long tris = 0;
            foreach (var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                if (mf.sharedMesh) tris += mf.sharedMesh.triangles.LongLength / 3;
            int lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length;
            Log($"메시 렌더러 {renderers}개, 삼각형 {tris:N0}개, 조명 {lights}개");
        }

        static void Shot(string name)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var c in Camera.allCameras)
                if (c.targetTexture != null) c.Render();

            var cam = Camera.main;
            const int w = 1920, h = 1080;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var req = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, req))
                RenderPipeline.SubmitRenderRequest(cam, req);
            else
            {
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
            }
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var path = Path.Combine(SessionState.GetString(OutKey, "."), name + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            Log("찍음 " + path);
        }
    }
}
