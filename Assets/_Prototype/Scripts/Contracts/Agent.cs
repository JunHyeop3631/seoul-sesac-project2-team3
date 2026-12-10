using System;

namespace Game.Prototype
{
    // 순위표의 한 사람: 플레이어나 동료.
    [Serializable]
    public class Agent
    {
        public string name;
        public long amount;
        public int count;      // 성공 횟수
        public bool isPlayer;
    }
}
