namespace Game.Prototype
{
    // 와이드 모니터 전환(MonitorUpgrade)에 씬의 모니터와 시점을 넘겨 부른다.
    public class MonitorSwap : IMonitorSwap
    {
        readonly MonitorScreen monitor;
        readonly DeskView view;

        public MonitorSwap(MonitorScreen monitor, DeskView view)
        {
            this.monitor = monitor;
            this.view = view;
        }

        public void Apply() => MonitorUpgrade.Apply(monitor, view);
    }
}
