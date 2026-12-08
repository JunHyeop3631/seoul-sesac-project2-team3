using System;

namespace Game.Ai.Settings
{
    /// <summary>C6. 통화 방식. 기본은 A(AI 음성 통화).</summary>
    public enum CallMode
    {
        A,
        Mock,
    }

    /// <summary>
    /// C6. AI 설정값. 필드 이름은 설정 JSON의 키와 같다(JSON 직렬화용).
    /// </summary>
    [Serializable]
    public sealed class AiConfig
    {
        public string mode = "A";
        public string claudeModel = "";
        public string claudeEffort = "";
        public bool claudeNoThinking;
        public string elevenModel = "";
        public string sttModel = "";
        public bool bargeIn = true;
        public bool fillerOn = true;
        public float fillerDelay;
        public string[] fillers = new string[0];
        public float ttsSpeed = 1f;
        public PersonaVoice[] personas = new PersonaVoice[0];

        /// <summary>통화 방식. "Mock"(대소문자 무시)이면 가짜 대화, 그 밖에는 A.</summary>
        public CallMode Mode =>
            string.Equals(mode?.Trim(), "Mock", StringComparison.OrdinalIgnoreCase) ? CallMode.Mock : CallMode.A;

        /// <summary>인물 id의 항목. 없으면 null.</summary>
        public PersonaVoice FindPersona(string id)
        {
            if (personas == null || id == null) return null;
            foreach (var p in personas)
                if (p != null && p.id == id) return p;
            return null;
        }
    }

    /// <summary>C6. 인물별 목소리, 시트, 이름 힌트.</summary>
    [Serializable]
    public sealed class PersonaVoice
    {
        public string id = "";
        public string voice = "";
        public string sheet = "";
        public string[] nameHints = new string[0];

        public bool HasSheet => !string.IsNullOrEmpty(sheet);
    }
}
