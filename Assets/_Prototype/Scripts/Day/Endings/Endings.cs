using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 엔딩 다섯 가지와 피해자 후일담(서브 6장).
    // 처리(미달 경고 2회, 순찰 적발 3회), 검거(위험도 100), 충성, 탈출, 내부고발(5일차 선택).
    public class Endings : MonoBehaviour
    {
        public const string Disposal = "disposal", Arrest = "arrest", Loyal = "loyal", Escape = "escape", Whistle = "whistle";
        public const string Continue = "continue", Send = "send", Run = "run";

        public static Endings I { get; private set; }
        public static bool Running { get; private set; }
        public static string Last { get; private set; }

        CanvasGroup group;
        Transform panel;
        bool waitKey;

        void Awake() { I = this; Running = false; }

        public static void Trigger(string id)
        {
            if (Running || I == null) return;
            Running = true;
            Last = id;
            I.StartCoroutine(I.Play(id));
        }

        // 5일차 퇴근 뒤 선택(서브 1장). 조건은 화면에 알려 주지 않고, 모자라면 처리 엔딩.
        public static void Choose(string choice)
        {
            string ending;
            switch (choice)
            {
                case Continue: ending = DayRecord.OverDays >= 4 ? Loyal : Disposal; break;
                case Send:
                    ending = DayRecord.EvidenceCount("call_") >= 3 && DayRecord.EvidenceCount("acct_") >= 2 && DayRecord.EvidenceCount("watch_") >= 1
                        ? Whistle : Disposal;
                    break;
                default: ending = DayRecord.Trash.Count >= 5 && DayRecord.ZipOpened ? Escape : Disposal; break;
            }
            Debug.Log($"[Proto] 5일차 선택 {choice} -> {ending}");
            Trigger(ending);
        }

        IEnumerator Play(string id)
        {
            var g = ProtoGame.I.Context;
            g.Clock.Paused = true;
            g.Coworkers.Active = false;
            CallController.I?.HangUp();
            ProtoGame.I.Context.Pause.Set(false);

            // 엔딩 직전 연출
            switch (id)
            {
                case Arrest:
                    LeaderboardTv.I?.Breaking($"[속보] 보이스피싱 콜센터 급습... 상담원 '{g.Scores.Player.name}' 등 현장 검거");
                    DeskView.I?.Set(DeskView.Pose.Tv);
                    ProtoSfx.Play("door_heavy", 1f);
                    yield return new WaitForSeconds(1.2f);
                    for (int i = 0; i < 3; i++) { ProtoSfx.Play("footsteps_hard_floor", 0.9f); yield return new WaitForSeconds(0.7f); }
                    yield return new WaitForSeconds(2.5f);
                    break;
                case Disposal:
                    for (int i = 0; i < 3; i++) { ProtoSfx.Play("footsteps_hard_floor", 0.5f + i * 0.2f); yield return new WaitForSeconds(0.9f); }
                    DeskView.I?.Kick(0.6f);
                    ProtoSfx.Play("chair_creak", 1f);
                    yield return new WaitForSeconds(1.2f);
                    ProtoSfx.Play("door_heavy", 0.8f);
                    yield return new WaitForSeconds(1f);
                    break;
                case Escape:
                    ProtoSfx.Play("chair_creak", 0.8f);
                    yield return new WaitForSeconds(0.8f);
                    ProtoSfx.Play("footsteps_hard_floor", 0.6f);
                    yield return new WaitForSeconds(1.2f);
                    break;
                case Whistle:
                    ProtoSfx.Play("notify", 0.8f);
                    yield return new WaitForSeconds(1.5f);
                    break;
                case Loyal:
                    ProtoSfx.Play("notify", 0.6f);
                    yield return new WaitForSeconds(1f);
                    break;
            }

            Build();
            float t = 0f;
            while (t < 2f) { t += Time.unscaledDeltaTime; group.alpha = Mathf.SmoothStep(0, 1, t / 2f); AudioListener.volume = Mathf.Lerp(ProtoSettings.Master, ProtoSettings.Master * 0.25f, t / 2f); yield return null; }
            group.alpha = 1f;
            g.Coworkers.Active = false;

            var text = Find(id);
            yield return Line(text.title, 40, new Color(0.85f, 0.85f, 0.85f), 1.2f);
            foreach (var l in text.lines) yield return Line(l, 22, new Color(0.7f, 0.7f, 0.7f), 2.6f);
            yield return Wait(2f);
            Clear();

            // 피해자 후일담: 받아 낸 금액이 큰 순서로 최대 3명
            var victims = new List<DayRecord.Victim>(DayRecord.Victims);
            victims.Sort((a, b) => b.amount.CompareTo(a.amount));
            yield return Line("그 뒤", 30, new Color(0.8f, 0.8f, 0.8f), 1.2f);
            if (victims.Count == 0) yield return Line("이번 근무에서 송금한 사람은 없었다.", 20, new Color(0.6f, 0.6f, 0.6f), 2f);
            var seen = new HashSet<string>();
            int shown = 0;
            foreach (var v in victims)
            {
                if (shown >= 3 || !seen.Add(v.id)) continue;
                shown++;
                string body = string.IsNullOrEmpty(v.aftermath) ? $"{v.name} 씨는 {Money.Won(v.amount)}을 잃었다. 대출로 메웠다." : v.aftermath;
                if (v.frozen) body += " 지급정지 덕분에 일부는 돌려받았지만, 나머지는 끝내 찾지 못했다.";
                yield return Line(body, 19, new Color(0.62f, 0.62f, 0.62f), 4.5f, true);
            }
            yield return Wait(2.5f);
            Clear();

            long total = DayRecord.Total + g.Scores.Player.amount;
            yield return Line("근무 기록 종료", 44, new Color(0.78f, 0.78f, 0.78f), 0.8f);
            yield return Line($"{DayRecord.Day}일 근무   누적 실적 {Money.Won(total)}", 24, new Color(0.5f, 0.5f, 0.5f), 1.2f);
            bool restartDay1 = id == Disposal;
            yield return Line(restartDay1 ? "아무 키나 누르면 1일차부터" : "아무 키나 누르면 처음 화면으로", 20, new Color(0.35f, 0.35f, 0.35f), 0.5f);

            waitKey = true;
            while (!AnyKey()) yield return null;
            SaveFile.DeleteSave();
            DayRecord.Reset();
            Watch.Entries.Clear();
            if (!restartDay1) { DayRecord.Booted = false; DayRecord.OpeningShown = false; }
            Running = false;
            ProtoGame.I.Context.Reloader.Reload();
        }

        static EndingText Find(string id)
        {
            var db = ProtoGame.I.Context.Db;
            if (db.endings != null) foreach (var e in db.endings) if (e.id == id) return e;
            return new EndingText { id = id, title = "끝", lines = new string[0] };
        }

        static bool AnyKey()
        {
            var kb = Keyboard.current;
            return (kb != null && kb.anyKey.wasPressedThisFrame) || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
        }

        IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds && !AnyKey()) { t += Time.unscaledDeltaTime; yield return null; }
            yield return null;
        }

        IEnumerator Line(string s, float size, Color c, float hold, bool wrap = false)
        {
            var o = new GameObject("Line", typeof(RectTransform));
            o.transform.SetParent(panel, false);
            var t = o.AddComponent<TextMeshProUGUI>();
            if (Win98.Font) t.font = Win98.Font;
            t.text = s;
            t.fontSize = size;
            t.color = c;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.lineSpacing = 12;
            t.alpha = 0f;
            var le = o.AddComponent<LayoutElement>();
            le.preferredWidth = 1200;
            float a = 0f;
            while (a < 0.8f) { a += Time.unscaledDeltaTime; t.alpha = a / 0.8f; yield return null; }
            t.alpha = 1f;
            yield return Wait(hold);
        }

        void Clear()
        {
            for (int i = panel.childCount - 1; i >= 0; i--) Destroy(panel.GetChild(i).gameObject);
        }

        void Build()
        {
            var go = new GameObject("Ending", typeof(Canvas), typeof(CanvasGroup), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1001;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            group = go.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = true;
            var bg = new GameObject("Black", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            bg.GetComponent<Image>().color = Color.black;
            ((RectTransform)bg.transform).Fill();
            var p = new GameObject("Panel", typeof(RectTransform));
            p.transform.SetParent(go.transform, false);
            ((RectTransform)p.transform).Fill(260, 120, 260, 120);
            var vl = p.AddComponent<VerticalLayoutGroup>();
            vl.childAlignment = TextAnchor.MiddleCenter;
            vl.spacing = 26;
            vl.childControlHeight = true; vl.childControlWidth = true;
            vl.childForceExpandHeight = false; vl.childForceExpandWidth = true;
            panel = p.transform;
        }
    }
}
