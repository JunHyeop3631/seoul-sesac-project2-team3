using System.Text;
using UnityEngine;

namespace Game.Prototype
{
    // AI 모델에게 넘길 이번 턴 상황(VoicePrompt.Memo 뒤에 붙음)
    public class TurnNotes
    {
        readonly IDayPlan plan;
        readonly IKidnapClock kidnap;

        public TurnNotes(IDayPlan plan, IKidnapClock kidnap)
        {
            this.plan = plan;
            this.kidnap = kidnap;
        }

        public string Notes(CallState s)
        {
            var sb = new StringBuilder();
            var p = s.Persona;
            var today = plan.Today;
            if (today?.headlines != null && today.headlines.Length > 0)
            {
                sb.Append(" [오늘 아침 뉴스에서 본 것] ");
                foreach (var h in today.headlines) sb.Append(h.title).Append(". ");
            }
            if (plan.Crackdown) sb.Append(" 오늘 아침 보이스피싱 단속 뉴스를 봐서 평소보다 경계한다.");
            if (!string.IsNullOrEmpty(p.familyName))
            {
                if (VoiceDisguise.DeepVoiceFor == p.id)
                {
                    sb.Append($" 지금 상대 목소리는 네 {p.familyName} 목소리와 거의 똑같이 들린다.");
                    if (s.VoiceSlip) sb.Append(" 그런데 이번 말은 목소리가 기계처럼 뚝뚝 끊기고 어색하게 들렸다. 의심이 든다.");
                }
            }
            if (VoiceDisguise.DeepVoiceFor != p.id && VoiceDisguise.HeardAs != null)
                sb.Append($" [수화기 너머 목소리] {VoiceDisguise.HeardAs} 목소리로 들린다.");
            if (s.DocJustSent) sb.Append(" 방금 상대가 네 휴대폰으로 사건 공문 사진을 보냈다. 사건 번호와 직인이 찍혀 있다.");
            if (!string.IsNullOrEmpty(s.LastRoleNote)) { sb.Append(' ').Append(s.LastRoleNote); s.LastRoleNote = null; }
            if (s.KidnapStarted && kidnap != null && kidnap.Running)
                sb.Append($" 너는 다른 휴대폰으로 가족에게 몰래 연락을 시도하는 중이다(연락이 닿기까지 약 {Mathf.CeilToInt(kidnap.Left)}초).");
            return sb.ToString();
        }
    }
}
