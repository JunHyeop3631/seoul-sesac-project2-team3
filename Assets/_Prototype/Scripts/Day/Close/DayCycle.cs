using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Prototype
{
    // 18시가 되면 진행 중인 통화를 마저 끝내게 두고, 평가 후 근무 종료 창이나 해고 화면을 띄운다.
    public class DayCycle : MonoBehaviour, IDayClose
    {
        public float evalDelay = 1.5f;
        public float resultDelay = 2.5f;
        public int[] cullDays = { 1 };          // 이 날 퇴근 때 순위표 최하위 한 명을 처분한다
        public string gunshotClip = "Proto/Audio/gunshot";

        // 퇴근 절차가 여는 창의 앱 id
        const string LeaveAppId = "leave", DayEndAppId = "dayend", ChoiceAppId = "choice", ShopAppId = "shop";

        bool ended, awaitingNext, leaving;
        IWorkClock clock;
        IScoreboard scores;
        ICallStatus calls;
        IMuleAccount mule;
        IBossVoice boss;
        IRiskMeter risk;
        IAppLauncher launcher;
        ISceneReloader reloader;
        ICoworkerSeats seats;
        IEndingTrigger endings;
        CullScene cull;
        GameOverScreen gameOver;
        DevKeys devKeys;

        // 조립 지점이 Start 전에 부른다
        public void Init(IWorkClock clock, IScoreboard scores, ICallStatus calls, IMuleAccount mule, IBossVoice boss, IRiskMeter risk, IAppLauncher launcher,
            ISceneReloader reloader, ICoworkerSeats seats, IEndingTrigger endings, CullScene cull, GameOverScreen gameOver, DevKeys devKeys)
        {
            this.clock = clock;
            this.scores = scores;
            this.calls = calls;
            this.mule = mule;
            this.boss = boss;
            this.risk = risk;
            this.launcher = launcher;
            this.reloader = reloader;
            this.seats = seats;
            this.endings = endings;
            this.cull = cull;
            this.gameOver = gameOver;
            this.devKeys = devKeys;
        }

        void Start()
        {
            AudioListener.volume = ProtoSettings.Master;
            clock.DayEnded += OnDayEnded;
            scores.Success += OnSuccess;
            // 전날 처분된 자리는 비워 둔다(의자만 남음)
            foreach (var name in DayRecord.Removed) seats.HideSeat(name);
        }

        void OnDestroy()
        {
            if (clock != null) { clock.DayEnded -= OnDayEnded; scores.Success -= OnSuccess; }
        }

        void Update()
        {
            devKeys.Tick(ended, leaving);

            // 근무 종료 창을 닫아 버려도 다음 날로 넘어갈 길이 남도록 다시 연다
            if (awaitingNext && !leaving && launcher != null)
            {
                var app = launcher.Find(DayEndAppId);
                if (app != null && app.Window != null && !app.Window.IsOpen) launcher.Open(app.Id);
            }

            if (gameOver.Ready && !leaving)
            {
                var kb = Keyboard.current;
                bool any = (kb != null && kb.anyKey.wasPressedThisFrame) ||
                           (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
                if (any)
                {
                    DayRecord.Reset();
                    Reload();
                }
            }
        }

        // 할당량을 넘긴 송금이 들어오면 퇴근 창을 띄운다(통화가 끝난 뒤)
        void OnSuccess(Agent a, long amount)
        {
            if (!a.isPlayer || ended || clock.DayOver || scores.Player.amount < scores.Quota) return;
            StartCoroutine(OfferLeave());
        }

        IEnumerator OfferLeave()
        {
            yield return new WaitForSeconds(1.5f);
            var call = calls;
            while (call != null && (call.Phase == CallPhase.Ringing || call.Phase == CallPhase.InCall)) yield return null;
            if (ended || clock.DayOver) yield break;
            launcher?.Open(LeaveAppId);
        }

        void OnDayEnded()
        {
            if (ended) return;
            ended = true;
            StartCoroutine(EndRoutine());
        }

        IEnumerator EndRoutine()
        {
            var call = calls;
            if (call != null && (call.Phase == CallPhase.Ringing || call.Phase == CallPhase.InCall))
            {
                CallEvents.RaiseLine(false, "[18:00 퇴근 시간. 지금 통화는 끝까지 할 수 있음]");
                while (call != null && (call.Phase == CallPhase.Ringing || call.Phase == CallPhase.InCall)) yield return null;
            }
            yield return new WaitForSeconds(evalDelay);

            if (DayEvaluation.IsCullDay(cullDays))
            {
                yield return cull.Run(gunshotClip, () => leaving);
                if (cull.PlayerKilled) yield break;
            }

            // 대포통장에 남은 돈은 밤사이 지급정지로 묶임(서브 7장)
            LostTonight = mule != null ? mule.FreezeLeftovers() : 0;
            bool met = DayEvaluation.Settle(scores.Player.amount, scores.Quota);
            boss?.DayEnd(met, DayRecord.Warnings);
            if (met && DayEvaluation.TopRank(scores)) boss?.PostLine(b => b.perk);
            risk.AddRisk(-10f, "하루 끝");
            if (DayEvaluation.CheckGraduation(DayRecord.Total + scores.Player.amount)) boss?.PostLine(b => b.gradRaise);
            Watch.Log($"퇴근. 실적 {Money.Won(scores.Player.amount)} / {Money.Won(scores.Quota)}");

            yield return new WaitForSeconds(resultDelay);
            if (DayEvaluation.Disposed)
            {
                endings.Trigger(EndingId.Disposal);
                yield break;
            }
            if (DayEvaluation.LastDay)
            {
                boss?.PostLine(b => b.day5);
                yield return new WaitForSeconds(2f);
                launcher?.Open(ChoiceAppId);
                yield break;
            }
            awaitingNext = true;
            SaveFile.Save(DayRecord.Day + 1, DayRecord.Total + scores.Player.amount);
            launcher?.Open(DayEndAppId);
            // 장비 주문은 퇴근 뒤 실장님 메신저로만(서브 10장)
            if (DayRecord.Day >= 1)
            {
                boss?.PostLine(b => b.shopOpen);
                launcher?.Open(ShopAppId);
            }
        }

        public static long LostTonight;
        long IDayClose.LostTonight => LostTonight;

        public void NextDay()
        {
            if (leaving) return;
            DayRecord.Day++;
            DayRecord.Total += scores.Player.amount;
            Reload();
        }

        void Reload()
        {
            leaving = true;
            reloader.Reload();
        }
    }
}
