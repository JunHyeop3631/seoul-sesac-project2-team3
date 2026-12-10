namespace Game.Prototype
{
    public struct VictimReply
    {
        public string Text;
        public float TrustDelta;
        public float MoodDelta;
        public VictimAction Action;
        public string[] UsedClues;
        public float ClueBonus;              // TrustDelta 중 단서 덕분에 오른 몫. 플레이어가 찾지 않은 단서면 게임이 빼 버림
        public string Scheme;                // 이번 말까지 보고 판정한 수법. prosecutor | loan | other | null(아직 모름)
    }
}
