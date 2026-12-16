namespace Game.Prototype
{
    // 목소리 변조기로 고른 목소리가 지금 사칭하는 신분과 어울리는지(서브 2장).
    // 수사관인 척할 때 중년 남성 목소리면 조금 더 믿고, 아들인 척하는데 여자 목소리면 덜 믿는다.
    // 신분이나 목소리가 바뀐 턴에 한 번만 반영한다. 원래 목소리와 딥보이스를 쓴 가족 사칭은 따지지 않는다.
    // 상대가 목소리 얘기를 꺼내지는 않는다. 수치에만 반영하고, AI 통화는 TurnNotes 의 목소리 메모를 보고 스스로 태도를 정한다.
    public class VoiceFitRule : ITurnRule
    {
        public const float FitBonus = 4f, MismatchPenalty = 6f;

        public void Apply(TurnMoment t)
        {
            var s = t.State;
            string voice = VoiceDisguise.PresetKey;
            string claim = Claim(s);
            if (voice == null || claim == null) return;
            string key = claim + "|" + voice;
            if (key == s.VoiceFitKey) return;
            s.VoiceFitKey = key;
            int fit = Fit(claim, voice, s.Persona);
            if (fit > 0) t.Extra.trust += FitBonus;
            else if (fit < 0) t.Extra.trust -= MismatchPenalty;
        }

        // 플레이어가 지금 연기하는 신분. 모르면 null
        static string Claim(CallState s)
        {
            switch (s.Scheme)
            {
                case SchemeRules.Prosecutor: return "authority";
                case SchemeRules.Loan: return "agent";
                case SchemeRules.Refund: return "agent";
                case SchemeRules.Card: return s.RoleIndex == 0 ? "courier" : s.RoleIndex == 1 ? "agent" : s.RoleIndex == 2 ? "authority" : null;
                case SchemeRules.Family:
                    var p = s.Persona;
                    if (string.IsNullOrEmpty(p.familyVoice) || VoiceDisguise.DeepVoiceFor == p.id) return null;
                    return "family";
                default: return null;
            }
        }

        // 1 어울림, 0 그럭저럭, -1 어긋남
        static int Fit(string claim, string voice, Persona p)
        {
            bool old = voice.StartsWith("old");
            switch (claim)
            {
                case "authority": return voice == "mid_male" ? 1 : voice == "young_female" || voice == "old_female" ? -1 : 0;
                case "agent": return voice == "young_female" || voice == "mid_female" ? 1 : old ? -1 : 0;
                case "courier": return voice == "mid_male" || voice == "young_male" ? 1 : old ? -1 : 0;
                case "family": return voice == p.familyVoice ? 1 : -1;
                default: return 0;
            }
        }
    }
}
