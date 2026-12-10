using System.Collections.Generic;

namespace Game.Prototype
{
    // 오늘의 설정: 열린 대본, 할당량, 단속 여부, 예정된 이벤트.
    public interface IDayPlan
    {
        long BaseQuota { get; }
        DayConfig Today { get; }
        bool Crackdown { get; }
        List<ScriptDoc> Scripts();
        bool HasEvent(string id);
    }
}
