namespace Game.Prototype
{
    // 가족 사칭: 딥보이스로 자녀 목소리를 씌워야 함. 원본 품질이 낮으면 들킴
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
            if (s.VoiceSlip)
            {
                bool none = VoiceDisguise.DeepVoiceFor != p.id;
                t.Extra.trust -= none ? 18f : 12f;
                if (t.Mock) t.Said.Append(none ? $"...누구세요? 우리 {Short(p.familyName)} 목소리가 아닌데. " : $"{Short(p.familyName)}야, 목소리가 왜 그래? 이상하게 끊겨. ");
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
