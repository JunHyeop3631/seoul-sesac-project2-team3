using System;
using UnityEngine;

namespace Game.Prototype
{
    // 위험도(서브 7장): 오르내림, 신고가 쌓이면 번호 차단, 100이 되면 검거.
    public class RiskMeter : IRiskMeter
    {
        readonly IBossVoice boss;
        readonly IEndingTrigger endings;
        static int Day => DayRecord.Day;

        public event Action<float, string> RiskChanged;   // 새 위험도, 이유

        public RiskMeter(IBossVoice boss, IEndingTrigger endings)
        {
            this.boss = boss;
            this.endings = endings;
        }

        public void AddRisk(float amount, string reason)
        {
            if (Day < 2 && amount > 0f) amount *= 0.5f;   // 첫날은 시연용이라 덜 오른다
            SetRisk(DayRecord.Risk + amount, reason);
        }

        internal void SetRisk(float value, string reason)
        {
            float before = DayRecord.Risk;
            DayRecord.Risk = Mathf.Clamp(value, 0f, 100f);
            if (Mathf.Approximately(before, DayRecord.Risk)) return;
            Debug.Log($"[Proto] 위험도 {before:0} -> {DayRecord.Risk:0} ({reason})");
            RiskChanged?.Invoke(DayRecord.Risk, reason);
            if (DayRecord.Risk >= 100f && before < 100f) endings.Trigger(EndingId.Arrest);
        }

        // 신고하겠다며 끊김: 그 사람은 다시 안 받고, 번호에 신고가 쌓인다
        public const int BlockAfterReports = 4;
        int IRiskMeter.BlockAfterReports => BlockAfterReports;

        public void Report(Persona p)
        {
            if (p == null || DayRecord.Reported.Contains(p.id)) return;
            DayRecord.Reported.Add(p.id);
            DayRecord.NumberReports++;
            AddRisk(8f, p.name + " 신고");
            if (!DayRecord.NumberBlocked && DayRecord.NumberReports >= BlockAfterReports && Day >= 2)
            {
                DayRecord.NumberBlocked = true;
                boss?.PostLine(b => b.blocked);
            }
        }
    }
}
