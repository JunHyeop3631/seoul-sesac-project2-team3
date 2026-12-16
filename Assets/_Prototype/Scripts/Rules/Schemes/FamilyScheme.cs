namespace Game.Prototype
{
    // 가족 사칭: 딥보이스로 자녀 목소리를 씌우면 잘 믿음. 원본 품질이 낮으면 목소리가 끊겨 들킴.
    // 딥보이스 없이 목소리 변조기만 쓰면 목소리가 자녀와 어울리는지만 본다(VoiceFitRule)
    public class FamilyScheme : ISchemeHandler
    {
        public string Scheme => SchemeRules.Family;

        public void Apply(TurnMoment t)
        {
            var s = t.State;
            var p = s.Persona;
            if (string.IsNullOrEmpty(p.familyName))
            {
                t.Extra.trust -= 15f;
                if (t.Mock) t.Said.Append("네? 누구요? 저한테 그런 애 없는데요. ");
                return;
            }
            if (VoiceDisguise.DeepVoiceFor != p.id) return;
            if (s.VoiceSlip)
            {
                t.Extra.trust -= 12f;
                if (t.Mock) t.Said.Append($"{Short(p.familyName)}야, 목소리가 왜 그래? 이상하게 끊겨. ");
            }
            else
            {
                t.Extra.trust += (t.Kind & LineKind.Family) != 0 ? 7f : 3f;
                t.Extra.mood -= 4f;
            }
        }

        static string Short(string name) => name != null && name.Length == 3 ? name.Substring(1) : name;
    }
}
