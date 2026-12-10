namespace Game.Prototype
{
    // 일시정지 상태(Esc).
    public interface IGamePause
    {
        bool Paused { get; }
        void Set(bool on);
    }
}
