using System;

namespace Game.Records
{
    /// <summary>
    /// A8 [변경 예정] 플레이어 이름과 동료 이름(자리 번호별). 이름 만들기(A10)가 채운다.
    /// </summary>
    public sealed class NameRecord
    {
        public const int CoworkerSeats = 7;

        readonly string[] coworkers = new string[CoworkerSeats];

        public string PlayerName { get; private set; } = "";

        /// <summary>플레이어 이름이 비어 있으면 새 게임이다.</summary>
        public bool IsEmpty => string.IsNullOrEmpty(PlayerName);

        /// <summary>자리 번호(0~6)의 동료 이름. 비어 있으면 빈 글자.</summary>
        public string Coworker(int seat)
        {
            CheckSeat(seat);
            return coworkers[seat] ?? "";
        }

        /// <summary>플레이어와 동료 7명의 이름을 한 번에 정한다.</summary>
        public void Assign(string playerName, string[] coworkerNames)
        {
            if (string.IsNullOrEmpty(playerName)) throw new ArgumentException("플레이어 이름이 비어 있다.", nameof(playerName));
            if (coworkerNames == null || coworkerNames.Length != CoworkerSeats)
                throw new ArgumentException("동료 이름은 " + CoworkerSeats + "개여야 한다.", nameof(coworkerNames));

            PlayerName = playerName;
            Array.Copy(coworkerNames, coworkers, CoworkerSeats);
        }

        public void Reset()
        {
            PlayerName = "";
            Array.Clear(coworkers, 0, coworkers.Length);
        }

        static void CheckSeat(int seat)
        {
            if (seat < 0 || seat >= CoworkerSeats) throw new ArgumentOutOfRangeException(nameof(seat));
        }
    }
}
