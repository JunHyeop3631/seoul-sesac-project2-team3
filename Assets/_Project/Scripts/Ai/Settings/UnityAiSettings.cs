using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Game.Ai.Settings
{
    /// <summary>AI 설정 JSON을 읽는다. 빈 글자면 기본값을 준다.</summary>
    public static class AiConfigJson
    {
        public static AiConfig Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new AiConfig();
            return JsonUtility.FromJson<AiConfig>(json) ?? new AiConfig();
        }
    }

    /// <summary>Resources 폴더의 설정 파일에서 읽는다. 파일이 없으면 기본값을 준다.</summary>
    public sealed class ResourcesAiConfigSource : IAiConfigSource
    {
        /// <summary>Resources 아래 경로. 확장자는 적지 않는다.</summary>
        public const string DefaultPath = "Game/ai_config";

        readonly string resourcePath;

        public ResourcesAiConfigSource(string resourcePath = DefaultPath)
        {
            this.resourcePath = resourcePath ?? throw new ArgumentNullException(nameof(resourcePath));
        }

        public AiConfig Load()
        {
            var asset = Resources.Load<TextAsset>(resourcePath);
            return AiConfigJson.Parse(asset != null ? asset.text : null);
        }
    }

    /// <summary>이 컴퓨터에서 키 파일을 찾는 자리.</summary>
    public static class UnityKeyFiles
    {
        /// <summary>사용자 폴더의 키 파일, 그리고 빌드한 실행 파일에서는 실행 파일 옆의 키 파일.</summary>
        public static IReadOnlyList<string> Candidates()
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string exeFolder = Application.isEditor ? null : Path.GetDirectoryName(Application.dataPath);
            return AiKeyLoader.CandidatePaths(home, exeFolder);
        }

        public static AiKeys Load()
        {
            return new AiKeyLoader(AiKeyLoader.ReadFileOrNull).Load(Candidates());
        }
    }
}
