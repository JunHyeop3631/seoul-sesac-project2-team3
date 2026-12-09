using System;

namespace Game.Ai.Settings
{
    /// <summary>통화 방식. A 방식(AI 음성 통화)과 가짜 대화.</summary>
    public enum CallMode { Ai, Mock }

    public interface IAiConfigSource
    {
        AiConfig Load();
    }

    /// <summary>인물 한 명의 목소리 설정.</summary>
    [Serializable]
    public sealed class PersonaVoice
    {
        public string id;
        public string voice;
        public string sheet;
        public string[] nameHints;

        public bool HasSheet => !string.IsNullOrEmpty(sheet);

        public string[] NameHints => nameHints ?? Array.Empty<string>();
    }

    /// <summary>
    /// AI 설정값. 설정 파일의 이름 그대로 읽는다. 파일에 없는 값은 아래 기본값이다.
    /// </summary>
    [Serializable]
    public sealed class AiConfig
    {
        /// <summary>통화 방식. "A" 또는 "Mock".</summary>
        public string mode = "A";

        public string claudeModel = "";
        public string ttsModel = "eleven_flash_v2_5";
        public string sttModel = "scribe_v2";

        /// <summary>끼어들기.</summary>
        public bool bargeIn = true;

        /// <summary>반응음을 낼지.</summary>
        public bool fillerOn = true;

        /// <summary>반응음으로 쓸 소리 목록.</summary>
        public string[] fillers = { "음...", "어...", "아..." };

        /// <summary>대사가 이 시간(초) 안에 오지 않으면 반응음을 낸다.</summary>
        public float fillerDelay = 0.6f;

        /// <summary>말 속도.</summary>
        public float ttsSpeed = 1.12f;

        public PersonaVoice[] personas;

        /// <summary>마이크 장치 이름의 일부. 비어 있으면 자동으로 고른다.</summary>
        public string micDevice = "";

        /// <summary>실장님 전용 목소리.</summary>
        public string bossVoice = "";

        /// <summary>기본은 A 방식이다. "Mock"이라고 적혀 있을 때만 가짜 대화다.</summary>
        public CallMode Mode =>
            string.Equals((mode ?? "").Trim(), "Mock", StringComparison.OrdinalIgnoreCase) ? CallMode.Mock : CallMode.Ai;

        /// <summary>인물의 목소리 설정. 없으면 null.</summary>
        public PersonaVoice FindPersona(string id)
        {
            if (personas == null || string.IsNullOrEmpty(id)) return null;

            foreach (PersonaVoice persona in personas)
            {
                if (persona != null && persona.id == id) return persona;
            }
            return null;
        }
    }
}
