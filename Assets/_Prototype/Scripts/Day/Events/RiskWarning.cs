namespace Game.Prototype
{
    // 위험도 80 경고(서브 7장): 실장님 한마디와 TV 속보. 하루 한 번.
    public class RiskWarning : OfficeEvent
    {
        readonly IRiskMeter meter;
        readonly IBossVoice boss;
        readonly ITvBoard tv;
        bool riskWarned;

        public RiskWarning(IRiskMeter meter, IBossVoice boss, ITvBoard tv)
        {
            this.meter = meter;
            this.boss = boss;
            this.tv = tv;
        }

        public override void Begin() => meter.RiskChanged += OnRisk;

        public override void End() => meter.RiskChanged -= OnRisk;

        void OnRisk(float risk, string reason)
        {
            if (risk >= 80f && !riskWarned)
            {
                riskWarned = true;
                boss?.PostLine(b => b.riskHigh);
                tv?.Breaking("[속보] 경찰, 보이스피싱 발신 기지 위치 추적 중... \"이번 주 안에 검거\"");
            }
        }
    }
}
