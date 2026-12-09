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
        public NameRecord Names { get; } = new NameRecord();

        /// <summary>이름이 비어 있으면 새 게임이다. 인트로(A0)를 띄울지 이 값으로 정한다.</summary>
        public bool IsNewGame => Names.IsEmpty;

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
            Names.Reset();
        }
    }

    /// <summary>플레이어 이름과 동료 이름. 동료는 자리 번호(0부터)로 찾는다.</summary>
    public sealed class NameRecord
    {
        readonly List<string> coworkers = new List<string>();

        public string Player { get; private set; } = "";

        public IReadOnlyList<string> Coworkers => coworkers;

        public bool IsEmpty => Player.Length == 0;

        /// <summary>이름을 한꺼번에 정한다. 빈 이름이 하나라도 있으면 받지 않는다.</summary>
        public void Assign(string player, IReadOnlyList<string> coworkerNames)
        {
            if (string.IsNullOrWhiteSpace(player)) throw new ArgumentException("플레이어 이름이 비어 있다.", nameof(player));
            if (coworkerNames == null) throw new ArgumentNullException(nameof(coworkerNames));
            foreach (string name in coworkerNames)
            {
                if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("동료 이름이 비어 있다.", nameof(coworkerNames));
            }

            Player = player;
            coworkers.Clear();
            coworkers.AddRange(coworkerNames);
        }

        public string Coworker(int seat)
        {
            if (seat < 0 || seat >= coworkers.Count) throw new ArgumentOutOfRangeException(nameof(seat));
            return coworkers[seat];
        }

        public void Reset()
        {
            Player = "";
            coworkers.Clear();
        }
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

    /// <summary>위험도를 글자로 바꾼다. 40 미만 "주의", 40 이상 "경고", 70 이상 "위험".</summary>
    public static class RiskWords
    {
        public const int WarningFrom = 40;
        public const int DangerFrom = 70;

        public static string For(int risk)
        {
            if (risk >= DangerFrom) return "위험";
            if (risk >= WarningFrom) return "경고";
            return "주의";
        }
    }
}
