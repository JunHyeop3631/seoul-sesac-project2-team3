using System.Collections.Generic;

namespace Game.Prototype
{
    // 걸기 전 차단: 퇴근 시간, 정전, 번호 차단. 같은 번호로 너무 많이 걸면 위험도가 오른다.
    public class DialGate
    {
        readonly IWorkClock clock;
        readonly IBlackoutState blackout;
        readonly IRiskMeter risk;
        readonly Dictionary<string, int> dialCounts = new Dictionary<string, int>();

        public DialGate(IWorkClock clock, IBlackoutState blackout, IRiskMeter risk)
        {
            this.clock = clock;
            this.blackout = blackout;
            this.risk = risk;
        }

        // 걸 수 없으면 이유를 통화 창에 적고 false
        public bool CanDial()
        {
            if (clock != null && clock.DayOver)
            {
                CallEvents.RaiseLine(false, "[퇴근 시간이 지나 전화를 걸 수 없음]");
                return false;
            }
            if (blackout != null && blackout.Blackout)
            {
                CallEvents.RaiseLine(false, "[정전. 전화가 먹통이다]");
                return false;
            }
            if (DayRecord.NumberBlocked)
            {
                CallEvents.RaiseLine(false, "[발신 번호가 신고 누적으로 차단됨. 퇴근 뒤 실장님에게 새 번호를 받아야 함]");
                ProtoSfx.Play("error", 0.6f);
                return false;
            }
            return true;
        }

        // 서브 7장: 같은 번호로 하루 10통을 넘기면 통마다 위험도 +2
        public void Count(string digits)
        {
            dialCounts.TryGetValue(digits, out int n);
            dialCounts[digits] = ++n;
            if (n > 10) risk.AddRisk(2f, "같은 번호로 너무 많이 걺");
        }
    }
}
