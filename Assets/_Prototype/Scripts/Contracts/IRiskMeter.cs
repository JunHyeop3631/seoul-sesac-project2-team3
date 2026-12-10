using System;

namespace Game.Prototype
{
    // 위험도(서브 7장)와 신고.
    public interface IRiskMeter
    {
        event Action<float, string> RiskChanged;   // 새 위험도, 이유
        int BlockAfterReports { get; }
        void AddRisk(float amount, string reason);
        void Report(Persona p);
    }
}
