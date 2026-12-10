namespace Game.Prototype
{
    // 근무 중 이벤트 하나. 필요한 것만 override 한다. EventDirector가 돌린다.
    public abstract class OfficeEvent
    {
        // 하루가 시작할 때 한 번: 이벤트 시각을 정하거나 구독한다
        public virtual void Begin() { }
        // 근무 중 매 프레임. 퇴근 뒤, 엔딩 중, 일시정지 중, 부팅 전에는 불리지 않는다
        public virtual void Tick() { }
        // 씬이 사라질 때
        public virtual void End() { }
    }
}
