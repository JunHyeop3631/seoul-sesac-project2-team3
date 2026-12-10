namespace Game.Prototype
{
    // 대포통장에 머무는 입금 한 건.
    public class MuleEntry
    {
        public string from;
        public string victimId;
        public long amount;
        public float arrived;     // 게임 분
        public float freezeAt;    // 게임 분. 0 이하면 신고 안 함
        public bool riskApplied, frozen, moved;
    }
}
