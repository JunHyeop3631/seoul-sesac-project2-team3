using System;
using System.Collections.Generic;
using System.IO;

namespace Game.Ai.Settings
{
    /// <summary>
    /// C6. keys.env 파일들을 찾아 키를 읽는다. 키는 저장소 밖에만 둔다.
    /// 여러 파일에 같은 키가 있으면 앞 파일의 값이 이긴다.
    /// </summary>
    public sealed class AiKeyLoader
    {
        public const string FileName = "keys.env";

        readonly Func<string, string> readFileOrNull;

        /// <param name="readFileOrNull">경로의 글을 돌려준다. 파일이 없거나 읽지 못하면 null.</param>
        public AiKeyLoader(Func<string, string> readFileOrNull)
        {
            this.readFileOrNull = readFileOrNull ?? throw new ArgumentNullException(nameof(readFileOrNull));
        }

        /// <summary>디스크에서 읽는 기본 구현.</summary>
        public static AiKeyLoader FromDisk() => new AiKeyLoader(ReadFromDisk);

        /// <summary>
        /// 키 파일 후보 경로. 먼저 %USERPROFILE%\.config\sogang2\keys.env,
        /// 빌드한 실행 파일이면 그다음 실행 파일 옆의 keys.env.
        /// </summary>
        public static IReadOnlyList<string> CandidatePaths(string userProfileDir, string executableDirOrNull)
        {
            var list = new List<string>();
            if (!string.IsNullOrEmpty(userProfileDir))
                list.Add(Path.Combine(userProfileDir, ".config", "sogang2", FileName));
            if (!string.IsNullOrEmpty(executableDirOrNull))
                list.Add(Path.Combine(executableDirOrNull, FileName));
            return list;
        }

        public AiKeys Load(IEnumerable<string> paths)
        {
            var merged = new Dictionary<string, string>(StringComparer.Ordinal);
            if (paths != null)
            {
                foreach (var path in paths)
                {
                    var text = readFileOrNull(path);
                    if (text == null) continue;
                    foreach (var pair in KeyFileParser.Parse(text))
                        if (!merged.ContainsKey(pair.Key)) merged[pair.Key] = pair.Value;
                }
            }
            return new AiKeys(merged);
        }

        static string ReadFromDisk(string path)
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
