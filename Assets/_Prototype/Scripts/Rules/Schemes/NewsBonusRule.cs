using UnityEngine;

namespace Game.Prototype
{
    // 오늘의 뉴스를 녹이면 신뢰 보너스(뉴스를 따라가는 사칭). 한 통화에 한 번.
    public class NewsBonusRule : ITurnRule
    {
        readonly IDayPlan plan;

        public NewsBonusRule(IDayPlan plan)
        {
            this.plan = plan;
        }

        public void Apply(TurnMoment t)
        {
            var s = t.State;
            if (!s.NewsUsed)
            {
                var today = plan.Today;
                if (today?.headlines != null)
                    foreach (var h in today.headlines)
                        if (LineClassifier.Contains(t.Line, h.keywords))
                        {
                            s.NewsUsed = true;
                            t.Extra.trust += h.bonus;
                            if (t.Mock) t.Said.Append("아, 그거 아침 뉴스에서 봤어요. ");
                            Debug.Log($"[Proto] 오늘의 뉴스를 녹임: 신뢰 +{h.bonus}");
                            break;
                        }
            }
        }
    }
}
