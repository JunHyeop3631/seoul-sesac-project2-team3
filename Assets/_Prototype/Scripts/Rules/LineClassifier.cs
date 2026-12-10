using System;
using System.Collections.Generic;

namespace Game.Prototype
{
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

        // scripts: 오늘까지 열린 대본
        public static string DetectScheme(string line, List<ScriptDoc> scripts)
        {
            if (string.IsNullOrWhiteSpace(line)) return null;
            int pro = Count(line, Prosecutor), loan = Count(line, LoanWords);
            string best = null; int bestN = 0;
            if (pro > 0 || loan > 0) { best = pro >= loan ? SchemeRules.Prosecutor : SchemeRules.Loan; bestN = Math.Max(pro, loan); }
            // 날이 지나며 열린 수법은 대본 데이터의 낱말로 판정한다(서브 2장). 낱말이 더 많이 걸린 쪽이 이긴다.
            foreach (var d in scripts)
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
}
