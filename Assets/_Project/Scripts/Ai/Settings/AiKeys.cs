using System;
using System.Collections.Generic;
using System.IO;

namespace Game.Ai.Settings
{
    /// <summary>키 파일(`이름=값` 줄)을 읽는다. 빈 줄, `#` 주석, 모양이 다른 줄은 건너뛴다.</summary>
    public static class KeyFileParser
    {
        public static Dictionary<string, string> Parse(string text)
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(text)) return map;

            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;

                int equals = line.IndexOf('=');
                if (equals <= 0) continue;

                string name = line.Substring(0, equals).Trim();
                if (name.Length == 0 || name.IndexOf(' ') >= 0) continue;

                map[name] = Unquote(line.Substring(equals + 1).Trim());
            }
            return map;
        }

        static string Unquote(string value)
        {
            if (value.Length >= 2)
            {
                char first = value[0];
                char last = value[value.Length - 1];
                if ((first == '"' || first == '\'') && first == last) return value.Substring(1, value.Length - 2);
            }
            return value;
        }
    }

    /// <summary>읽어 온 API 키. 키 값은 로그나 화면에 내보내지 않는다.</summary>
    public sealed class AiKeys
    {
        public const string Anthropic = "ANTHROPIC_API_KEY";
        public const string ElevenLabs = "ELEVENLABS_API_KEY";

        /// <summary>AI 음성 통화에 필요한 키.</summary>
        public static readonly IReadOnlyList<string> Required = new[] { Anthropic, ElevenLabs };

        readonly Dictionary<string, string> values;
        readonly List<string> missing = new List<string>();

        public AiKeys(IReadOnlyDictionary<string, string> source)
        {
            values = new Dictionary<string, string>(StringComparer.Ordinal);
            if (source != null)
            {
                foreach (var pair in source)
                {
                    if (!string.IsNullOrEmpty(pair.Value)) values[pair.Key] = pair.Value;
                }
            }
            foreach (string name in Required)
            {
                if (!values.ContainsKey(name)) missing.Add(name);
            }
        }

        public bool Has(string name) => values.ContainsKey(name);

        /// <summary>키 값. 없으면 null.</summary>
        public string Get(string name) => values.TryGetValue(name, out string value) ? value : null;

        /// <summary>필요한데 없는 키의 이름.</summary>
        public IReadOnlyList<string> Missing => missing;

        public bool Complete => missing.Count == 0;

        /// <summary>무엇이 없는지 알려 주는 글자. 다 있으면 빈 글자다.</summary>
        public string MissingMessage =>
            Complete ? "" : "키 파일(" + AiKeyLoader.FileName + ")에 없는 키: " + string.Join(", ", missing);
    }

    /// <summary>
    /// 키 파일들에서 키를 모은다. 저장소와 빌드에는 키를 넣지 않고, 저장소 밖의 파일에서만 읽는다.
    /// </summary>
    public sealed class AiKeyLoader
    {
        public const string FileName = "keys.env";

        readonly Func<string, string> readFile;

        /// <param name="readFile">경로를 받아 파일 내용을 준다. 파일이 없으면 null을 준다.</param>
        public AiKeyLoader(Func<string, string> readFile)
        {
            this.readFile = readFile ?? throw new ArgumentNullException(nameof(readFile));
        }

        /// <summary>앞 경로의 값이 먼저다. 앞에서 못 찾은 키만 뒤 경로에서 채운다.</summary>
        public AiKeys Load(IEnumerable<string> paths)
        {
            if (paths == null) throw new ArgumentNullException(nameof(paths));

            var merged = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string path in paths)
            {
                if (string.IsNullOrEmpty(path)) continue;

                foreach (var pair in KeyFileParser.Parse(readFile(path)))
                {
                    if (pair.Value.Length > 0 && !merged.ContainsKey(pair.Key)) merged.Add(pair.Key, pair.Value);
                }
            }
            return new AiKeys(merged);
        }

        /// <summary>
        /// 키 파일을 찾는 자리. 첫째는 사용자 폴더의 `.config/sogang2/keys.env`,
        /// 둘째는 실행 파일 옆의 `keys.env`다. 둘째는 빌드한 실행 파일에서만 넣는다.
        /// </summary>
        public static IReadOnlyList<string> CandidatePaths(string userProfile, string exeFolder)
        {
            var paths = new List<string>();
            if (!string.IsNullOrEmpty(userProfile))
            {
                paths.Add(Path.Combine(userProfile, ".config", "sogang2", FileName));
            }
            if (!string.IsNullOrEmpty(exeFolder))
            {
                paths.Add(Path.Combine(exeFolder, FileName));
            }
            return paths;
        }

        /// <summary>파일을 읽는다. 없거나 읽을 수 없으면 null.</summary>
        public static string ReadFileOrNull(string path)
        {
            try
            {
                return File.Exists(path) ? File.ReadAllText(path) : null;
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
        }
    }
}
