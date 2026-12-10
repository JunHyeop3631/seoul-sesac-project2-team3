using System;
using System.Collections.Generic;

namespace Game.Prototype
{
    // 기획서 메인 6-3, 6-10: 수법 판정과 적합도.
    public static class SchemeRules
    {
        public const string Prosecutor = "prosecutor", Loan = "loan", Other = "other";
        public const string Card = "card", Family = "family", Kidnap = "kidnap", Refund = "refund";
        public static readonly string[] All = { Prosecutor, Loan, Card, Family, Kidnap, Refund, Other };
        public const float MismatchPenalty = 10f;   // 그 사람에게 안 맞는 수법이 처음 판정될 때 깎이는 신뢰(초안 수치)

        // 대본 앱과 단계 표시에 쓸 수 있는 수법인지
        public static bool HasScript(string scheme, List<ScriptDoc> scripts)
        {
            if (string.IsNullOrEmpty(scheme)) return false;
            foreach (var d in scripts) if (d.id == scheme) return true;
            return false;
        }

        public static string Normalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            return Array.IndexOf(All, s) >= 0 ? s : null;
        }
    }
}
