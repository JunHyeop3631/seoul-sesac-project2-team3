using System;
using System.Collections.Generic;

namespace Game.Records
{
    /// <summary>
    /// A8 날짜 간 기록. 씬을 다시 불러와도 남아야 하는 값을 묶음별로 보관한다.
    /// 값만 가진다. 파일로 쓰고 읽는 일은 저장(A18)이 한다.
    /// 저장 파일에 들어가지 않는 값에는 "저장 안 함"이라고 적었다.
    /// </summary>
    public sealed class CarryOverRecord
    {
        public ProgressRecord Progress { get; } = new ProgressRecord();
        public RiskRecord Risk { get; } = new RiskRecord();
        public WalletRecord Wallet { get; } = new WalletRecord();
        public EndingRecord Ending { get; } = new EndingRecord();
        public MessagingRecord Messaging { get; } = new MessagingRecord();
        public ScreenRecord Screen { get; } = new ScreenRecord();

        /// <summary>
        /// 처음 상태로 되돌린다. "타이틀을 지났는지"와 "오프닝을 봤는지"는 남는다.
        /// 그 둘은 타이틀과 엔딩이 직접 고친다.
        /// </summary>
        public void Reset()
        {
            Progress.Reset();
            Risk.Reset();
            Wallet.Reset();
            Ending.Reset();
            Messaging.Reset();
            Screen.Reset();
        }
    }

    /// <summary>진행. 방금 끝난 날의 달성 여부만 저장하지 않는다.</summary>
    public sealed class ProgressRecord
    {
        public const int FirstDay = 1;
        public const int LastDay = 5;
        public const int MaxWarnings = 2;

        int day = FirstDay;
        int warnings;
        long pastEarnings;

        /// <summary>며칠째인지. 1~5.</summary>
        public int Day
        {
            get => day;
            set => day = Math.Clamp(value, FirstDay, LastDay);
        }

        /// <summary>경고 수. 0~2.</summary>
        public int Warnings
        {
            get => warnings;
            set => warnings = Math.Clamp(value, 0, MaxWarnings);
        }

        /// <summary>지난 날들의 누적 실적(원). 오늘 실적은 들어 있지 않다.</summary>
        public long PastEarnings
        {
            get => pastEarnings;
            set => pastEarnings = Math.Max(0, value);
        }

        /// <summary>송금한 피해자의 인물 식별자.</summary>
        public HashSet<string> PaidVictims { get; } = new HashSet<string>();

        /// <summary>처분되거나 탈주한 동료의 자리 번호. 게임 데이터의 동료 항목에 적힌 글자 그대로다("03번").</summary>
        public HashSet<string> RemovedSeats { get; } = new HashSet<string>();

        /// <summary>방금 끝난 날에 할당량을 채웠는지. 저장 안 함.</summary>
        public bool LastDayMet { get; set; }

        public void Reset()
        {
            day = FirstDay;
            warnings = 0;
            pastEarnings = 0;
            PaidVictims.Clear();
            RemovedSeats.Clear();
            LastDayMet = false;
        }
    }

    /// <summary>위험과 단속. 모두 저장한다.</summary>
    public sealed class RiskRecord
    {
        public const int MaxRisk = 100;

        int risk;
        int reportsOnNumber;
        int numberSwaps;

        /// <summary>위험도. 0~100.</summary>
        public int Risk
        {
            get => risk;
            set => risk = Math.Clamp(value, 0, MaxRisk);
        }

        /// <summary>신고한 사람.</summary>
        public HashSet<string> Reporters { get; } = new HashSet<string>();

        /// <summary>통화한 사람.</summary>
        public HashSet<string> Called { get; } = new HashSet<string>();

        /// <summary>수신 거부한 사람.</summary>
        public HashSet<string> Refusers { get; } = new HashSet<string>();

        /// <summary>지금 번호에 쌓인 신고 수.</summary>
        public int ReportsOnNumber
        {
            get => reportsOnNumber;
            set => reportsOnNumber = Math.Max(0, value);
        }

        /// <summary>발신 번호를 바꾼 횟수. 0이면 첫 번호를 쓰는 중이다.</summary>
        public int NumberSwaps
        {
            get => numberSwaps;
            set => numberSwaps = Math.Max(0, value);
        }

        public bool NumberBlocked { get; set; }

        public void Reset()
        {
            risk = 0;
            Reporters.Clear();
            Called.Clear();
            Refusers.Clear();
            reportsOnNumber = 0;
            numberSwaps = 0;
            NumberBlocked = false;
        }
    }

    /// <summary>
    /// 위험도를 글자로 바꾼다. 40 미만 "주의", 40 이상 "경계", 70 이상 "위험".
    /// 가운데 단계는 할당량 미달 경고(A4)와 헷갈리지 않게 "경고"라고 쓰지 않는다.
    /// </summary>
    public static class RiskWords
    {
        public const int AlertFrom = 40;
        public const int DangerFrom = 70;

        public static string For(int risk)
        {
            if (risk >= DangerFrom) return "위험";
            if (risk >= AlertFrom) return "경계";
            return "주의";
        }
    }

    /// <summary>내 몫과 상점. 오늘의 고급 유출 DB만 저장하지 않는다.</summary>
    public sealed class WalletRecord
    {
        public const long InitialGraduationGoal = 1_000_000_000;
        public const int MaxChangerLevel = 2;

        long myShare;
        long graduationGoal = InitialGraduationGoal;
        int goalRaises;
        int changerLevel;
        long quotaRaiseTomorrow;

        /// <summary>내 몫(원).</summary>
        public long MyShare
        {
            get => myShare;
            set => myShare = Math.Max(0, value);
        }

        /// <summary>졸업 금액(원). 처음 10억 원.</summary>
        public long GraduationGoal
        {
            get => graduationGoal;
            set => graduationGoal = Math.Max(0, value);
        }

        /// <summary>졸업 금액이 오른 횟수.</summary>
        public int GoalRaises
        {
            get => goalRaises;
            set => goalRaises = Math.Max(0, value);
        }

        /// <summary>오늘 고급 유출 DB가 켜져 있는지. 저장 안 함.</summary>
        public bool PremiumDbToday { get; set; }

        /// <summary>내일 쓸 고급 유출 DB를 샀는지.</summary>
        public bool PremiumDbTomorrow { get; set; }

        /// <summary>변조기 업그레이드 단계. 0~2.</summary>
        public int ChangerLevel
        {
            get => changerLevel;
            set => changerLevel = Math.Clamp(value, 0, MaxChangerLevel);
        }

        /// <summary>이번 회차에 "실장님께 성의"를 샀는지.</summary>
        public bool BribeUsed { get; set; }

        /// <summary>내일 할당량에 더해질 인상분(원).</summary>
        public long QuotaRaiseTomorrow
        {
            get => quotaRaiseTomorrow;
            set => quotaRaiseTomorrow = Math.Max(0, value);
        }

        public void Reset()
        {
            myShare = 0;
            graduationGoal = InitialGraduationGoal;
            goalRaises = 0;
            PremiumDbToday = false;
            PremiumDbTomorrow = false;
            changerLevel = 0;
            BribeUsed = false;
            quotaRaiseTomorrow = 0;
        }
    }

    /// <summary>엔딩 조건. 모두 저장한다.</summary>
    public sealed class EndingRecord
    {
        /// <summary>증거 식별자의 앞머리. 뒤에 인물 식별자나 날짜가 붙는다.</summary>
        public const string CallEvidence = "call_";
        public const string AccountEvidence = "acct_";
        public const string WatchEvidence = "watch_";

        int overfillDays;
        int patrolCatches;

        /// <summary>할당량을 넘치게 채운 날 수.</summary>
        public int OverfillDays
        {
            get => overfillDays;
            set => overfillDays = Math.Max(0, value);
        }

        /// <summary>찾은 휴지통 파일.</summary>
        public HashSet<string> FoundTrashFiles { get; } = new HashSet<string>();

        /// <summary>압축 파일을 풀었는지.</summary>
        public bool ArchiveOpened { get; set; }

        /// <summary>증거 파일. 같은 것은 한 번만 들어간다.</summary>
        public HashSet<string> Evidence { get; } = new HashSet<string>();

        /// <summary>순찰 적발 횟수.</summary>
        public int PatrolCatches
        {
            get => patrolCatches;
            set => patrolCatches = Math.Max(0, value);
        }

        /// <summary>후일담용 피해자 기록. 입금된 순서다.</summary>
        public List<VictimRecord> Victims { get; } = new List<VictimRecord>();

        /// <summary>읽은 메일.</summary>
        public HashSet<string> ReadMails { get; } = new HashSet<string>();

        /// <summary>앞머리가 같은 증거의 수. 예: <see cref="CallEvidence"/>.</summary>
        public int CountEvidence(string prefix)
        {
            if (string.IsNullOrEmpty(prefix)) return Evidence.Count;

            int count = 0;
            foreach (string id in Evidence)
            {
                if (id.StartsWith(prefix, StringComparison.Ordinal)) count++;
            }
            return count;
        }

        public void Reset()
        {
            overfillDays = 0;
            FoundTrashFiles.Clear();
            ArchiveOpened = false;
            Evidence.Clear();
            patrolCatches = 0;
            Victims.Clear();
            ReadMails.Clear();
        }
    }

    /// <summary>입금 때 남기는 피해자 기록 한 건.</summary>
    public sealed class VictimRecord
    {
        public VictimRecord(string name, long amount, int day, string aftermath)
        {
            Name = name ?? "";
            Amount = amount;
            Day = day;
            Aftermath = aftermath ?? "";
        }

        public string Name { get; }
        public long Amount { get; }
        public int Day { get; }

        /// <summary>데이터의 후일담 문장. 없으면 빈 글자다.</summary>
        public string Aftermath { get; }

        /// <summary>지급정지로 일부를 돌려받았는지.</summary>
        public bool PartlyReturned { get; set; }
    }

    /// <summary>문자와 채팅. 오늘 명단에 오른 문자 클릭 수만 저장하지 않는다.</summary>
    public sealed class MessagingRecord
    {
        readonly Dictionary<string, ChatRoomState> chatRooms = new Dictionary<string, ChatRoomState>();
        int smsClicksTomorrow;
        int smsClicksToday;

        /// <summary>문자 링크를 누른 사람.</summary>
        public HashSet<string> SmsClickers { get; } = new HashSet<string>();

        /// <summary>내일 명단에 오를 문자 클릭 수.</summary>
        public int SmsClicksTomorrow
        {
            get => smsClicksTomorrow;
            set => smsClicksTomorrow = Math.Max(0, value);
        }

        /// <summary>오늘 명단에 오른 문자 클릭 수. 저장 안 함.</summary>
        public int SmsClicksToday
        {
            get => smsClicksToday;
            set => smsClicksToday = Math.Max(0, value);
        }

        /// <summary>지금까지 만들어진 채팅방 상태.</summary>
        public IReadOnlyDictionary<string, ChatRoomState> ChatRooms => chatRooms;

        /// <summary>방 상태를 준다. 처음 찾는 방이면 새로 만든다.</summary>
        public ChatRoomState Room(string roomId)
        {
            if (string.IsNullOrEmpty(roomId)) throw new ArgumentException("방 식별자가 비어 있다.", nameof(roomId));

            if (!chatRooms.TryGetValue(roomId, out ChatRoomState room))
            {
                room = new ChatRoomState();
                chatRooms.Add(roomId, room);
            }
            return room;
        }

        public void Reset()
        {
            SmsClickers.Clear();
            smsClicksTomorrow = 0;
            smsClicksToday = 0;
            chatRooms.Clear();
        }
    }

    /// <summary>채팅방 하나의 상태.</summary>
    public sealed class ChatRoomState
    {
        int trust;

        /// <summary>방을 한 번이라도 열어 시작 신뢰도를 넣었는지.</summary>
        public bool Started { get; set; }

        /// <summary>신뢰도. 0~100.</summary>
        public int Trust
        {
            get => trust;
            set => trust = Math.Clamp(value, 0, 100);
        }

        /// <summary>상대가 신고하고 방이 막혔는지.</summary>
        public bool Blocked { get; set; }

        /// <summary>로맨스 방에서 고른 가짜 프로필. 고르지 않았으면 빈 글자다.</summary>
        public string ProfileId { get; set; } = "";

        /// <summary>오간 글. 순서대로 쌓인다.</summary>
        public List<ChatMessage> Messages { get; } = new List<ChatMessage>();
    }

    public readonly struct ChatMessage
    {
        public ChatMessage(bool fromPlayer, string text)
        {
            FromPlayer = fromPlayer;
            Text = text ?? "";
        }

        public bool FromPlayer { get; }
        public string Text { get; }
    }

    /// <summary>화면 밖의 값. 저장 파일에는 자리 옮김만 들어간다.</summary>
    public sealed class ScreenRecord
    {
        /// <summary>저장 안 함. 초기화에서도 빠진다.</summary>
        public bool TitlePassed { get; set; }

        /// <summary>저장 안 함. 초기화에서도 빠진다.</summary>
        public bool OpeningSeen { get; set; }

        public bool SeatMoved { get; set; }

        public void Reset()
        {
            SeatMoved = false;
        }
    }
}
