using System.Collections.Generic;

namespace Game.Records
{
    /// <summary>A8 "문자와 채팅" 묶음.</summary>
    public sealed class MessagingRecord
    {
        /// <summary>문자 링크를 누른 사람(인물 id).</summary>
        public HashSet<string> SmsClicked { get; } = new HashSet<string>();

        /// <summary>내일 명단에 오를 문자 클릭 수.</summary>
        public int SmsLeadsTomorrow { get; set; }

        /// <summary>오늘 명단에 오른 문자 클릭 수. 저장하지 않는다.</summary>
        public int SmsLeadsToday { get; set; }

        /// <summary>채팅방 상태(방 id별).</summary>
        public Dictionary<string, ChatRoomState> ChatRooms { get; } = new Dictionary<string, ChatRoomState>();

        /// <summary>방 상태를 돌려준다. 없으면 만든다.</summary>
        public ChatRoomState Room(string roomId)
        {
            if (!ChatRooms.TryGetValue(roomId, out var state))
            {
                state = new ChatRoomState();
                ChatRooms[roomId] = state;
            }
            return state;
        }

        public void Reset()
        {
            SmsClicked.Clear();
            SmsLeadsTomorrow = 0;
            SmsLeadsToday = 0;
            ChatRooms.Clear();
        }
    }

    /// <summary>톡톡(F22) 방 하나의 상태.</summary>
    public sealed class ChatRoomState
    {
        public int Trust { get; set; }
        public bool Blocked { get; set; }

        /// <summary>로맨스 방에서 고른 프로필 번호. 고르지 않았으면 -1.</summary>
        public int ProfileIndex { get; set; } = -1;
    }
}
