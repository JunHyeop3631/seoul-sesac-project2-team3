using System.Collections.Generic;

namespace Game.Prototype
{
    public class CallState
    {
        public Persona Persona;
        public float Trust;
        public float Mood;
        public int Stage = 1;               // 1 본인 확인, 2 상황 주입, 3 정보 획득, 4 송금 유도
        public int Tier;                    // 난이도 (Difficulty). 통화가 시작될 때 정해짐
        public int Turns;
        public string LastPlayerLine;
        public string PendingCode;           // 게임이 미리 만들어 두는 승인번호. 송금에 응하면 피해자가 이 번호를 불러 줌
        public string Scheme;                // 플레이어 말에서 판정한 수법(prosecutor | loan). 아직 모르면 null
        public bool Held;                    // 통화 대기(상대가 통장을 찾으러 감)를 이미 했는지
        public bool OnHold;                  // 지금 대기 중인지
        public bool PlayerSpoke;             // 플레이어가 한 마디라도 했는지(첫마디 판정용)

        // ---- 서브 기획 수법 ----
        public int RoleIndex = -1;           // 역할 교대(카드 배송 사칭)에서 지금 연기 중인 역할
        public int RolePreset = -1;          // 그 역할을 연기할 때 쓴 목소리 변조기 프리셋
        public bool NewsUsed;                // 오늘의 뉴스를 녹였는지(한 통화 한 번)
        public bool DocSent;                 // 공문을 보냈는지(한 통화 한 번)
        public bool KidnapStarted;           // 납치·협박형 시간 제한이 시작됐는지
        public bool Stung;                   // 역함정 경찰에게 걸림
        public string LastRoleNote;          // 모델에게 넘길 역할 교대 메모
        public bool VoiceSlip;               // 이번 턴 딥보이스가 어색하게 들렸는지(가족 사칭)
        public bool DocJustSent;             // 방금 공문을 보냄(이번 턴 메모)
        public readonly HashSet<string> UsedClues = new HashSet<string>();
        public readonly List<(bool player, string text)> Log = new List<(bool, string)>();

        public bool Panic => Mood < 30f && Trust >= 40f;
        public string Quadrant =>
            Trust >= 50f ? (Mood < 40f ? "panic" : "coop") : (Mood < 40f ? "hostile" : "wary");
    }
}
