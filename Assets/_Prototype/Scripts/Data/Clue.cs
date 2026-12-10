using System;

namespace Game.Prototype
{
    [Serializable]
    public class Clue
    {
        public string id;
        public string note;        // 메모장에 남는 한 줄
        public string[] keywords;  // 플레이어가 통화 중 이 단어를 말하면 단서를 쓴 것으로 봄
        public string reaction;    // 단서를 처음 들었을 때 피해자 반응
    }
}
