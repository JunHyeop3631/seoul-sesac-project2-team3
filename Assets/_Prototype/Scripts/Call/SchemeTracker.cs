using UnityEngine;

namespace Game.Prototype
{
    // 기획서 메인 6-3, 6-10: 플레이어 말에서 수법을 판정하고, 처음 판정될 때 그 사람에게 안 맞으면 신뢰를 깎는다.
    public class SchemeTracker
    {
        readonly IDayPlan plan;

        public SchemeTracker(IDayPlan plan)
        {
            this.plan = plan;
        }

        // live: 음성 통화(AI)인지
        public void Track(CallState s, string line, VictimReply r, bool live)
        {
            string heard = SchemeRules.Normalize(r.Scheme);
            if (heard == null && live) heard = LineClassifier.DetectScheme(line, plan.Scripts());   // AI가 판정을 못 줬을 때만 낱말로 보충
            if (heard == null || heard == s.Scheme) return;
            // 카드 배송 사칭은 정해진 순서대로 신분이 바뀌는 수법이라, 수사관으로 넘어가도 같은 수법으로 본다(서브 2장)
            if (s.Scheme == SchemeRules.Card && (heard == SchemeRules.Prosecutor || heard == SchemeRules.Other)) return;
            bool first = s.Scheme == null;
            s.Scheme = heard;
            if (first && heard != SchemeRules.Other && !string.IsNullOrEmpty(s.Persona.scheme) && heard != s.Persona.scheme)
            {
                s.Trust = Mathf.Clamp(s.Trust - SchemeRules.MismatchPenalty, 0f, 100f);
                Debug.Log($"[Proto] {s.Persona.name}: 안 맞는 수법({heard}) 판정, 신뢰 -{SchemeRules.MismatchPenalty}");
            }
            CallEvents.RaiseScheme(heard);
        }
    }
}
