using System;
using System.Collections;
using System.Collections.Generic;

namespace Game.Prototype
{
    // 기획서 10장 계약 2: 대화 모듈 인터페이스.
    // 가짜 모드(MockDialogue)와 실제 AI 모드가 같은 인터페이스를 쓴다. AI 연결은 맨 마지막 단계.

    public enum VictimAction { Continue, Hesitate, HangUp, Comply }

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

    public struct VictimReply
    {
        public string Text;
        public float TrustDelta;
        public float MoodDelta;
        public VictimAction Action;
        public string[] UsedClues;
        public float ClueBonus;              // TrustDelta 중 단서 덕분에 오른 몫. 플레이어가 찾지 않은 단서면 게임이 빼 버림
        public string Scheme;                // 이번 말까지 보고 판정한 수법. prosecutor | loan | other | null(아직 모름)
    }

    public interface IDialogueModule
    {
        string Name { get; }
        string Greeting(CallState state);
        IEnumerator Respond(CallState state, string playerLine, Action<VictimReply> done);
    }

    [Flags]
    public enum LineKind
    {
        None = 0,
        Name = 1,
        Authority = 2,
        Threat = 4,
        Loan = 8,
        AskInfo = 16,
        Money = 32,
        Reassure = 64,
        Rude = 128,
        Family = 256,     // 가족 호칭으로 자기를 밝힘(가족 사칭)
    }

    // 플레이어 문장을 대략적인 의도로 나눈다. 단계 판정은 게임 규칙이라 모듈과 상관없이 여기서 함.
    public static class LineClassifier
    {
        static readonly string[] Authority = { "검찰", "수사관", "검사", "수사청", "경찰", "금감원", "금융감독", "은행", "대리", "상담원", "팀장", "과장", "직원" };
        static readonly string[] Threat = { "구속", "체포", "연루", "범죄", "사건", "불이익", "처벌", "압류", "도용", "피의자", "소환", "영장", "급하", "당장", "오늘 안",
            "발급", "부정 사용", "부정사용", "결제", "환급", "과태료", "미납", "사고", "다쳤", "납치", "데리고 있", "고장", "합의금" };
        static readonly string[] Loan = { "대출", "금리", "한도", "갈아", "대환", "이자", "저금리", "상환", "승인" };
        static readonly string[] AskInfo = { "어느 은행", "거래 은행", "거래하시는", "주거래", "계좌", "통장", "잔액", "잔고", "카드", "인증번호", "링크" };
        static readonly string[] Money = { "송금", "이체", "입금", "보내", "옮기", "인출", "현금", "안전 계좌", "안전계좌", "보호 계좌", "부쳐", "기프트", "합의금" };
        static readonly string[] Reassure = { "걱정", "괜찮", "도와", "안전", "보호", "해결", "천천히", "안심" };
        static readonly string[] Rude = { "씨발", "시발", "병신", "닥쳐", "개새", "미친" };

        public static LineKind Classify(string line, Persona p)
        {
            var k = LineKind.None;
            if (string.IsNullOrWhiteSpace(line)) return k;
            if (p != null && (Has(line, p.name) || Has(line, p.name.Substring(0, 1) + "씨") || Has(line, p.name.Substring(1) + "님")))
                k |= LineKind.Name;
            if (Any(line, Authority)) k |= LineKind.Authority;
            if (Any(line, Threat)) k |= LineKind.Threat;
            if (Any(line, Loan)) k |= LineKind.Loan;
            if (Any(line, AskInfo)) k |= LineKind.AskInfo;
            if (Any(line, Money)) k |= LineKind.Money;
            if (Any(line, Reassure)) k |= LineKind.Reassure;
            if (Any(line, Rude)) k |= LineKind.Rude;
            if (p != null && !string.IsNullOrEmpty(p.familyCall) && Has(line, p.familyCall)) k |= LineKind.Family | LineKind.Name;
            return k;
        }

        // 기획서 메인 6-3: 수법은 고르지 않고 플레이어가 밝힌 신분으로 판정한다.
        static readonly string[] Prosecutor = { "검찰", "수사관", "검사", "수사청", "수사과", "경찰", "형사", "금감원", "금융감독", "지검", "사건", "연루", "피의자", "명의 도용", "명의가 도용" };
        static readonly string[] LoanWords = { "대출", "금리", "대환", "저금리", "한도", "상담원", "상담사", "갈아타", "이자" };

        public static string DetectScheme(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return null;
            int pro = Count(line, Prosecutor), loan = Count(line, LoanWords);
            string best = null; int bestN = 0;
            if (pro > 0 || loan > 0) { best = pro >= loan ? SchemeRules.Prosecutor : SchemeRules.Loan; bestN = Math.Max(pro, loan); }
            // 날이 지나며 열린 수법은 대본 데이터의 낱말로 판정한다(서브 2장). 낱말이 더 많이 걸린 쪽이 이긴다.
            foreach (var d in Campaign.Scripts())
            {
                if (d.keywords == null || d.id == SchemeRules.Prosecutor || d.id == SchemeRules.Loan) continue;
                int n = Count(line, d.keywords);
                if (n > bestN || (n > 0 && n == bestN && best == SchemeRules.Prosecutor && d.id == SchemeRules.Card)) { best = d.id; bestN = n; }
            }
            return best;
        }

        // 카드 배송 사칭: 지금 말에서 밝힌 역할(배송원, 카드사, 수사관). 없으면 -1
        public static int DetectRole(string line, ScriptDoc doc)
        {
            if (doc?.roleWords == null || string.IsNullOrWhiteSpace(line)) return -1;
            int found = -1, best = 0;
            for (int i = 0; i < doc.roleWords.Length; i++)
            {
                int n = Count(line, doc.roleWords[i].Split('|'));
                if (n > best) { best = n; found = i; }
            }
            return found;
        }

        public static bool Contains(string line, string[] words) => line != null && words != null && Any(line, words);

        static int Count(string line, string[] words) { int n = 0; foreach (var w in words) if (Has(line, w)) n++; return n; }

        public static IEnumerable<Clue> CluesIn(string line, Persona p)
        {
            if (p?.clues == null) yield break;
            foreach (var c in p.clues)
            {
                if (c.keywords == null) continue;
                foreach (var w in c.keywords)
                    if (Has(line, w)) { yield return c; break; }
            }
        }

        static bool Has(string line, string w) => !string.IsNullOrEmpty(w) && line.IndexOf(w, StringComparison.Ordinal) >= 0;
        static bool Any(string line, string[] words) { foreach (var w in words) if (Has(line, w)) return true; return false; }
    }

    // 기획서 메인 6-3, 6-10: 수법 판정과 적합도.
    public static class SchemeRules
    {
        public const string Prosecutor = "prosecutor", Loan = "loan", Other = "other";
        public const string Card = "card", Family = "family", Kidnap = "kidnap", Refund = "refund";
        public static readonly string[] All = { Prosecutor, Loan, Card, Family, Kidnap, Refund, Other };
        public const float MismatchPenalty = 10f;   // 그 사람에게 안 맞는 수법이 처음 판정될 때 깎이는 신뢰(초안 수치)

        // 대본 앱과 단계 표시에 쓸 수 있는 수법인지
        public static bool HasScript(string scheme)
        {
            if (string.IsNullOrEmpty(scheme)) return false;
            foreach (var d in Campaign.Scripts()) if (d.id == scheme) return true;
            return false;
        }

        public static string Normalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            return Array.IndexOf(All, s) >= 0 ? s : null;
        }
    }

    // 기획서 6-6 요구 단계 표. 판정은 게임이 한다.
    public static class StageRules
    {
        public static readonly string[] Names = { "", "본인 확인", "상황 주입", "정보 획득", "송금 유도" };
        public const float TransferTrust = 75f, PanicTransferTrust = 55f;

        // 난이도에 따라 문턱이 낮아진다
        public static float Transfer(int tier) => Difficulty.Gate(tier, TransferTrust);
        public static float PanicTransfer(int tier) => Difficulty.Gate(tier, PanicTransferTrust);

        public static bool CanAdvance(int stage, float trust, float mood, LineKind kind, int tier = Difficulty.Hard)
        {
            bool panic = mood < 30f && trust >= Difficulty.Gate(tier, 40f);
            switch (stage)
            {
                case 1: return trust >= Difficulty.Gate(tier, 25f) && (kind & (LineKind.Name | LineKind.Authority)) != 0;
                case 2: return trust >= Difficulty.Gate(tier, 45f) && (kind & (LineKind.Threat | LineKind.Loan | LineKind.Family)) != 0;
                case 3: return (trust >= Difficulty.Gate(tier, 60f) || panic) && (kind & (LineKind.AskInfo | LineKind.Money)) != 0;
                case 4: return (trust >= Transfer(tier) || (panic && trust >= PanicTransfer(tier))) && (kind & LineKind.Money) != 0;
            }
            return false;
        }
    }

    // 초반 온보딩용 난이도. 플레이어가 송금을 성공시킨 횟수로 정한다.
    // 첫 성공 전에는 적은 말로도 빨리 넘어오고, 성공이 쌓일수록 원래 난이도로 돌아간다.
    public static class Difficulty
    {
        public const int Easy = 0, Normal = 1, Hard = 2;
        public static readonly string[] Names = { "쉬움", "보통", "어려움" };

        static readonly float[] StartBonus = { 20f, 10f, 0f };   // 시작 신뢰도 보너스
        static readonly float[] GainMul = { 1.8f, 1.35f, 1f };   // 오르는 폭 배수
        static readonly float[] LossMul = { 0.5f, 0.75f, 1f };   // 깎이는 폭 배수
        static readonly float[] GateMul = { 0.65f, 0.82f, 1f };  // 단계 문턱 배수

        public static int Current
        {
            get
            {
                int n = ProtoGame.I != null && ProtoGame.I.Player != null ? ProtoGame.I.Player.count : 0;
                return n <= 0 ? Easy : n <= 2 ? Normal : Hard;
            }
        }

        static int T(int tier) => tier < 0 ? 0 : tier > 2 ? 2 : tier;

        public static float StartTrust(int tier, float baseTrust) => baseTrust + StartBonus[T(tier)];
        public static float Gate(int tier, float value) => value * GateMul[T(tier)];

        // 신뢰도가 낮을 때 그럴듯한 말을 들으면 더 크게 오른다(어느 난이도든).
        public static float TrustDelta(int tier, float trust, float d)
        {
            if (d > 0f) return d * GainMul[T(tier)] * (trust < 35f ? 1.25f : 1f);
            return d * LossMul[T(tier)];
        }

        public static float MaxGain(int tier, float baseMax) => baseMax * GainMul[T(tier)];
    }
}
