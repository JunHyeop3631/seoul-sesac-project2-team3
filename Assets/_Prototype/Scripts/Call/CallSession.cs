namespace Game.Prototype
{
    // 통화 한 통의 공유 상태. 통화를 이루는 조각들이 같은 것을 본다.
    public class CallSession
    {
        public CallPhase Phase { get; private set; }
        public CallState State;
        public bool Busy;          // 상대가 말하는 중
        public bool HangingUp;     // 끊는 중이라 더 말을 받지 않음
        public float Seconds;

        public void SetPhase(CallPhase p)
        {
            Phase = p;
            CallEvents.RaisePhase(p);
        }

        public void Say(bool player, string text)
        {
            State?.Log.Add((player, text));
            CallEvents.RaiseLine(player, text);
        }
    }
}
