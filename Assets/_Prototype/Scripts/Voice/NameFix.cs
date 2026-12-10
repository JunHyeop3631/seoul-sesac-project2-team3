using System.Collections.Generic;
using System.Text;

namespace Game.Prototype.Voice
{
    // ------------------------------------------------------------ 받아쓰기 이름 보정
    // 음성 인식이 이름을 한 글자 틀리게 적는 일(한지우 -> 한지훈)을 바로잡는다.
    // 세 글자 이름: 성이 같고 한 글자만 다르면 고침.
    // 두 글자 이름(지우): 첫 글자가 같고 한 글자만 다르며 뒤에 호칭(씨, 님)이 붙을 때만 고침.
    public static class NameFix
    {
        public static string Apply(string text, Persona p)
        {
            if (string.IsNullOrEmpty(text) || p == null) return text;
            var names = new List<string>();
            if (!string.IsNullOrEmpty(p.name)) names.Add(p.name);
            if (AiSettings.PersonaConfig(p.id).TryGetValue("nameHints", out var h) && h is List<object> hl)
                foreach (var o in hl) if (o is string n && n.Length >= 2) names.Add(n);

            var sb = new StringBuilder(text);
            foreach (var full in names)
            {
                Fix(sb, full, false);
                if (full.Length >= 3) Fix(sb, full.Substring(1), true);
            }
            return sb.ToString();
        }

        static void Fix(StringBuilder sb, string name, bool needHonorific)
        {
            int n = name.Length;
            for (int i = 0; i + n <= sb.Length; i++)
            {
                if (sb[i] != name[0]) continue;
                // 앞 글자가 한글이면 다른 낱말의 일부일 수 있음
                if (i > 0 && IsHangul(sb[i - 1])) continue;
                int diff = 0;
                for (int k = 0; k < n && diff < 2; k++)
                {
                    char c = sb[i + k];
                    if (!IsHangul(c)) diff = 99;
                    else if (c != name[k]) diff += Vowel(c) == Vowel(name[k]) ? 1 : 99; // 홀소리가 같은 글자만 (훈/우, 중/준). 이동을 -> 이동욱 같은 오보정 방지
                }
                if (diff != 1) continue;
                if (needHonorific)
                {
                    int j = i + n;
                    while (j < sb.Length && sb[j] == ' ') j++;
                    if (j >= sb.Length || (sb[j] != '씨' && sb[j] != '님')) continue;
                }
                for (int k = 0; k < n; k++) sb[i + k] = name[k];
                i += n - 1;
            }
        }

        static bool IsHangul(char c) => c >= '가' && c <= '힣';
        static int Vowel(char c) => ((c - 0xAC00) / 28) % 21;
    }
}
