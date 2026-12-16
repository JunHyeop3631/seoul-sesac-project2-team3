using UnityEngine;

namespace Game.Prototype
{
    // 씬 진입점. 하루 근무의 시작 값을 들고 있고, 깨어날 때 조립 지점을 불러 하루를 이루는 객체를 만든다.
    [DefaultExecutionOrder(-200)]
    public class ProtoGame : MonoBehaviour
    {
        public static ProtoGame I { get; private set; }

        // 조립 결과. 조립 지점과 Editor 검증 도구가 쓴다
        public GameContext Context { get; private set; }

        // 아래 public 필드는 씬에 저장되는 시작 값이다. 실행 중 상태는 Context 의 객체들이 가진다.
        public bool Paused;

        [Header("시간")]
        public float startMinutes = 9 * 60;
        public float gameMinutesPerSecond = ProtoSettings.MinutesPerSecond;   // 하루 실제 12분(Awake 에서 다시 맞춤)
        public float endMinutes = 18 * 60;           // 퇴근 시각(기획서 6-7)

        [Header("동료 실적")]
        public Vector2 coworkerInterval = new Vector2(40f, 80f);
        public bool coworkersActive = true;

        public string NoteText = "";

        WorkClock clock;
        CoworkerSim coworkers;

        // Editor 검증 도구(ProtoCapture, VoiceSmokeTest)가 쓰는 창구
        public ProtoDatabase Db => Context.Db;
        public Agent Player => Context.Scores.Player;
        public PendingTransfer Pending => Context.Transfers.Pending;
        public bool DayOver => Context.Clock.DayOver;
        public void SkipTo(float minutes) => Context.Clock.SkipTo(minutes);
        public bool AddClue(Persona p, Clue c) => Context.Clues.AddClue(p, c);

        void Awake()
        {
            I = this;
            gameMinutesPerSecond = ProtoSettings.MinutesPerSecond;
            GameComposition.Compose(this);
        }

        public void Bind(GameContext context, WorkClock clock, CoworkerSim coworkers)
        {
            Context = context;
            this.clock = clock;
            this.coworkers = coworkers;
            Watch.BindClock(ClockText);
        }

        string ClockText() => Context.Clock.ClockText;

        // 모니터 포스트잇에 오늘 할당량(만 원)을 적는다. 할당량이 낮 동안 오르면 같이 바꾼다
        long noteQuota = -1;
        void UpdateNote()
        {
            if (Context.Scores.Quota == noteQuota) return;
            noteQuota = Context.Scores.Quota;
            var note = GameObject.Find("StickyNote");
            var text = note != null ? note.GetComponentInChildren<TMPro.TMP_Text>(true) : null;
            if (text == null) return;
            string goal = $"목표\n{Context.Scores.Quota / 10_000:N0}";
            if (text.text != goal) text.text = goal;
        }

        void OnDestroy()
        {
            Watch.UnbindClock(ClockText);
        }

        void Update()
        {
            UpdateNote();
            if (!clock.Tick(Time.deltaTime)) return;
            coworkers.Tick(Time.deltaTime);
        }
    }
}
