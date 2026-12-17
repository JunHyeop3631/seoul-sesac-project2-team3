using System;
using System.Collections;
using System.IO;
using System.Text;
using Game.Prototype.Voice;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Prototype.Editor
{
    // 실시간 음성 통화 자동 점검: 플레이 모드에서 A 방식으로 전화를 걸고 글자로 두 마디씩 말해 본다.
    // 마이크는 끄고, 상대 목소리는 스피커로 나온다. 결과는 ProtoCaptureOut/voice_smoke.txt
    [InitializeOnLoad]
    public static class VoiceSmokeTest
    {
        const string ActiveKey = "VoiceSmoke.Active";
        const double Timeout = 300;
        static IEnumerator routine;
        static double waitUntil, startedAt;
        static readonly StringBuilder report = new StringBuilder();

        static VoiceSmokeTest()
        {
            if (SessionState.GetBool(ActiveKey, false))
            {
                startedAt = EditorApplication.timeSinceStartup;
                EditorApplication.update += Tick;
            }
        }

        // 배치 모드: Unity.exe -batchmode -projectPath ... -executeMethod Game.Prototype.Editor.VoiceSmokeTest.Run (API 요금이 든다)
        [MenuItem("Tools/Game/Prototype/Voice Smoke Test (Play)")]
        public static void Run()
        {
            SessionState.SetBool(ActiveKey, true);
            report.Clear();
            EditorSceneManager.OpenScene(DeskSceneBuilder.ScenePath);
            startedAt = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }

        static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now - startedAt > Timeout) { Log("시간 초과"); Finish(); return; }
            if (!EditorApplication.isPlaying || ProtoGame.I == null || Win98Desktop.I == null || CallController.I == null) return;
            if (routine == null) { routine = Sequence(); CallEvents.Line += OnLine; }
            if (now < waitUntil) return;
            try
            {
                if (!routine.MoveNext()) { Finish(); return; }
                if (routine.Current is float f) waitUntil = now + f;
            }
            catch (Exception e) { Debug.LogException(e); Log("예외: " + e.Message); Finish(); }
        }

        static double lineT0;
        static void OnLine(bool player, string text) =>
            Log($"  {(player ? "나" : "상대")} +{EditorApplication.timeSinceStartup - lineT0:0.0}s: {text}");

        static void Log(string s)
        {
            report.AppendLine(s);
            Debug.Log("[VoiceSmoke] " + s);
        }

        static bool mute0;

        static IEnumerator Sequence()
        {
            mute0 = EditorUtility.audioMasterMute;
            if (Application.isBatchMode) EditorUtility.audioMasterMute = true;   // 배치 점검은 스피커로 소리를 내지 않는다
            yield return 3f;
            var cc = CallController.I;
            cc.micEnabled = false;
            var desk = Win98Desktop.I;
            var cases = new (string id, string[] lines)[]
            {
                // 의심이 많은 인물로 첫 통화(쉬움 난이도) 한 판을 끝까지 해 본다
                ("jiwoo", new[]
                {
                    "안녕하세요, 누리은행 대출상담팀입니다. 한지우 고객님 맞으시죠?",
                    "전세 보증금 때문에 대출 알아보신 조회 기록이 있어서 연락드렸어요. 청년 전세 저금리 상품으로 승인 가능하세요.",
                    "다만 학자금 대출이 남아 있으셔서 먼저 일부 상환 처리가 필요해요. 거래하시는 계좌가 누리은행이시죠?",
                    "학자금 대출 상환금 120만 원을 상환 전용 계좌로 이체해 주시면 오늘 바로 승인 나갑니다.",
                    "지금 이체 진행해 주시고 앱에 뜬 승인번호 불러 주시면 제가 바로 처리해 드릴게요.",
                }),
            };
            var mode = VoiceMode.A;
            foreach (var (pid, lines) in cases)
            {
                var p = ProtoGame.I.Db.FindById(pid);
                Log($"== {p.name} ({AiSettings.ModeLabel(mode)}) ==");
                cc.Mode = mode;
                var phone = desk.Open<PhoneApp>();
                phone.SetNumber(p.phone);
                lineT0 = EditorApplication.timeSinceStartup;
                cc.Dial(p.phone);
                for (int i = 0; i < 80 && cc.Phase != CallPhase.InCall; i++) yield return 0.25f;
                Log($"연결 {cc.Phase}, {EditorApplication.timeSinceStartup - lineT0:0.0}s, 음성={cc.Live}, 난이도={Difficulty.Names[cc.State != null ? cc.State.Tier : 0]}, 시작 신뢰={cc.State?.Trust:0}");
                for (int i = 0; i < 100 && cc.Busy; i++) yield return 0.2f;
                yield return 1.5f;
                foreach (var l in lines)
                {
                    if (cc.Phase != CallPhase.InCall) break;
                    for (int i = 0; i < 60 && cc.VoiceStatus == "상대가 말하는 중"; i++) yield return 0.2f;
                    lineT0 = EditorApplication.timeSinceStartup;
                    bool ok = cc.Speak(l);
                    yield return 0.2f;
                    for (int i = 0; i < 200 && cc.Busy; i++) yield return 0.2f;
                    var s = cc.State;
                    Log($"  보냄={ok} 첫소리={cc.LastLatency:0.00}s 판정까지={EditorApplication.timeSinceStartup - lineT0:0.0}s 신뢰={s?.Trust:0} 기분={s?.Mood:0} 단계={s?.Stage} {cc.Phase}");
                }
                for (int i = 0; i < 60 && cc.VoiceStatus == "상대가 말하는 중"; i++) yield return 0.2f;
                Log("입금 대기: " + (ProtoGame.I.Pending != null ? ProtoGame.I.Pending.code : "없음"));
                cc.HangUp();
                yield return 1.5f;
            }

            // 톡톡 AI 답장: 말 한 번, 송금 요청 한 번
            DayRecord.Day = 4;
            ProtoGame.I.Context.Unlocks.NotifyUnlocked();
            var chat = desk.Open<ChatApp>();
            yield return 0.5f;
            ChatTarget room = null;
            foreach (var c in ProtoGame.I.Db.chats) if (c.day <= DayRecord.Day) { room = c; break; }
            var save = DayRecord.Chat(room.id);
            Log($"== 톡톡 {room.name} ({room.kind}), 시작 신뢰={save.trust:0} ==");
            var input = chat.Window.transform.GetComponentInChildren<TMP_InputField>(true);
            foreach (var msg in new[] { "엄마 나야. 폰 액정이 깨져서 수리 맡기고 컴퓨터로 톡하는 중이야", null })
            {
                int n = save.lines.Count;
                lineT0 = EditorApplication.timeSinceStartup;
                if (msg != null) { input.text = msg; input.onSubmit.Invoke(msg); }
                else foreach (var b in chat.Window.transform.GetComponentsInChildren<Button>(true))
                    if (b.GetComponentInChildren<TextMeshProUGUI>()?.text == "송금 요청") b.onClick.Invoke();
                for (int i = 0; i < 160 && save.lines.Count < n + 2; i++) yield return 0.25f;
                yield return 0.5f;
                Log($"  {EditorApplication.timeSinceStartup - lineT0:0.0}s 신뢰={save.trust:0} 입금={save.done} 차단={save.burned}");
                for (int i = n; i < save.lines.Count; i++) Log("    " + save.lines[i]);
            }
        }

        static void Finish()
        {
            EditorApplication.update -= Tick;
            CallEvents.Line -= OnLine;
            SessionState.SetBool(ActiveKey, false);
            routine = null;
            var dir = Path.GetFullPath("ProtoCaptureOut");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "voice_smoke.txt"), report.ToString(), Encoding.UTF8);
            EditorUtility.audioMasterMute = mute0;
            if (Application.isBatchMode) EditorApplication.Exit(0);
            else EditorApplication.isPlaying = false;
        }
    }
}
