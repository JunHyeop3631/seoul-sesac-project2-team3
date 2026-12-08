using UnityEngine;

namespace Game.Ai.Settings.Unity
{
    /// <summary>C6. 설정 JSON 글을 AiConfig로 바꾼다. 글이 비었거나 깨졌으면 기본값.</summary>
    public static class AiConfigJson
    {
        public static AiConfig Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new AiConfig();
            try
            {
                return JsonUtility.FromJson<AiConfig>(json) ?? new AiConfig();
            }
            catch (System.ArgumentException)
            {
                return new AiConfig();
            }
        }
    }
}
