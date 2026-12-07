using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Game.Prototype
{
    // 씬을 다시 불러와도 남는 회차 기록(메인 6-7, 서브 1·6·7·10·12장).
    // 하루가 끝나 근무 종료 창이 뜰 때 자동 저장하고, 저장 칸은 하나다(서브 12장).
    public static class DayRecord
    {
        public const int MaxWarnings = 2;
        public const int LastDay = 5;

        public static int Day = 1;
        public static int Warnings;
        public static long Total;                                          // 지난 날들의 누적 실적
        public static readonly HashSet<string> Paid = new HashSet<string>();     // 송금한 피해자는 다시 안 받음
        public static bool LastMet;                                        // 방금 끝난 날의 할당량 달성 여부
        public static readonly HashSet<string> Removed = new HashSet<string>();  // 처분되거나 사라진 동료(다음 날부터 자리가 빔)

        // ---- 위험도와 단속(서브 7장) ----
        public static float Risk;                                          // 0~100. 100이면 바로 검거
        public static readonly HashSet<string> Reported = new HashSet<string>(); // 신고하겠다며 끊은 사람(명단에서 빠지고 다시 안 받음)
        public static readonly HashSet<string> Contacted = new HashSet<string>(); // 한 번 수법을 들은 사람: 다시 걸면 목소리를 알아본다
        public static readonly HashSet<string> Refused = new HashSet<string>();   // 알아보고 끊은 뒤 수신 거부한 사람
        public static int NumberReports;                                   // 지금 번호로 쌓인 신고
        public static int NumberIndex;                                     // 몇 번째 번호인지
        public static bool NumberBlocked;

        // ---- 진행과 상점(서브 10장) ----
        public static long Cut;                                            // 내 몫(실적의 10%)
        public static long Graduation = 1_000_000_000;                     // 실장님이 말하는 '졸업 금액'
        public static int GradRaises;
        public static bool PremiumDb;                                      // 오늘 하루 명단 정보가 정확함
        public static bool PremiumDbTomorrow;
        public static int VoiceUpgrade;                                    // 목소리 변조기 업그레이드 단계
        public static bool GratitudeUsed;                                  // 실장님에게 바치는 성의(한 회차 한 번)
        public static long QuotaBonusTomorrow;                             // 동료 탈주 뒤 다음 날 할당량 인상

        // ---- 엔딩 조건(서브 6장) ----
        public static int OverDays;                                        // 할당량 120% 이상을 채운 날 수
        public static readonly HashSet<string> Trash = new HashSet<string>();    // 찾은 휴지통 파일
        public static bool ZipOpened;
        public static readonly List<string> Evidence = new List<string>(); // 증거 폴더 파일 id(call_, acct_, watch_)
        public static int OrgStrikes;                                      // 순찰에 들킨 횟수. 3이면 처리
        public static readonly List<Victim> Victims = new List<Victim>();  // 후일담용
        public static readonly HashSet<string> MailRead = new HashSet<string>();

        // ---- 문자와 채팅(서브 3장) ----
        public static readonly HashSet<string> SmsClicked = new HashSet<string>();
        public static int SmsLeadsTomorrow;                                // 대량 발송에서 클릭한 사람(다음 날 명단 보너스)
        public static int SmsLeadsToday;
        public static readonly Dictionary<string, ChatSave> Chats = new Dictionary<string, ChatSave>();

        // ---- 화면 밖 상태 ----
        public static bool Booted;                                         // 타이틀을 지나 근무를 시작했는지
        public static bool OpeningShown;                                   // 오프닝(형광등, 부팅)을 봤는지
        public static bool SeatMoved;                                      // 2일차 전임자 자리로 옮김

        [Serializable]
        public class Victim
        {
            public string id;
            public string name;
            public long amount;
            public int day;
            public bool frozen;      // 지급정지로 일부 돌려받음
            public string aftermath;
        }

        [Serializable]
        public class ChatSave
        {
            public string id;
            public float trust;
            public bool done;
            public bool burned;      // 들켜서 차단됨
            public string profile;   // 로맨스 가짜 프로필
            public List<string> lines = new List<string>(); // "me|..." "them|..."
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            Day = 1; Warnings = 0; Total = 0; LastMet = false;
            Paid.Clear(); Removed.Clear();
            Risk = 0; Reported.Clear(); Contacted.Clear(); Refused.Clear(); NumberReports = 0; NumberIndex = 0; NumberBlocked = false;
            Cut = 0; Graduation = 1_000_000_000; GradRaises = 0;
            PremiumDb = false; PremiumDbTomorrow = false; VoiceUpgrade = 0; GratitudeUsed = false; QuotaBonusTomorrow = 0;
            OverDays = 0; Trash.Clear(); ZipOpened = false; Evidence.Clear(); OrgStrikes = 0; Victims.Clear(); MailRead.Clear();
            SmsClicked.Clear(); SmsLeadsTomorrow = 0; SmsLeadsToday = 0; Chats.Clear();
            SeatMoved = false;
            // Booted 와 OpeningShown 은 '처음부터' 때 타이틀로 돌아가므로 여기서 지우지 않는다(타이틀이 직접 관리)
        }

        public static int EvidenceCount(string prefix)
        {
            int n = 0;
            foreach (var e in Evidence) if (e.StartsWith(prefix)) n++;
            return n;
        }

        public static string RiskWord =>
            Risk >= 70f ? "위험" : Risk >= 40f ? "경고" : "주의";

        public static ChatSave Chat(string id)
        {
            if (!Chats.TryGetValue(id, out var c)) Chats[id] = c = new ChatSave { id = id };
            return c;
        }

        // ---------- 저장(서브 12장) ----------

        [Serializable]
        class Snapshot
        {
            public int day, warnings, numberReports, numberIndex, gradRaises, voiceUpgrade, overDays, orgStrikes, smsLeadsTomorrow;
            public long total, cut, graduation, quotaBonusTomorrow;
            public float risk;
            public bool numberBlocked, premiumDbTomorrow, gratitudeUsed, zipOpened, seatMoved;
            public List<string> paid, removed, reported, trash, evidence, mailRead, smsClicked, contacted, refused;
            public List<Victim> victims;
            public List<ChatSave> chats;
        }

        public static string SavePath => Path.Combine(Application.persistentDataPath, "sogang2_save.json");
        public static bool HasSave => File.Exists(SavePath);

        // 근무 종료 창이 뜰 때 부른다. 저장되는 날짜는 '다음 날 아침'이다(이어하기는 다음 날 출근부터).
        public static void Save(int nextDay, long totalAfter)
        {
            try
            {
                var s = new Snapshot
                {
                    day = nextDay, warnings = Warnings, numberReports = NumberReports, numberIndex = NumberIndex,
                    gradRaises = GradRaises, voiceUpgrade = VoiceUpgrade, overDays = OverDays, orgStrikes = OrgStrikes,
                    smsLeadsTomorrow = SmsLeadsTomorrow, total = totalAfter, cut = Cut, graduation = Graduation,
                    quotaBonusTomorrow = QuotaBonusTomorrow, risk = Risk, numberBlocked = NumberBlocked,
                    premiumDbTomorrow = PremiumDbTomorrow, gratitudeUsed = GratitudeUsed, zipOpened = ZipOpened, seatMoved = SeatMoved,
                    paid = new List<string>(Paid), removed = new List<string>(Removed), reported = new List<string>(Reported),
                    trash = new List<string>(Trash), evidence = new List<string>(Evidence), mailRead = new List<string>(MailRead),
                    smsClicked = new List<string>(SmsClicked), contacted = new List<string>(Contacted), refused = new List<string>(Refused), victims = new List<Victim>(Victims), chats = new List<ChatSave>(Chats.Values),
                };
                File.WriteAllText(SavePath, JsonUtility.ToJson(s, true));
            }
            catch (Exception e) { Debug.LogWarning("[Proto] 저장 실패: " + e.Message); }
        }

        public static bool Load()
        {
            try
            {
                if (!HasSave) return false;
                var s = JsonUtility.FromJson<Snapshot>(File.ReadAllText(SavePath));
                if (s == null) return false;
                Reset();
                Day = Mathf.Clamp(s.day, 1, LastDay); Warnings = s.warnings; NumberReports = s.numberReports; NumberIndex = s.numberIndex;
                GradRaises = s.gradRaises; VoiceUpgrade = s.voiceUpgrade; OverDays = s.overDays; OrgStrikes = s.orgStrikes;
                SmsLeadsTomorrow = s.smsLeadsTomorrow; Total = s.total; Cut = s.cut; Graduation = s.graduation > 0 ? s.graduation : Graduation;
                QuotaBonusTomorrow = s.quotaBonusTomorrow; Risk = s.risk; NumberBlocked = s.numberBlocked;
                PremiumDbTomorrow = s.premiumDbTomorrow; GratitudeUsed = s.gratitudeUsed; ZipOpened = s.zipOpened; SeatMoved = s.seatMoved;
                Add(Paid, s.paid); Add(Removed, s.removed); Add(Reported, s.reported); Add(Trash, s.trash);
                Add(MailRead, s.mailRead); Add(SmsClicked, s.smsClicked); Add(Contacted, s.contacted); Add(Refused, s.refused);
                if (s.evidence != null) Evidence.AddRange(s.evidence);
                if (s.victims != null) Victims.AddRange(s.victims);
                if (s.chats != null) foreach (var c in s.chats) if (c != null && !string.IsNullOrEmpty(c.id)) Chats[c.id] = c;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Proto] 불러오기 실패: " + e.Message);
                return false;
            }
        }

        public static void DeleteSave()
        {
            try { if (HasSave) File.Delete(SavePath); } catch { }
        }

        static void Add(HashSet<string> set, List<string> list)
        {
            if (list != null) foreach (var x in list) set.Add(x);
        }
    }
}
