using System;
using UnityEngine;

namespace Game.Ai.Settings.Unity
{
    /// <summary>C6. Resources 폴더의 TextAsset에서 AI 설정을 읽는다. 경로는 만드는 쪽이 정한다.</summary>
    public sealed class ResourcesAiConfigSource : IAiConfigSource
    {
        readonly string resourcePath;

        /// <param name="resourcePath">Resources 기준 경로, 확장자 없이. 예: "Ai/ai_config".</param>
        public ResourcesAiConfigSource(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) throw new ArgumentException("경로가 비어 있다.", nameof(resourcePath));
            this.resourcePath = resourcePath;
        }

        public AiConfig Load()
        {
            var asset = Resources.Load<TextAsset>(resourcePath);
            return AiConfigJson.Parse(asset != null ? asset.text : null);
        }
    }
}
