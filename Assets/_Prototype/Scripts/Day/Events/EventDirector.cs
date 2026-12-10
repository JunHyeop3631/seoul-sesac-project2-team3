using UnityEngine;

namespace Game.Prototype
{
    // 근무 중 이벤트(서브 8·9장)를 돌린다. 이벤트 하나하나는 OfficeEvent 이고, 목록은 조립 지점(EventAssembly)이 넘긴다.
    // 여기에는 모든 이벤트에 공통인 문턱(퇴근 뒤, 엔딩 중, 일시정지 중, 부팅 전에는 돌지 않음)과 도는 순서만 있다.
    public class EventDirector : MonoBehaviour
    {
        IWorkClock clock;
        IGamePause pause;
        IEndingTrigger endings;
        SubtitleOverlay subtitles;
        OfficeEvent[] startOrder, tickOrder;

        // 조립 지점이 Start 전에 부른다.
        // startOrder: 하루를 시작할 때 Begin 을 부르는 순서(이벤트 시각을 뽑는 순서). tickOrder: 매 프레임 Tick 을 부르는 순서
        public void Init(IWorkClock clock, IGamePause pause, IEndingTrigger endings, SubtitleOverlay subtitles, OfficeEvent[] startOrder, OfficeEvent[] tickOrder)
        {
            this.clock = clock;
            this.pause = pause;
            this.endings = endings;
            this.subtitles = subtitles;
            this.startOrder = startOrder;
            this.tickOrder = tickOrder;
        }

        void Start()
        {
            foreach (var e in startOrder) e.Begin();
            subtitles.Build(transform);
        }

        void OnDestroy()
        {
            foreach (var e in startOrder) e.End();
        }

        void Update()
        {
            subtitles.Tick();
            if (clock == null || clock.DayOver || endings.Running || pause.Paused || !DayRecord.Booted) return;
            foreach (var e in tickOrder) e.Tick();
        }

        void OnDisable() => subtitles.Close();
    }
}
