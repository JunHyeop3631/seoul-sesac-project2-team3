namespace Game.Prototype
{
    // 모니터를 와이드로 바꾸는 쪽. 데스크톱 셸이 3D 씬을 모르고 부른다.
    public interface IMonitorSwap
    {
        // 이미 바꿨으면 아무 일도 안 한다
        void Apply();
    }
}
