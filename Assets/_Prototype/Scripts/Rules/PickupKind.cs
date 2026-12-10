namespace Game.Prototype
{
    // 건 번호를 누가 어떻게 받는지.
    public enum PickupKind
    {
        NoSuchNumber,   // 없는 번호
        Predecessor,    // 전임자 번호(서브 5장): 아무도 받지 않는다
        NoAnswer,       // 받지 않음
        NeedsSms,       // 문자 링크를 누른 사람에게만 걸어야 함
        Refused,        // 이 번호를 수신 거부해 둠
        Recognized,     // 받아서 목소리를 알아보고 끊음
        Answers,        // 받음
    }
}
