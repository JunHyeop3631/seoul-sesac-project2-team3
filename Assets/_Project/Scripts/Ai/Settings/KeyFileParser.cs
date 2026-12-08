using System;
using System.Collections.Generic;

namespace Game.Ai.Settings
{
    /// <summary>
    /// keys.env 글을 읽어 이름-값 쌍으로 바꾼다. 한 줄에 KEY=VALUE 하나.
    /// 빈 줄과 '#'으로 시작하는 줄은 건너뛴다. 값을 감싼 따옴표는 벗긴다.
    /// </summary>
    public static class KeyFileParser
    {
        public static Dictionary<string, string> Parse(string text)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(text)) return result;

            var lines = text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;

                int eq = line.IndexOf('=');
                if (eq <= 0) continue;

                var key = line.Substring(0, eq).Trim();
                var value = Unquote(line.Substring(eq + 1).Trim());
                if (key.Length == 0) continue;
                result[key] = value;
            }
            return result;
        }

        static string Unquote(string v)
        {
            if (v.Length >= 2 && ((v[0] == '"' && v[v.Length - 1] == '"') || (v[0] == '\'' && v[v.Length - 1] == '\'')))
                return v.Substring(1, v.Length - 2);
            return v;
        }
    }
}
