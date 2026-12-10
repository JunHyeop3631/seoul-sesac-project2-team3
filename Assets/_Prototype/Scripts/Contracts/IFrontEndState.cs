namespace Game.Prototype
{
    // 화면 위 메뉴(타이틀, 오프닝, 일시정지, 설정)가 게임을 가리고 있는지.
    public interface IFrontEndState
    {
        // 타이틀이나 오프닝이 떠 있어 조작을 받지 않는다
        bool Blocking { get; }
        // 화면 위 메뉴가 떠 있으면 마우스는 모니터가 아니라 실제 화면 좌표로 쓴다
        bool OverlayPointer { get; }
    }
}
