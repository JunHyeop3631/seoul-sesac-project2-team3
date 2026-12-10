namespace Game.Prototype
{
    // 전화를 걸고, 말하고, 끊는 쪽.
    public interface ICallLine : ICallStatus
    {
        // 플레이어가 입력칸에 글을 적는 중인지. 적는 동안에는 침묵으로 치지 않는다
        bool PlayerComposing { get; set; }
        void Dial(string number);
        bool Speak(string line);
        void HangUp();
        // 통화 중에 공문 사진을 보낸다. 상대가 믿으면 true
        bool SendDocument();
        // 게임이 상대를 끊게 한다(납치 시간 초과 등). report 면 신고까지
        void VictimHangUp(string line, bool report);
    }
}
