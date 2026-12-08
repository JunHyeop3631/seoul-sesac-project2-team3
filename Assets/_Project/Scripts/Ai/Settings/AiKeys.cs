using System;
using System.Collections.Generic;

namespace Game.Ai.Settings
{
    /// <summary>C6. 읽어 온 API 키. 필요한 키가 없으면 무엇이 없는지 알려 준다.</summary>
    public sealed class AiKeys
    {
        public const string Anthropic = "ANTHROPIC_API_KEY";
        public const string ElevenLabs = "ELEVENLABS_API_KEY";

        public static readonly IReadOnlyList<string> Required = new[] { Anthropic, ElevenLabs };

        readonly IReadOnlyDictionary<string, string> values;

        public AiKeys(IReadOnlyDictionary<string, string> values)
        {
            this.values = values ?? throw new ArgumentNullException(nameof(values));
        }

        /// <summary>키 값. 없거나 비어 있으면 빈 글자.</summary>
        public string Get(string name)
        {
            return name != null && values.TryGetValue(name, out var v) && v != null ? v : "";
        }

        public bool Has(string name) => Get(name).Length > 0;

        /// <summary>필요한 키 중 없는 것.</summary>
        public IReadOnlyList<string> Missing
        {
            get
            {
                var list = new List<string>();
                foreach (var k in Required)
                    if (!Has(k)) list.Add(k);
                return list;
            }
        }

        public bool Complete => Missing.Count == 0;
    }
}
