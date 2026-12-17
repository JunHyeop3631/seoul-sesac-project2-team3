using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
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
        const double Timeout = 600;

        static IEnumerator routine;
        static readonly System.Collections.Generic.Stack<IEnumerator> stack = new System.Collections.Generic.Stack<IEnumerator>();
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
            if (routine == null) { routine = Sequence(); stack.Clear(); stack.Push(routine); }
            if (now < waitUntil) return;
            try
            {
                // 안쪽 IEnumerator(yield return WaitPhase(...))도 따라 들어간다
                while (stack.Count > 0)
                {
                    var top = stack.Peek();
                    if (!top.MoveNext()) { stack.Pop(); continue; }
                    if (top.Current is IEnumerator inner) { stack.Push(inner); continue; }
                    if (top.Current is float f) waitUntil = now + f;
                    break;
                }
                if (stack.Count == 0) { Finish(0); return; }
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
            Application.logMessageReceived -= OnLog;
            RestoreSave();
            report.AppendLine($"콘솔 오류 {errors}건" + (errors > 0 ? ": " + firstErrors : ""));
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

        // ---- 점검 도우미 ----
        static int errors;
        static readonly StringBuilder firstErrors = new StringBuilder();
        static void OnLog(string msg, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            errors++;
            if (errors <= 5) firstErrors.Append(" | ").Append(msg.Length > 160 ? msg.Substring(0, 160) : msg);
        }

        static string SaveBackup => SaveFile.SavePath + ".qa_backup";
        static void BackupSave()
        {
            try { if (File.Exists(SaveBackup)) File.Delete(SaveBackup); if (SaveFile.HasSave) File.Copy(SaveFile.SavePath, SaveBackup); } catch (Exception e) { Debug.LogException(e); }
        }
        static void RestoreSave()
        {
            // 캡처가 만든 저장을 지우고, 원래 저장이 있었으면 되돌린다
            try
            {
                if (File.Exists(SaveFile.SavePath)) File.Delete(SaveFile.SavePath);
                if (File.Exists(SaveBackup)) File.Move(SaveBackup, SaveFile.SavePath);
            }
            catch (Exception e) { Debug.LogException(e); }
        }

        // 글자 넘침: 줄바꿈 없는 글이 칸보다 넓거나, 줄바꿈 글이 칸보다 높으면 기록(말줄임표 처리는 따로 셈)
        static void CheckText(string tag, Transform root)
        {
            if (root == null) return;
            int over = 0, cut = 0;
            var sb = new StringBuilder();
            foreach (var t in root.GetComponentsInChildren<TextMeshProUGUI>())
            {
                if (!t.gameObject.activeInHierarchy || string.IsNullOrEmpty(t.text) || t.GetComponent<UnityEngine.UI.LayoutElement>() != null) continue;
                t.ForceMeshUpdate();
                var r = t.rectTransform.rect;
                if (r.width < 1f || r.height < 1f) continue;
                if (t.overflowMode == TextOverflowModes.Ellipsis || t.overflowMode == TextOverflowModes.Truncate)
                {
                    if (t.isTextOverflowing) cut++;
                    continue;
                }
                bool wide = t.textWrappingMode == TextWrappingModes.NoWrap && t.preferredWidth > r.width + 2f;
                bool tall = t.preferredHeight > r.height + 3f && t.transform.parent.GetComponent<UnityEngine.UI.LayoutGroup>() == null;
                if (!wide && !tall) continue;
                over++;
                if (over <= 4) sb.Append($" [{t.name} '{Short(t.text)}' {t.preferredWidth:0}x{t.preferredHeight:0} > {r.width:0}x{r.height:0}]");
            }
            if (over > 0 || cut > 0) Log($"글자 점검 {tag}: 넘침 {over}, 말줄임 {cut}{sb}");
        }
        static string Short(string s) { s = s.Replace("\n", " "); return s.Length > 24 ? s.Substring(0, 24) + "…" : s; }

        static IEnumerator WaitPhase(Func<bool> done, float max)
        {
            for (float t = 0; t < max && !done(); t += 0.25f) yield return 0.25f;
        }

        // 키를 한 번 눌렀다 뗀다. 배치 모드에는 창 포커스가 없어 입력 갱신 직후에 상태를 직접 바꾼다(MonitorScreen 과 같은 방식)
        static IEnumerator Tap(Keyboard kb, Key key)
        {
            int step = 0;
            Action feed = null;
            feed = () =>
            {
                if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
                InputState.Change(kb, step++ == 0 ? new KeyboardState(key) : new KeyboardState());
                if (step > 1) InputSystem.onAfterUpdate -= feed;
            };
            InputSystem.onAfterUpdate += feed;
            yield return 0.3f;
        }

        // 톡톡에 AI 답장이 온 것처럼 넣는다(API 호출 없음). ChatApp 이 받은 값을 게임 규칙으로 다시 검증하는 부분만 본다
        static void FakeChatReply(ChatApp chat, string room, string text, string action)
        {
            const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
            var ask = Activator.CreateInstance(typeof(ChatApp).GetNestedType("Asking", System.Reflection.BindingFlags.NonPublic));
            ask.GetType().GetField("room").SetValue(ask, room);
            ask.GetType().GetField("text").SetValue(ask, "돈 좀 보내줘");
            ask.GetType().GetField("money").SetValue(ask, true);
            ask.GetType().GetField("task").SetValue(ask, System.Threading.Tasks.Task.FromResult(new Game.Prototype.Voice.ChatAi.Reply { Text = text, Action = action }));
            typeof(ChatApp).GetMethod("ApplyAi", f).Invoke(chat, new[] { ask });
        }

        static IEnumerator Sequence()
        {
            var view = DeskView.I;
            var desk = Win98Desktop.I;
            errors = 0; firstErrors.Clear();
            Application.logMessageReceived += OnLog;
            BackupSave();
            Log($"시작: {DayRecord.Day}일차, 모니터 {(ScreenMode.Applied ? "와이드" : "CRT")}");
            if (FrontEnd.QaFrontEnd && FrontEnd.I != null)
            {
                yield return 2.5f;
                Shot("00_title");
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-captureTitleOnly") >= 0)
                {
                    // 타이틀만 빨리 볼 때: 정면, 다른 줄 고른 상태, 새로 시작 뒤 첫 시점
                    FrontEnd.I.QaTitleSelect(3);
                    yield return 0.3f;
                    Shot("00_title_quit");
                    FrontEnd.I.QaNewGame();
                    for (int i = 0; i < 80 && FrontEnd.Blocking; i++) yield return 0.25f;
                    yield return 2.5f;
                    Shot("00c_start_view");
                    Log("시작 시점: " + DeskView.I.pose);
                    yield break;
                }
                FrontEnd.I.QaNewGame();
                yield return 1.4f;
                Shot("00b_opening");
                for (int i = 0; i < 80 && FrontEnd.Blocking; i++) yield return 0.25f;
                Log("오프닝 끝: " + !FrontEnd.Blocking);
                view = DeskView.I; desk = Win98Desktop.I;
            }
            yield return 4f;

            // 1. 자리에 앉은 시점
            view.Set(DeskView.Pose.Desk, true);
            yield return 1.2f;
            Shot("01_desk");

            // 1-0. W 고개 들기, S 고개 내리기: 모니터, 책상, 천장 TV 순서이고 끝에서는 더 가지 않는다
            var kb = InputSystem.AddDevice<Keyboard>();
            view.Set(DeskView.Pose.Monitor, true);
            yield return 0.2f;
            string poses = view.pose.ToString();
            foreach (var k in new[] { Key.W, Key.W, Key.W, Key.S, Key.S, Key.S })
            {
                yield return Tap(kb, k);
                poses += ">" + view.pose;
            }
            InputSystem.RemoveDevice(kb);
            Log($"W/S 시점 전환: {poses} -> {(poses == "Monitor>Desk>Tv>Tv>Desk>Monitor>Monitor" ? "통과" : "실패")}");
            view.Set(DeskView.Pose.Desk, true);

            // 1-1. 키보드와 마우스 가까이 (DeskView 를 잠시 끄고 카메라를 직접 놓는다)
            var deskRoot = MonitorScreen.I.transform.parent.parent;
            var closeups = new (string shot, string obj, Vector3 eye, Vector3 look, float fov)[]
            {
                ("01b_keyboard", "Keyboard", new Vector3(0.14f, 0.3f, -0.34f), new Vector3(0.1f, 0f, 0.02f), 42f),
                ("01c_phone", "Phone", new Vector3(0.08f, 0.24f, -0.3f), new Vector3(-0.02f, 0.02f, -0.03f), 38f),
                ("01d_mug", "Mug", new Vector3(-0.1f, 0.16f, -0.24f), new Vector3(0f, 0.045f, 0f), 34f),
                ("01e_crt_edge", "CRT", new Vector3(0.05f, 0.36f, -0.42f), new Vector3(0.12f, 0.31f, -0.17f), 22f),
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
            Log("플레이어 실적: " + Money.Won(ProtoGame.I.Player.amount));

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

            // 7-1. 명단: 송금 끝난 사람은 줄을 긋고 맨 아래로
            view.Set(DeskView.Pose.Monitor, true);
            MonitorScreen.I.forcedPixel = null;
            var list = desk.Open<ListApp>();
            yield return 0.8f;
            Shot("07b_list_struck");
            CheckText("list", list.Window.transform);

            // 7-2. 송금한 사람에게 다시 걸기: 알아보고 신고
            CallController.I.HangUp();
            yield return 0.6f;
            phone = desk.Open<PhoneApp>();
            CallController.I.Dial(p.phone);
            yield return WaitPhase(() => CallController.I.Phase == CallPhase.InCall || CallController.I.Phase == CallPhase.Ended, 12f);
            yield return 1.2f;
            Shot("07c_redial_paid");
            yield return WaitPhase(() => CallController.I.Phase == CallPhase.Ended, 12f);
            Log($"송금자 재통화: 신고={DayRecord.Reported.Contains(p.id)} 수신거부={DayRecord.Refused.Contains(p.id)} 위험도={DayRecord.Risk:0}");

            // 7-3. 한 마디 듣고 끊은 사람에게 다시 걸기: 알아봄 -> 그다음은 수신 거부
            Persona q = null;
            foreach (var r in ProtoGame.I.Context.Roster.Roster())
                if (r != p && r.answers && !r.needsSms && !r.decoy && !r.lead && !DayRecord.Contacted.Contains(r.id)) { q = r; break; }
            if (q != null)
            {
                CallController.I.Dial(q.phone);
                yield return WaitPhase(() => CallController.I.Phase == CallPhase.InCall, 12f);
                yield return WaitPhase(() => !CallController.I.Busy, 8f);
                yield return 0.5f;
                bool spoke = CallController.I.Speak($"{q.name} 씨 되시죠? 서울중앙지검 김 수사관입니다.");
                Log($"{q.name} 첫 통화 대사 전송={spoke}");
                yield return WaitPhase(() => !CallController.I.Busy, 8f);
                yield return 0.5f;
                // 통화가 끝나면 입금 대기가 비는지(승인번호는 통화 중에만 넣을 수 있다)
                ProtoGame.I.Context.Transfers.Pending = new PendingTransfer { code = "0000", amount = 1_000_000, victim = q };
                CallController.I.HangUp();
                Log($"통화 종료 뒤 입금 대기: {(ProtoGame.I.Pending == null ? "비워짐 -> 통과" : "남음 -> 실패")}");
                Log($"{q.name} 첫 통화 뒤 기억됨={DayRecord.Contacted.Contains(q.id)}");
                yield return 0.5f;
                CallController.I.Dial(q.phone);
                yield return WaitPhase(() => CallController.I.Phase == CallPhase.InCall, 12f);
                yield return 1.2f;
                Shot("07d_redial_recognized");
                yield return WaitPhase(() => CallController.I.Phase == CallPhase.Ended, 12f);
                CallController.I.Dial(q.phone);
                yield return WaitPhase(() => CallController.I.Phase == CallPhase.Ended, 12f);
                yield return 0.3f;
                Shot("07e_refused");
                Log($"{q.name} 재통화: 수신거부={DayRecord.Refused.Contains(q.id)} 위험도={DayRecord.Risk:0}");
                desk.Open<ListApp>();
                yield return 0.8f;
                Shot("07f_list_refused");
            }
            else Log("재통화 시험 대상 없음");

            // 7-4. 일시정지(Esc) 화면
            if (FrontEnd.QaFrontEnd && FrontEnd.I != null)
            {
                FrontEnd.I.SetPaused(true);
                yield return 0.6f;
                Shot("07g_pause");
                FrontEnd.I.SetPaused(false);
                yield return 0.3f;
            }

            // 7-5. 실제 퇴근: 17:58 로 건너뛰고 근무 종료 창, 상점까지
            CallController.I.HangUp();
            ProtoGame.I.SkipTo(17 * 60 + 58);
            yield return WaitPhase(() => ProtoGame.I.DayOver, 60f);
            Shot("08a_dayover");
            // 7-5b. 1일차 처분 연출: 총성과 섬광이 실제로 나는지
            float cullWait = 0f;
            while (GameObject.Find("Gunshot") == null && cullWait < 20f) { cullWait += 0.02f; yield return 0.02f; }
            var gun = GameObject.Find("Gunshot");
            if (gun != null)
            {
                var src = gun.GetComponent<AudioSource>();
                float dist = DeskView.I != null ? Vector3.Distance(gun.transform.position, DeskView.I.transform.position) : -1f;
                var muzzle = GameObject.Find("MuzzleFlash");
                var white = GameObject.Find("Flash");
                var img = white != null ? white.GetComponentInChildren<UnityEngine.UI.Image>() : null;
                Log($"처분 총성: 재생={src.isPlaying}, 길이 {src.clip.length:0.00}초, 소리 크기 {src.volume:0.00}, 입체감 {src.spatialBlend:0.0}, 거리 {dist:0.0}m, 리스너 볼륨 {AudioListener.volume:0.00}");
                Log($"처분 섬광: 총구 빛={(muzzle != null ? muzzle.GetComponent<Light>().intensity.ToString("0.0") : "없음")}, 화면 번쩍임 알파={(img != null ? img.color.a.ToString("0.00") : "없음")}");
                Shot("08a2_cull_flash");
                yield return 0.3f;
                Log($"처분 0.3초 뒤: 총성 재생={(src != null && src.isPlaying)}, 리스너 볼륨 {AudioListener.volume:0.00}");
                yield return 0.6f;
                Shot("08a3_cull_after");
            }
            else Log("처분 총성: 20초 안에 나오지 않음");
            yield return WaitPhase(() => { var a = desk.Get<DayEndApp>(); return ProtoGame.I.Context.Endings.Running || (a != null && a.Window != null && a.Window.IsOpen); }, 40f);
            yield return 1.0f;
            Shot("08b_dayend");
            var dayEnd = desk.Get<DayEndApp>();
            if (dayEnd != null && dayEnd.Window != null) CheckText("dayend", dayEnd.Window.transform);
            Log($"퇴근 결과: 경고 {DayRecord.Warnings}, 엔딩 진행 {ProtoGame.I.Context.Endings.Running}, 저장 {SaveFile.HasSave}");

            // 7-6. 다음 날(2일차): 씬을 다시 불러오고 와이드 모니터로 바뀌어야 함
            var cycle = UnityEngine.Object.FindAnyObjectByType<DayCycle>();
            if (!ProtoGame.I.Context.Endings.Running && cycle != null)
            {
                var oldDesk = desk;
                cycle.NextDay();
                yield return WaitPhase(() => Win98Desktop.I != null && Win98Desktop.I != oldDesk && ProtoGame.I != null && DeskView.I != null, 30f);
                yield return 5.0f;
                desk = Win98Desktop.I; view = DeskView.I;
                Log($"2일차 시작: Day={DayRecord.Day}, 와이드 모니터={ScreenMode.Applied}, 화면 {desk.Root.rect.width:0}x{desk.Root.rect.height:0}");
                CheckMouseMapping();
                view.Set(DeskView.Pose.Monitor, true);
                yield return 0.6f;
                Shot("09a_day2_monitor");
                view.Set(DeskView.Pose.Desk, true);
                yield return 1.0f;
                Shot("09b_day2_desk");
                var closeCam = Camera.main;
                view.enabled = false;
                var lcd = MonitorScreen.I.transform.parent.parent.Find("WideLCD");
                if (lcd != null)
                {
                    float fov0 = closeCam.fieldOfView;
                    closeCam.transform.position = lcd.position + lcd.rotation * new Vector3(0.45f, 0.42f, -0.62f);
                    closeCam.transform.rotation = Quaternion.LookRotation(lcd.position + new Vector3(0, 0.2f, 0) - closeCam.transform.position);
                    closeCam.fieldOfView = 45f;
                    yield return 0.3f;
                    Shot("09c_day2_monitor_side");
                    closeCam.transform.position = lcd.position + lcd.rotation * new Vector3(0.08f, 0.42f, -0.42f);
                    closeCam.transform.rotation = Quaternion.LookRotation(lcd.position + lcd.rotation * new Vector3(0.2f, 0.36f, -0.06f) - closeCam.transform.position);
                    closeCam.fieldOfView = 22f;
                    yield return 0.3f;
                    Shot("09e_lcd_edge");
                    closeCam.fieldOfView = fov0;
                }
                view.enabled = true;
                view.Set(DeskView.Pose.Monitor, true);
                foreach (var id in new[] { "list", "phone", "script", "messenger", "account", "voicechanger" }) desk.Open(id);
                yield return 0.8f;
                Shot("09d_day2_multi");
                foreach (var a in desk.Apps) if (a.Window != null && a.Window.IsOpen) CheckText("day2_" + a.Id, a.Window.transform);
                foreach (var a in desk.Apps) if (a.Window != null && a.Window.IsOpen && a.Id != "list" && a.Id != "messenger") a.Window.Close();
                yield return 0.2f;

                // 실장 순찰(개발 메뉴의 시작 버튼과 같은 입구): 발소리가 나는 순간마다 모델이 그 자리 바닥에 있는지 본다
                var patrolSfx = UnityEngine.Object.FindFirstObjectByType<ProtoAudio>();
                var devMenu = UnityEngine.Object.FindFirstObjectByType<DevMenu>();
                var startPatrol = devMenu == null ? null : (Func<bool>)typeof(DevMenu).GetField("patrol", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(devMenu);
                if (patrolSfx != null && startPatrol != null)
                {
                    int strikes0 = DayRecord.OrgStrikes;
                    DayRecord.OrgStrikes = 0;   // 떠 있는 창 때문에 적발돼도 처리 엔딩까지 가지 않게
                    var spy = new StepSpy { inner = patrolSfx };
                    ProtoSfx.Bind(spy);
                    // 책상 시점 그대로 찍는다: 걸어오는 중과 와서 선 모습이 칸막이 위로 보여야 한다
                    view.Set(DeskView.Pose.Desk, true);
                    bool started = startPatrol();
                    yield return 3.6f;
                    Shot("09f_patrol_boss_walk");
                    yield return 1.9f;
                    Shot("09g_patrol_boss_stand");
                    yield return WaitPhase(() => spy.steps >= 6, 12f);
                    yield return 0.2f;
                    bool gone = UnityEngine.Object.FindFirstObjectByType<BossWalker>() == null;
                    ProtoSfx.Bind(patrolSfx);
                    DayRecord.OrgStrikes = strikes0;
                    bool patrolOk = started && spy.steps == 6 && spy.worst < 0.2f && spy.height < 0.01f && gone;
                    Log($"실장 순찰 모델: 발소리 {spy.steps}번, 발소리와 모델 거리 최대 {spy.worst:0.000}m, 바닥에서 뜬 높이 최대 {spy.height:0.000}m, 끝난 뒤 사라짐={gone} -> {(patrolOk ? "통과" : "실패")}");
                }
                else Log("실장 순찰 모델 검증 건너뜀(ProtoAudio 또는 DevMenu 없음)");
            }
            else Log("2일차로 넘어가지 못함(엔딩 진행 중이거나 DayCycle 없음)");

            // 8. 서브 기획 앱: 4일차 상태로 바꿔 하나씩 열어 본다(저장은 하지 않음)
            DayRecord.Day = 4;
            DayRecord.Trash.Add("t5");
            VoiceDisguise.DeepVoiceFor = "kyungsoo";
            VoiceDisguise.DeepVoiceQuality = "mid";
            ProtoGame.I.Context.Unlocks.NotifyUnlocked();
            Log("4일차 열린 앱: " + string.Join(", ", System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(desk.Apps, a => a.Listed && a.Unlocked), a => a.Id)));
            Log("4일차 명단: " + ProtoGame.I.Context.Roster.Roster().Count + "명, 대본 " + ProtoGame.I.Context.Plan.Scripts().Count + "종");
            // 충성 엔딩 조건: 할당량의 120% 이상을 채운 날이 3일(서브 6장)
            int over0 = DayRecord.OverDays, warn0 = DayRecord.Warnings;
            bool met0 = DayRecord.LastMet;
            DayRecord.OverDays = 0;
            DayEvaluation.Settle(47_999_999, 40_000_000);
            int under = DayRecord.OverDays;
            DayEvaluation.Settle(48_000_000, 40_000_000);
            int at = DayRecord.OverDays;
            DayRecord.OverDays = 2;
            string two = EndingChoiceRules.Decide(EndingChoice.Continue);
            DayRecord.OverDays = 3;
            string three = EndingChoiceRules.Decide(EndingChoice.Continue);
            DayRecord.OverDays = over0; DayRecord.Warnings = warn0; DayRecord.LastMet = met0;
            Log($"충성 엔딩 조건: 120% 미만 {under}일, 120% {at}일, 초과 2일={two}, 3일={three} -> {(under == 0 && at == 1 && two == EndingId.Disposal && three == EndingId.Loyal ? "통과" : "실패")}");

            // 톡톡 AI 답장 검증(통화와 같은 기준): 상대가 "보낼게"라고 하면 입금까지 돼야 하고, 신뢰가 ComplyFloor 미만이라 막힐 때는 그 말이 올라가지 않아야 한다
            var chatApp = desk.Open<ChatApp>();
            yield return 0.3f;
            ChatTarget room = null;
            foreach (var c in ProtoGame.I.Db.chats) if (c.day <= DayRecord.Day) room = c;
            if (room != null)
            {
                var cs = DayRecord.Chat(room.id);
                const string yes = "알겠어 지금 바로 보낼게";
                cs.trust = 10f;
                FakeChatReply(chatApp, room.id, yes, "comply");
                yield return 3.5f;
                string low = cs.lines[cs.lines.Count - 1];
                bool lowPaid = cs.done, lowOk = !lowPaid && !low.Contains(yes);
                cs.trust = 30f;
                FakeChatReply(chatApp, room.id, yes, "comply");
                yield return 3.5f;
                Log($"톡톡 AI 승낙 검증({room.name}): 신뢰 10 답장 '{low}' 입금={lowPaid} -> {(lowOk ? "통과" : "실패(보낸다고 하고 입금 없음)")}, 신뢰 30 입금={cs.done} -> {(cs.done ? "통과" : "실패")}");
            }
            chatApp.Window.Close();

            view.Set(DeskView.Pose.Monitor, true);
            yield return 0.6f;
            Shot("10_desktop_day4");
            string[] subApps = { "account", "voicechanger", "chat", "sms", "deepvoice", "docgen", "trash", "mail", "news", "watch", "script", "list" };
            foreach (var id in subApps)
            {
                var app = desk.Open(id);
                if (app == null) { Log("열리지 않음: " + id); continue; }
                yield return 0.5f;
                Shot("10_" + id);
                CheckText(id, app.Window.transform);
                app.Window.Close();
                yield return 0.1f;
            }
            var shop = desk.Open<ShopApp>();
            yield return 0.5f;
            Shot("11_shop");
            CheckText("shop", shop.Window.transform);
            shop.Window.Close();
            var choice = desk.Open<ChoiceApp>();
            yield return 0.5f;
            Shot("12_choice");
            CheckText("choice", choice.Window.transform);
            choice.Window.Close();

            // 사운드 키: 코드에서 부르는 효과음이 모두 등록돼 있는지
            string[] sfx = { "chair_creak", "click", "crt_power_on", "door_heavy", "error", "footsteps_hard_floor", "notify", "paper_shuffle", "transfer_ok", "typing_burst", "window_close", "window_open" };
            var missing = new StringBuilder();
            foreach (var k in sfx) if (ProtoAudio.I == null || !ProtoAudio.I.Has(k)) missing.Append(k).Append(' ');
            Log("효과음 키 누락: " + (missing.Length == 0 ? "없음" : missing.ToString()));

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

            // 엔딩(내부고발): 제목, 후일담
            ProtoGame.I.Context.Endings.Trigger(EndingId.Whistle);
            yield return 7.5f;
            Shot("13_ending_title");
            yield return 9f;
            Shot("13b_ending_lines");
            yield return 10f;
            Shot("13c_ending_after");
        }

        // 와이드 모니터 마우스 매핑: 화면 쿼드 위 점을 카메라로 쏴서 같은 uv 가 나오는지
        static void CheckMouseMapping()
        {
            var ms = MonitorScreen.I;
            var cam = Camera.main;
            if (ms == null || ms.screenCollider == null || cam == null) { Log("마우스 매핑 점검 불가"); return; }
            var tr = ms.screenCollider.transform;
            var worst = 0f;
            foreach (var uv in new[] { new Vector2(0.1f, 0.9f), new Vector2(0.5f, 0.5f), new Vector2(0.9f, 0.1f) })
            {
                var world = tr.TransformPoint(new Vector3(uv.x - 0.5f, uv.y - 0.5f, 0f));
                var ray = new Ray(world - tr.forward * 0.3f, tr.forward);
                if (!ms.screenCollider.Raycast(ray, out var hit, 1f)) { Log("마우스 매핑: 화면에 맞지 않음 " + uv); return; }
                worst = Mathf.Max(worst, Vector2.Distance(hit.textureCoord, uv));
            }
            Log($"마우스 매핑 오차(uv) 최대 {worst:0.0000} -> {(worst < 0.01f ? "통과" : "실패")}");
        }

        // 순찰 검증용: 소리는 그대로 내면서, 발소리가 나는 순간 모델이 그 자리에서 얼마나 떨어져 있는지 적는다
        sealed class StepSpy : ISfxPlayer
        {
            public ISfxPlayer inner;
            public int steps;
            public float worst, height;

            public void Play(string key, float volume) => inner.Play(key, volume);

            public void PlayAt(string key, Vector3 pos, float volume)
            {
                inner.PlayAt(key, pos, volume);
                if (key != "footsteps_hard_floor") return;
                steps++;
                var w = UnityEngine.Object.FindFirstObjectByType<BossWalker>();
                if (w == null) { worst = float.MaxValue; return; }
                var d = w.transform.position - pos;
                height = Mathf.Max(height, Mathf.Abs(w.transform.position.y));
                d.y = 0f;
                worst = Mathf.Max(worst, d.magnitude);
            }
        }

        static void Shot(string name)
        {
            var cam = Camera.main;
            const int w = 1920, h = 1080;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            // 화면 위 오버레이(자막, 타이틀, 엔딩)도 찍히도록 잠시 카메라 캔버스로 바꾼다
            var overlays = new System.Collections.Generic.List<Canvas>();
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay && c.gameObject.activeInHierarchy) overlays.Add(c);
            cam.targetTexture = rt;
            int mask = cam.cullingMask;   // 타이틀 동안 메인 카메라가 아무것도 안 그려도 오버레이는 찍히게
            foreach (var c in overlays)
            {
                cam.cullingMask |= 1 << c.gameObject.layer;
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = cam.nearClipPlane + 0.005f + (2000 - c.sortingOrder) * 0.00001f;
            }
            Canvas.ForceUpdateCanvases();
            foreach (var c in Camera.allCameras)
                if (c.targetTexture != null && c != cam) c.Render();

            var req = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, req))
                RenderPipeline.SubmitRenderRequest(cam, req);
            else cam.Render();
            cam.targetTexture = null;
            cam.cullingMask = mask;
            foreach (var c in overlays) { c.renderMode = RenderMode.ScreenSpaceOverlay; c.worldCamera = null; }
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
