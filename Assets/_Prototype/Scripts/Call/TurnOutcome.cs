namespace Game.Prototype
{
    // 턴 판정 뒤에 통화가 어디로 가는지. 연출(코루틴)은 CallController가 돌린다.
    public enum TurnOutcome
    {
        Continue,
        Sting,           // 역함정에 걸림
        VictimHangsUp,   // 상대가 끊음
        Hold,            // 상대가 통장을 찾으러 자리를 비움
    }
}
