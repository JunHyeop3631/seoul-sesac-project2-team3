using System;
using System.Collections.Generic;

namespace Game.Prototype.Voice
{
    // ------------------------------------------------------------ 반응음 (기획서 8-2)
    // 대답이 늦으면 "음..." 같은 짧은 소리로 빈 시간을 메운다.
    // 반응음을 낸 턴은 대사 앞머리의 같은 소리를 지워서 "음... 음..."처럼 겹치지 않게 한다.
    public static class Filler
    {
        public static readonly string[] Defaults = { "음...", "어...", "아..." };

        // 말을 고르는 소리. 반응음 뒤에 오면 무엇이든 지운다.
        static readonly string[] Hesitation = { "음", "으음", "음음", "흠", "흐음", "어", "어어", "엉", "어엉", "아", "아아", "하", "에", "에이" };
        // 대답 자체인 소리. 반응음이 같은 무리일 때만 지운다.
        static readonly string[] Yes = { "네", "예", "넵", "네네", "예예" };

        public static string[] List()
        {
            var raw = MiniJson.Get(AiSettings.Config, "fillers") as List<object>;
            if (raw == null || raw.Count == 0) return Defaults;
            var list = new List<string>();
            foreach (var o in raw) if (o is string s && s.Trim().Length > 0) list.Add(s.Trim());
            return list.Count > 0 ? list.ToArray() : Defaults;
        }

        // 반응음 뒤에 이어 말할 대사. 앞머리의 겹치는 소리를 지운다. 다 지워지면 빈 문자열.
        public static string StripLeading(string line, string filler)
        {
            var s = (line ?? "").TrimStart();
            bool fillerIsYes = Array.IndexOf(Yes, Head(filler, out _)) >= 0;
            while (true)
            {
                var head = Head(s, out int end);
                if (head == null) break;
                bool drop = Array.IndexOf(Hesitation, head) >= 0 || (fillerIsYes && Array.IndexOf(Yes, head) >= 0);
                if (!drop) break;
                s = s.Substring(end).TrimStart();
            }
            return s;
        }

        // 맨 앞 낱말(한글이 이어진 부분)과, 그 뒤 문장부호까지 포함한 끝 위치.
        static string Head(string s, out int end)
        {
            end = 0;
            if (string.IsNullOrEmpty(s)) return null;
            int i = 0;
            while (i < s.Length && s[i] >= '가' && s[i] <= '힣') i++;
            if (i == 0) return null;
            var word = s.Substring(0, i);
            // 낱말 바로 뒤가 문장부호나 공백, 끝이어야 감탄사로 본다("어머", "아니요"는 통째로 한 낱말)
            int j = i;
            while (j < s.Length && ".,?!~…·- ".IndexOf(s[j]) >= 0) j++;
            if (j == i && i < s.Length) return null;
            end = j;
            return word;
        }
    }
}
