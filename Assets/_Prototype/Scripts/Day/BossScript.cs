using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Prototype
{
    // 실장님 업무 메신저. 이벤트마다 proto_data.json 의 boss 문장 중 하나를 보낸다.
    // 대사는 기획이 나중에 전부 다시 쓴다(반말 예정). 여기서는 흐름만 맞춘다.
    public class BossScript : MonoBehaviour, IBossFeed, IBossVoice
    {
        public static BossScript I { get; private set; }

        public readonly List<BossMessage> Log = new List<BossMessage>();
        IReadOnlyList<BossMessage> IBossFeed.Log => Log;
        public event Action<BossMessage> Posted;

        public float firstMessageDelay = 2.5f;
        public float idleSeconds = 150f;
        public float watchSeconds = 30f;      // 모니터에서 눈을 뗀 채 이만큼 지나면 감시 메시지
        public float watchCooldown = 90f;
        public float threatMinutes = 16 * 60; // 이 시각에 할당량 절반도 못 채웠으면 협박 1회
        float idleTimer, startTimer, awayTimer, watchWait;
        bool started, threatened;
        int hangups;

        // 첫 안내가 지켜보는 앱의 id
        const string ListAppId = "list", ScriptAppId = "script";

        ProtoDatabase db;
        IScoreboard scores;
        IClueBook clues;
        IWorkClock clock;
        IDayPlan plan;
        ICallStatus calls;
        IDesktopView desktop;
        IAppLauncher launcher;
        IEndingTrigger endings;
        IDeskCamera view;

        // 조립 지점이 Awake 전에 부른다
        public void Bind(ProtoDatabase db, IScoreboard scores, IClueBook clues, IWorkClock clock, IDayPlan plan, ICallStatus calls, IDesktopView desktop, IAppLauncher launcher, IEndingTrigger endings, IDeskCamera view)
        {
            this.db = db;
            this.scores = scores;
            this.clues = clues;
            this.clock = clock;
            this.plan = plan;
            this.calls = calls;
            this.desktop = desktop;
            this.launcher = launcher;
            this.endings = endings;
            this.view = view;
        }

        void Awake() => I = this;

        void OnEnable()
        {
            CallEvents.HungUp += OnHungUp;
            CallEvents.PhaseChanged += OnPhase;
        }

        void OnDisable()
        {
            CallEvents.HungUp -= OnHungUp;
            CallEvents.PhaseChanged -= OnPhase;
            if (scores != null) { scores.Success -= OnSuccess; clues.ClueAdded -= OnClue; }
            if (guideHooked)
            {
                if (desktop != null) desktop.AppOpened -= OnAppOpened;
                if (clues != null) clues.Searched -= OnSearched;
                CallEvents.TransferPromised -= OnPromised;
            }
        }

        void Start()
        {
            scores.Success += OnSuccess;
        }

        void Update()
        {
            if (!started)
            {
                startTimer += Time.deltaTime;
                if (startTimer >= firstMessageDelay)
                {
                    started = true;
                    var b = db.boss;
                    if (DayRecord.Day == 2 && b?.seat != null) Post(Pick(b.seat));
                    var lines = b?.start;
                    if (lines != null)
                        for (int i = 0; i < lines.Length; i++) Post(lines[i]);
                    // 그날 새로 열린 수법과 앱 안내(메인 6-3, 서브 1장)
                    var today = db.DayExact(DayRecord.Day);
                    if (today?.unlockNote != null) foreach (var n in today.unlockNote) Post(n);
                    if (DayRecord.Warnings > 0) Post(Pick(b?.warned));
                    if (scores.QuotaBonus > 0) Post(Pick(b?.escape));
                    if (plan.Crackdown) Post(Pick(b?.crackdown));
                    StartGuide();
                }
                return;
            }
            if (clock.DayOver || clock.Paused || endings.Running) return;

            Watch();
            if (!threatened && clock.Minutes >= threatMinutes && scores.Player.amount < scores.Quota / 2)
            {
                threatened = true;
                Post(Pick(db.boss?.threat));
            }

            idleTimer += Time.deltaTime;
            if (idleTimer >= idleSeconds)
            {
                idleTimer = 0f;
                Post(Pick(db.boss?.idle));
            }
        }

        // 감시: 통화 중이 아닐 때 모니터 말고 다른 곳을 오래 보고 있으면 한마디
        void Watch()
        {
            if (watchWait > 0f) watchWait -= Time.deltaTime;
            var call = calls;
            bool inCall = call != null && (call.Phase == CallPhase.Ringing || call.Phase == CallPhase.InCall);
            if (view == null || view.AtMonitor || inCall)
            {
                awayTimer = 0f;
                return;
            }
            awayTimer += Time.deltaTime;
            if (awayTimer >= watchSeconds && watchWait <= 0f)
            {
                awayTimer = 0f;
                watchWait = watchCooldown;
                Post(Pick(db.boss?.watch));
            }
        }

        // 최하위 처분 직전(DayCycle 이 부름)
        public void Cull() => Post(Pick(db.boss?.cull));

        // 퇴근 평가(DayCycle 이 부름)
        public void DayEnd(bool met, int warnings)
        {
            var b = db.boss;
            if (met)
            {
                Post(Pick(b?.evalPass));
                Post(Pick(b?.dayEnd));
            }
            else if (warnings >= DayRecord.MaxWarnings) Post(Pick(b?.fired));
            else Post(Pick(b?.evalFail));
        }

        void OnPhase(CallPhase p)
        {
            if (p == CallPhase.InCall)
            {
                idleTimer = 0f;
                if (guideStep >= 0 && guideStep < 4) guideStep = 4;   // 안내보다 먼저 전화를 걸었으면 '전화 걸어'는 건너뜀
            }
        }

        // ---------- 첫 안내(메인 6-11) ----------
        // 첫 송금 전까지 할 일이 바뀔 때마다 다음 할 일을 한 줄씩 알려 준다.
        // 0 명단 열기 -> 1 SNS 검색 -> 2 게시물 메모 -> 3 대본 확인 -> 4 전화 걸기 -> 5 승인번호 입력
        int guideStep = -1;
        bool guideHooked;

        void StartGuide()
        {
            if (db.boss?.guide == null || scores.Player.count > 0 || DayRecord.Total > 0 || DayRecord.Day > 1) return;
            guideStep = 0;
            Post(db.boss.guide[0]);
            if (!guideHooked)
            {
                guideHooked = true;
                if (desktop != null) desktop.AppOpened += OnAppOpened;
                clues.Searched += OnSearched;
                clues.ClueAdded += OnClue;
                CallEvents.TransferPromised += OnPromised;
            }
            var list = launcher != null ? launcher.Find(ListAppId) : null;
            if (list != null && list.Window != null && list.Window.Visible) Guide(1);
        }

        void OnAppOpened(ProtoApp a)
        {
            if (a?.Id == ListAppId) Guide(1);
            else if (a?.Id == ScriptAppId && guideStep == 3) Guide(4);
        }
        void OnSearched(string q) => Guide(2);
        void OnClue(string pid, string cid) => Guide(3);
        void OnPromised(string code, long amount) => Guide(5);

        // step 번째 안내를 보낸다(이미 지나간 단계면 무시). 앞 단계를 건너뛰어도 다음 할 일만 알려 준다.
        void Guide(int step)
        {
            var lines = db != null ? db.boss?.guide : null;
            if (guideStep < 0 || lines == null || step <= guideStep || step >= lines.Length) return;
            if (scores.Player.count > 0) { guideStep = -1; return; }
            guideStep = step;
            Post(lines[step]);
        }

        public void PostLine(Func<BossLines, string[]> pick)
        {
            var b = db != null ? db.boss : null;
            if (b != null) Post(Pick(pick(b)));
        }

        void OnHungUp(string reason)
        {
            if (reason != "상대가 끊음") return;
            hangups++;
            if (hangups == 1 || hangups % 2 == 0) Post(Pick(db.boss?.hangup));
        }

        void OnSuccess(Agent a, long amount)
        {
            if (a.isPlayer)
            {
                idleTimer = 0f;
                guideStep = -1;
                Post(Pick(db.boss?.success));
            }
            else if (amount >= 30_000_000)
            {
                Post(Pick(db.boss?.coworkerBig));
            }
        }

        public void Post(string text, bool fromBoss = true)
        {
            if (string.IsNullOrEmpty(text)) return;
            var m = new BossMessage { fromBoss = fromBoss, time = clock.ClockText, text = text };
            Log.Add(m);
            Posted?.Invoke(m);
        }

        public static string Pick(string[] lines) =>
            lines == null || lines.Length == 0 ? null : lines[Random.Range(0, lines.Length)];
    }
}
