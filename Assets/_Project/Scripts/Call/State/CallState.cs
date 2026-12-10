using System;
using System.Collections.Generic;

namespace Game.Call.State
{
    /// <summary>
    /// B2 통화 상태. 통화 한 건의 현재 값을 보관한다. 통화가 연결될 때마다 새로 만든다.
    /// 값만 가진다. 값을 언제 어떻게 바꾸는지는 통화 규칙(B4, B6~B11, B14)이 정한다.
    /// </summary>
    public sealed class CallState
    {
        public const int MinStage = 1;
        public const int MaxStage = 4;
        public const int PanicMoodBelow = 30;
        public const int PanicTrustFrom = 40;

        /// <summary>카드 배송 사칭에서 아직 역할을 밝히지 않았을 때의 역할 순번.</summary>
        public const int NoRole = -1;

        readonly HashSet<string> usedClues = new HashSet<string>();
        readonly List<CallLine> transcript = new List<CallLine>();
        int trust;
        int mood;
        int stage = MinStage;
        int turns;

        public CallState(string personaId, Difficulty difficulty, int trust, int mood)
        {
            PersonaId = personaId ?? throw new ArgumentNullException(nameof(personaId));
            Difficulty = difficulty;
            Trust = trust;
            Mood = mood;
        }

        /// <summary>상대 인물의 식별자.</summary>
        public string PersonaId { get; }

        /// <summary>이 통화의 난이도. 연결될 때 정해져 통화 동안 유지된다.</summary>
        public Difficulty Difficulty { get; }

        /// <summary>신뢰도. 0~100.</summary>
        public int Trust
        {
            get => trust;
            set => trust = Math.Clamp(value, 0, 100);
        }

        /// <summary>기분. 0~100.</summary>
        public int Mood
        {
            get => mood;
            set => mood = Math.Clamp(value, 0, 100);
        }

        /// <summary>요구 단계. 1~4.</summary>
        public int Stage
        {
            get => stage;
            set => stage = Math.Clamp(value, MinStage, MaxStage);
        }

        public int Turns
        {
            get => turns;
            set => turns = Math.Max(0, value);
        }

        public string LastPlayerLine { get; set; } = "";

        public Scheme Scheme { get; set; } = Scheme.None;

        /// <summary>송금 약속 때 정해지는 승인번호. 없으면 빈 글자다.</summary>
        public string ApprovalCode { get; set; } = "";

        /// <summary>통화 대기 중인지.</summary>
        public bool OnHold { get; set; }

        /// <summary>이 통화에서 통화 대기를 이미 했는지.</summary>
        public bool HoldUsed { get; set; }

        /// <summary>플레이어가 한 번이라도 말을 했는지.</summary>
        public bool PlayerSpoke { get; set; }

        /// <summary>공황 상태. 기분 30 미만이고 신뢰도 40 이상.</summary>
        public bool Panicked => mood < PanicMoodBelow && trust >= PanicTrustFrom;

        /// <summary>이 통화에 쓴 단서.</summary>
        public IReadOnlyCollection<string> UsedClues => usedClues;

        /// <summary>대화 기록. 말한 순서다.</summary>
        public IReadOnlyList<CallLine> Transcript => transcript;

        /// <summary>단서를 썼다고 적는다. 이 통화에서 처음 쓴 단서면 true.</summary>
        public bool UseClue(string clueId)
        {
            if (string.IsNullOrEmpty(clueId)) throw new ArgumentException("단서 식별자가 비어 있다.", nameof(clueId));
            return usedClues.Add(clueId);
        }

        public void AddLine(CallLine line)
        {
            transcript.Add(line);
        }

        // ---- 수법별 추가 규칙(B14)이 쓰는 값 ----

        /// <summary>지금 연기 중인 역할의 순번. 대본의 역할 순서에서 0부터 센다.</summary>
        public int RoleIndex { get; set; } = NoRole;

        /// <summary>그 역할을 밝힐 때 쓰던 목소리 변조기 프리셋.</summary>
        public string RolePreset { get; set; } = "";

        /// <summary>이 통화에서 뉴스를 이미 녹였는지.</summary>
        public bool NewsUsed { get; set; }

        /// <summary>이 통화에서 공문을 이미 보냈는지.</summary>
        public bool DocumentSent { get; set; }

        /// <summary>납치 제한 시간이 시작됐는지.</summary>
        public bool KidnapTimerStarted { get; set; }

        /// <summary>이번 턴에 딥보이스가 어색하게 들렸는지.</summary>
        public bool VoiceOffThisTurn { get; set; }

        /// <summary>AI에게 넘길 역할 메모.</summary>
        public string RoleMemo { get; set; } = "";
    }

    /// <summary>통화가 연결될 때의 시작 값.</summary>
    public static class CallStartValues
    {
        public const int CrackdownPenalty = 5;
        /// <summary>역함정 인물(데이터의 decoy)이 받는 보너스.</summary>
        public const int DecoyBonus = 15;

        /// <summary>
        /// 시작 신뢰도. 인물의 시작값에 난이도 보너스를 더하고,
        /// 단속이 뜬 날이면 5를 빼고, 역함정 인물이면 15를 더한 뒤 0~100으로 자른다.
        /// </summary>
        public static int Trust(int personaTrust, int difficultyBonus, bool crackdown, bool decoy)
        {
            int value = personaTrust + difficultyBonus;
            if (crackdown) value -= CrackdownPenalty;
            if (decoy) value += DecoyBonus;
            return Math.Clamp(value, 0, 100);
        }

        /// <summary>새 통화 상태를 만든다. 시작 기분은 인물의 시작값 그대로다.</summary>
        public static CallState Create(string personaId, Difficulty difficulty, int personaTrust, int personaMood,
            int difficultyBonus, bool crackdown, bool decoy)
        {
            return new CallState(personaId, difficulty, Trust(personaTrust, difficultyBonus, crackdown, decoy), personaMood);
        }
    }
}
