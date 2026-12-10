namespace Game.Prototype
{
    // 퇴근 절차 가운데 근무 종료 창이 쓰는 조각.
    public interface IDayClose
    {
        long LostTonight { get; }
        void NextDay();
    }
}
