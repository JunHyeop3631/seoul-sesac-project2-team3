using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Game.Prototype
{
    // 근무 중 이벤트(서브 8·9장)와 사내 방송(메인 6-8).
    // - 실장님 순찰: 발소리가 다가오면 업무 화면으로 돌아가야 함. 들키면 조직 의심 +1, 3번이면 처리
    // - 업무와 상관없는 앱을 오래 열면 경고
    // - 정전: 통화가 끊기고 시계가 멈춤. 어둠 속에서 휴지통을 몰래 볼 기회(순찰 없음)
    // - 동료 탈주: 동료 하나가 사라지고 다음 날 할당량이 오름
    // - TV 대형 성공: 실장님이 "다들 봤지?" 하며 할당량을 올림
    // - 바깥 메일, 위험도 80 경고
    public class EventDirector : MonoBehaviour, IBlackoutState
    {
        public static EventDirector I { get; private set; }

        [Header("순찰")]
        public Vector2 patrolEvery = new Vector2(140f, 240f);
        public float patrolWarning = 5f;
        [Header("딴짓 감시")]
        public float slackSeconds = 45f;
        public float slackCooldown = 90f;
        [Header("정전")]
        public float blackoutSeconds = 35f;

        public bool Blackout { get; private set; }
        public bool PatrolComing { get; private set; }
        public event System.Action<string> Broadcasted;

        float patrolTimer, slackTimer, slackWait;
        float blackoutAt = -1f, escapeAt = -1f, mailAt = -1f;
        bool quotaRaisedToday, riskWarned;
        readonly List<(Light light, float intensity)> lights = new List<(Light, float)>();

        // 사내 방송 자막
        Canvas subCanvas;
        TextMeshProUGUI subText;
        float subTimer;
        static AudioClip chime;

        void Awake() => I = this;

        void Start()
        {
            patrolTimer = Random.Range(patrolEvery.x, patrolEvery.y);
            var g = ProtoGame.I.Context;
            g.Scores.Success += OnSuccess;
            ProtoGame.I.Context.Risk.RiskChanged += OnRisk;
            // 하루 이벤트 시각(게임 분)
            if (ProtoGame.I.Context.Plan.HasEvent("blackout")) blackoutAt = Random.Range(11 * 60f, 14 * 60f);
            if (ProtoGame.I.Context.Plan.HasEvent("escape")) escapeAt = Random.Range(12 * 60f, 15 * 60f);
            if (g.Db.mails != null)
                foreach (var m in g.Db.mails)
                    if (m.day == DayRecord.Day && !m.draft) { mailAt = Random.Range(10 * 60f, 13 * 60f); break; }
            BuildSubtitle();
        }

        void OnDestroy()
        {
            if (ProtoGame.I != null) ProtoGame.I.Context.Scores.Success -= OnSuccess;
            if (ProtoGame.I != null) ProtoGame.I.Context.Risk.RiskChanged -= OnRisk;
            RestoreLights();
        }

        void Update()
        {
            var g = ProtoGame.I != null ? ProtoGame.I.Context : null;
            if (subTimer > 0f)
            {
                subTimer -= Time.unscaledDeltaTime;
                if (subTimer <= 0f && subCanvas != null) subCanvas.gameObject.SetActive(false);
            }
            if (g == null || g.Clock.DayOver || Endings.Running || g.Pause.Paused || !DayRecord.Booted) return;

            if (blackoutAt > 0f && g.Clock.Minutes >= blackoutAt) { blackoutAt = -1f; StartCoroutine(BlackoutRoutine()); }
            if (escapeAt > 0f && g.Clock.Minutes >= escapeAt) { escapeAt = -1f; CoworkerEscape(); }
            if (mailAt > 0f && g.Clock.Minutes >= mailAt) { mailAt = -1f; ProtoGame.I.Context.Mail?.Arrive(); }

            if (DayRecord.Day >= 2 && !Blackout)
            {
                Patrol();
                Slack();
            }
        }

        // ---------- 순찰 ----------

        void Patrol()
        {
            if (PatrolComing) return;
            patrolTimer -= Time.deltaTime;
            if (patrolTimer > 0f) return;
            patrolTimer = Random.Range(patrolEvery.x, patrolEvery.y);
            StartCoroutine(PatrolRoutine());
        }

        IEnumerator PatrolRoutine()
        {
            PatrolComing = true;
            var view = DeskView.I;
            Vector3 back = view != null ? view.transform.position - view.transform.forward * 4f + view.transform.right * 2f : Vector3.zero;
            Vector3 near = view != null ? view.transform.position - view.transform.forward * 1.2f : Vector3.zero;
            float t = 0f;
            int steps = 0;
            while (t < patrolWarning)
            {
                // 뒤쪽에서 가까워지는 발소리
                float k = t / patrolWarning;
                ProtoSfx.PlayAt("footsteps_hard_floor", Vector3.Lerp(back, near, k), 0.35f + 0.5f * k);
                steps++;
                yield return new WaitForSeconds(1.1f);
                t += 1.1f;
            }
            // 실장님이 등 뒤에 섬: 업무와 상관없는 창이 떠 있으면 들킴
            var caught = CaughtApp();
            if (caught != null)
            {
                DayRecord.OrgStrikes++;
                BossScript.I?.PostLine(b => b.patrolCaught);
                Watch.Log($"순찰 중 '{caught.Title}' 화면 적발 ({DayRecord.OrgStrikes}/3)");
                ProtoSfx.Play("error", 0.5f);
                if (DayRecord.OrgStrikes >= 3) Endings.Trigger(Endings.Disposal);
            }
            else Watch.Log("순찰: 이상 없음");
            yield return new WaitForSeconds(1.5f);
            ProtoSfx.PlayAt("footsteps_hard_floor", back, 0.25f);
            PatrolComing = false;
        }

        static ProtoApp CaughtApp()
        {
            var d = Win98Desktop.I;
            if (d == null) return null;
            // 고개를 들고 TV 나 책상을 보고 있어도 화면은 그대로 보인다
            foreach (var a in d.Apps)
                if (!a.Work && a.Window != null && a.Window.Visible) return a;
            return null;
        }

        // ---------- 딴짓 감시(서브 8장) ----------

        void Slack()
        {
            if (slackWait > 0f) slackWait -= Time.deltaTime;
            var f = Win98Desktop.I != null ? Win98Desktop.I.Focused : null;
            if (f == null || f.App.Work || !f.Visible) { slackTimer = 0f; return; }
            slackTimer += Time.deltaTime;
            if (slackTimer >= slackSeconds && slackWait <= 0f)
            {
                slackTimer = 0f;
                slackWait = slackCooldown;
                BossScript.I?.PostLine(b => b.slack);
                Watch.Log($"업무 외 프로그램 '{f.App.Title}' {Mathf.RoundToInt(slackSeconds)}초 이상 사용");
            }
        }

        // ---------- 정전 ----------

        IEnumerator BlackoutRoutine()
        {
            Blackout = true;
            var g = ProtoGame.I.Context;
            g.Clock.Paused = true;
            CallController.I?.HangUp(CallController.CutByBlackout);
            lights.Clear();
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l == null || !l.enabled) continue;
                lights.Add((l, l.intensity));
            }
            foreach (var f in FindObjectsByType<FluorescentFlicker>(FindObjectsSortMode.None)) f.enabled = false;
            foreach (var (l, i) in lights) l.intensity = i * 0.04f;
            ProtoAudio.I?.DuckAmbient(0.15f);
            ProtoSfx.Play("error", 0.3f);
            Watch.Log("정전 발생");
            yield return new WaitForSeconds(2.5f);
            BossScript.I?.PostLine(b => b.blackout);
            yield return new WaitForSeconds(blackoutSeconds);
            // 형광등이 깜빡이며 다시 들어온다
            for (int i = 0; i < 4; i++)
            {
                foreach (var (l, v) in lights) if (l) l.intensity = v * (i % 2 == 0 ? 0.8f : 0.1f);
                yield return new WaitForSeconds(0.12f);
            }
            RestoreLights();
            ProtoAudio.I?.DuckAmbient(1f);
            g.Clock.Paused = false;
            Blackout = false;
            Broadcast("전력 복구. 끊긴 통화는 다시 걸 것.");
        }

        void RestoreLights()
        {
            foreach (var (l, i) in lights) if (l) l.intensity = i;
            lights.Clear();
            foreach (var f in FindObjectsByType<FluorescentFlicker>(FindObjectsSortMode.None)) f.enabled = true;
        }

        // ---------- 동료 탈주 ----------

        void CoworkerEscape()
        {
            var g = ProtoGame.I.Context;
            var pool = g.Scores.Coworkers();
            if (pool.Count < 3) return;
            var ranked = g.Scores.Ranked();
            ranked.RemoveAll(a => a.isPlayer);
            var gone = ranked[Random.Range(0, ranked.Count - 1)];   // 꼴찌는 남겨 둔다(정리 대상)
            ProtoGame.I.Context.Seats.HideSeat(gone.name);
            g.Scores.RemoveAgent(gone);
            DayRecord.QuotaBonusTomorrow += ProtoGame.I.Context.Plan.BaseQuota / 10;
            Broadcast($"{gone.name} 자리 비었음. 찾는 중. 다들 자리 지킬 것.");
            ProtoSfx.Play("door_heavy", 0.6f);
            Watch.Log($"동료 {gone.name} 이탈");
        }

        // ---------- 대형 성공과 위험도 ----------

        void OnSuccess(Agent a, long amount)
        {
            if (a.isPlayer || amount < 30_000_000 || DayRecord.Day < 2 || quotaRaisedToday) return;
            quotaRaisedToday = true;
            StartCoroutine(RaiseLater());
        }

        IEnumerator RaiseLater()
        {
            yield return new WaitForSeconds(4f);
            ProtoGame.I.Context.Scores.RaiseQuota(5_000_000);
            BossScript.I?.PostLine(b => b.quotaUp);
            LeaderboardTv.I?.Notice("공지", "금일 할당량 500만 원 인상");
        }

        void OnRisk(float risk, string reason)
        {
            if (risk >= 80f && !riskWarned)
            {
                riskWarned = true;
                BossScript.I?.PostLine(b => b.riskHigh);
                LeaderboardTv.I?.Breaking("[속보] 경찰, 보이스피싱 발신 기지 위치 추적 중... \"이번 주 안에 검거\"");
            }
        }

        // ---------- 사내 방송(메인 6-8) ----------

        public void Broadcast(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (chime == null) chime = MakeChime();
            ProtoAudio.I?.PlayClip(chime, 0.5f);
            LeaderboardTv.I?.Notice("사내 방송", text);
            ShowSubtitle("[사내 방송] " + text, 6f);
            Broadcasted?.Invoke(text);
        }

        // 띵-동 두 음
        static AudioClip MakeChime()
        {
            int rate = 44100;
            int n = (int)(rate * 1.4f);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float f = t < 0.55f ? 784f : 622f;
                float local = t < 0.55f ? t : t - 0.55f;
                float env = Mathf.Exp(-local * 3.2f) * Mathf.Clamp01(local * 60f);
                data[i] = (Mathf.Sin(2f * Mathf.PI * f * t) * 0.6f + Mathf.Sin(4f * Mathf.PI * f * t) * 0.15f) * env * 0.5f;
            }
            var clip = AudioClip.Create("chime", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // ---------- 화면 아래 자막(서브 12장 자막 설정) ----------

        void BuildSubtitle()
        {
            var go = new GameObject("Subtitles", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            subCanvas = go.GetComponent<Canvas>();
            subCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            subCanvas.sortingOrder = 500;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 1f;
            var bg = new GameObject("Bg", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            var brt = (RectTransform)bg.transform;
            brt.anchorMin = new Vector2(0.15f, 0.04f); brt.anchorMax = new Vector2(0.85f, 0.04f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.sizeDelta = new Vector2(0, 90);
            var img = bg.GetComponent<Image>();
            img.color = new Color(0, 0, 0, 0.55f);
            img.raycastTarget = false;
            var tgo = new GameObject("Text", typeof(RectTransform));
            tgo.transform.SetParent(bg.transform, false);
            subText = tgo.AddComponent<TextMeshProUGUI>();
            if (Win98.Font) subText.font = Win98.Font;
            subText.alignment = TextAlignmentOptions.Center;
            subText.color = new Color(0.92f, 0.92f, 0.92f);
            subText.raycastTarget = false;
            ((RectTransform)tgo.transform).Fill(20, 8, 20, 8);
            subCanvas.gameObject.SetActive(false);
            CallEvents.Line += OnCallLine;
        }

        // 모니터를 보고 있지 않을 때 상대 말을 자막으로 띄운다
        void OnCallLine(bool player, string text)
        {
            if (!ProtoSettings.Subtitles || player || string.IsNullOrEmpty(text) || text.StartsWith("[")) return;
            if (DeskView.I != null && DeskView.I.pose == DeskView.Pose.Monitor) return;
            var who = CallController.I != null && CallController.I.State != null ? CallController.I.State.Persona.name : "상대";
            ShowSubtitle($"{who}: {text}", 5f);
        }

        public void ShowSubtitle(string text, float seconds)
        {
            if (subCanvas == null) return;
            subText.fontSize = ProtoSettings.SubtitleSizes[ProtoSettings.SubtitleSize];
            subText.text = text;
            var brt = (RectTransform)subText.transform.parent;
            brt.sizeDelta = new Vector2(0, subText.fontSize * 2.6f);
            subCanvas.gameObject.SetActive(true);
            subTimer = seconds;
        }

        void OnDisable() => CallEvents.Line -= OnCallLine;
    }
}
