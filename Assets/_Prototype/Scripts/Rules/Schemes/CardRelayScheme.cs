using UnityEngine;

namespace Game.Prototype
{
    // 카드 배송 사칭: 배송원 -> 카드사 고객센터 -> 수사관 순서. 목소리 변조기로 목소리를 바꿔야 위화감이 없음
    public class CardRelayScheme : ISchemeHandler
    {
        readonly ProtoDatabase db;

        public CardRelayScheme(ProtoDatabase db)
        {
            this.db = db;
        }

        public string Scheme => SchemeRules.Card;

        public void Apply(TurnMoment t)
        {
            var s = t.State;
            var doc = db.FindScript(SchemeRules.Card);
            int role = LineClassifier.DetectRole(t.Line, doc);
            if (role < 0 || role == s.RoleIndex) return;
            string[] names = doc.roles ?? new[] { "배송원", "카드사 고객센터", "수사관" };
            int up = DayRecord.VoiceUpgrade;
            if (s.RoleIndex < 0)
            {
                if (role != 0)
                {
                    t.Extra.trust -= 6f;
                    if (t.Mock) t.Said.Append("네? 카드요? 저 카드 신청한 적 없는데... ");
                }
            }
            else if (role == s.RoleIndex + 1)
            {
                if (VoiceDisguise.VoicePreset == s.RolePreset)
                {
                    t.Extra.trust -= Mathf.Max(3f, 10f - 3f * up);
                    if (t.Mock) t.Said.Append("근데... 아까 그분이랑 목소리가 똑같은 것 같은데요? ");
                    s.LastRoleNote = $"상대가 '{names[role]}'라며 다른 사람으로 바뀌었는데, 목소리가 방금 그 사람과 똑같이 들린다. 이상하다고 느낀다.";
                }
                else
                {
                    t.Extra.trust += up >= 1 ? 4f : 1f;
                    s.LastRoleNote = $"전화가 '{names[role]}' 담당자에게 넘어갔다. 목소리가 다른 사람이라 자연스럽게 받아들인다.";
                }
            }
            else
            {
                t.Extra.trust -= 14f;
                if (t.Mock) t.Said.Append("잠깐만요, 아까는 다른 데라면서요? 순서가 왜 이래요? ");
                s.LastRoleNote = $"상대가 갑자기 '{names[Mathf.Clamp(role, 0, names.Length - 1)]}'라고 하는데 앞서 들은 얘기와 순서가 맞지 않는다. 의심한다.";
            }
            s.RoleIndex = role;
            s.RolePreset = VoiceDisguise.VoicePreset;
        }
    }
}
