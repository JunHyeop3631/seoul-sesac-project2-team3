namespace Game.Prototype
{
    // 엔딩을 시작시키고, 진행 중인지 본다.
    public interface IEndingTrigger
    {
        bool Running { get; }
        // id: EndingId 의 값. 이미 진행 중이면 아무 일도 없다
        void Trigger(string id);
    }
}
