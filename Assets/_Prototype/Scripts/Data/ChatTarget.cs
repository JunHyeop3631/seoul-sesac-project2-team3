using System;

namespace Game.Prototype
{
    // 톡톡(채팅 사기, 서브 3장)
    [Serializable]
    public class ChatTarget
    {
        public string id;
        public string kind;          // family | romance | reading | used
        public string name;          // 대화방 이름
        public int day = 3;
        public long amount;
        public int startTrust = 20;
        public string opener;        // 상대 첫 메시지(답장형) 또는 비어 있으면 플레이어가 먼저
        public string personaId;     // 연결된 페르소나(가족 사칭이면 말투 단서를 이 사람 SNS에서 찾음)
        public string[] want;        // 이 상대에게 먹히는 낱말
        public string[] hate;        // 의심을 사는 낱말
        public string[] replies;     // 일반 반응
        public string[] warm;        // 신뢰가 높을 때 반응
        public string[] cold;        // 신뢰가 낮을 때 반응
        public string paid;          // 송금했을 때 마지막 말
        public string aftermath;
        public string goal;          // 대화방을 열면 맨 위에 보이는 목표(누구에게 무엇을)
        public string sheet;         // AI 답장용 상대 인물 설명. 가족 사칭이면 personaId 의 인물 시트 뒤에 붙는다
        public string situation;     // AI 답장용 상황(어디서 어떻게 대화하게 됐는지)
    }
}
