namespace Game.Prototype
{
    // 5일차 퇴근 뒤 선택(서브 1장)이 어느 엔딩으로 가는지. 조건은 화면에 알려 주지 않고, 모자라면 처리 엔딩.
    public static class EndingChoiceRules
    {
        public static string Decide(string choice)
        {
            string ending;
            switch (choice)
            {
                case EndingChoice.Continue: ending = DayRecord.OverDays >= 4 ? EndingId.Loyal : EndingId.Disposal; break;
                case EndingChoice.Send:
                    ending = DayRecord.EvidenceCount("call_") >= 3 && DayRecord.EvidenceCount("acct_") >= 2 && DayRecord.EvidenceCount("watch_") >= 1
                        ? EndingId.Whistle : EndingId.Disposal;
                    break;
                default: ending = DayRecord.Trash.Count >= 5 && DayRecord.ZipOpened ? EndingId.Escape : EndingId.Disposal; break;
            }
            return ending;
        }
    }
}
