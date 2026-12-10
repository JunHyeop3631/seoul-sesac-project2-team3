namespace Game.Prototype
{
    // 건 번호를 누가 어떻게 받는지 정한다. 위에서부터 먼저 맞는 것이 이긴다.
    public static class PickupRules
    {
        public static PickupKind Decide(Persona p, Persona predecessor, IRoster roster)
        {
            if (p == null) return PickupKind.NoSuchNumber;
            if (p == predecessor) return PickupKind.Predecessor;
            if (p.day > DayRecord.Day || (p.decoy && !roster.OnRoster(p))) return PickupKind.NoAnswer;
            if (p.needsSms && !DayRecord.SmsClicked.Contains(p.id)) return PickupKind.NeedsSms;
            // 알아보고 끊은 사람은 이 번호를 수신 거부해 두었다
            if (DayRecord.Refused.Contains(p.id) && !DayRecord.Reported.Contains(p.id)) return PickupKind.Refused;
            if (p.answers && !DayRecord.Reported.Contains(p.id) && (DayRecord.Paid.Contains(p.id) || DayRecord.Contacted.Contains(p.id))) return PickupKind.Recognized;
            if (!p.answers || DayRecord.Paid.Contains(p.id) || DayRecord.Reported.Contains(p.id)) return PickupKind.NoAnswer;
            return PickupKind.Answers;
        }
    }
}
