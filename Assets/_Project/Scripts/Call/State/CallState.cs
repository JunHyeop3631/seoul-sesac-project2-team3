using System;
using System.Collections.Generic;

namespace Game.Call.State
{
    /// <summary>
    /// B2. 통화 상태. 통화 한 건의 현재 값을 보관한다. 통화가 연결될 때마다 새로 만든다.
    /// 값의 범위(신뢰도·기분 0~100, 단계 1~4)만 지키고, 값을 바꾸는 규칙은 갖지 않는다.
    /// </summary>
    public sealed class CallState
    {
        public const int MinStage = 1;
        public const int MaxStage = 4;

        readonly HashSet<string> usedClues = new HashSet<string>();
        readonly List<CallLine> transcript = new List<CallLine>();

        int trust;
        int mood;
        int stage = MinStage;

        public CallState(string personaId, Difficulty difficulty, int startTrust, int startMood)
        {
            PersonaId = personaId ?? throw new ArgumentNullException(nameof(personaId));
            Difficulty = difficulty;
            Trust = startTrust;
            Mood = startMood;
        }

        // 기본 값
        public string PersonaId { get; }
        public Difficulty Difficulty { get; }
        public int Trust { get => trust; set => trust = Clamp(value, 0, 100); }
        public int Mood { get => mood; set => mood = Clamp(value, 0, 100); }
        public int Stage { get => stage; set => stage = Clamp(value, MinStage, MaxStage); }
        public int Turns { get; set; }
        public string LastPlayerLine { get; set; } = "";
        public Scheme Scheme { get; set; } = Scheme.None;
        public string ApprovalCode { get; set; } = "";
        public IReadOnlyCollection<string> UsedClues => usedClues;
        public IReadOnlyList<CallLine> Transcript => transcript;
        public bool OnHold { get; set; }
        public bool HoldUsed { get; set; }
        public bool PlayerSpoke { get; set; }

        // 수법별 추가 규칙(B14)이 쓰는 값
        public CardRole CardRole { get; set; } = CardRole.None;
        /// <summary>지금 역할을 연기할 때 쓴 목소리 변조기 프리셋 번호(F19).</summary>
        public int CardRolePreset { get; set; }
        public bool NewsUsed { get; set; }
        public bool DocumentSent { get; set; }
        public bool KidnapTimerStarted { get; set; }
        public bool DeepVoiceSlippedThisTurn { get; set; }
        public string RoleMemo { get; set; } = "";

        /// <summary>공황 상태: 기분 30 미만이고 신뢰도 40 이상.</summary>
        public bool Panicked => Mood < 30 && Trust >= 40;

        /// <summary>통화에 쓴 단서를 더한다. 처음 쓴 단서면 true.</summary>
        public bool UseClue(string clueId) => clueId != null && usedClues.Add(clueId);

        public void AddLine(CallLine line) => transcript.Add(line);

        static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;
    }
}
