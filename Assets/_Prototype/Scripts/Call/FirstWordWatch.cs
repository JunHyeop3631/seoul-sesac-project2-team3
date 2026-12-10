namespace Game.Prototype
{
    // 기획서 6-4 첫마디 판정: 상대가 "여보세요?" 한 뒤 아무 말이 없으면 되묻고, 그래도 없으면 끊는다.
    public class FirstWordWatch
    {
        public const string NudgeLine = "여보세요? 말씀하세요.";
        public const string GiveUpLine = "...뭐야, 장난전화야?";

        float silent;
        bool nudged;

        public void Reset()
        {
            silent = 0f;
            nudged = false;
        }

        // composing: 플레이어가 입력칸에 글을 적는 중. 적는 동안은 침묵으로 치지 않는다
        public FirstWordAction Tick(CallSession session, VoiceLink voice, bool composing, float dt, float nudgeSeconds, float silentHangSeconds)
        {
            var s = session.State;
            if (s == null || s.PlayerSpoke || session.HangingUp || s.OnHold) return FirstWordAction.None;
            bool waitingForMe = !session.Busy && !voice.OutBusy && !voice.MicSpeaking && !composing;
            if (!waitingForMe) return FirstWordAction.None;
            silent += dt;
            if (!nudged && silent >= nudgeSeconds)
            {
                nudged = true;
                return FirstWordAction.Nudge;
            }
            if (silent >= silentHangSeconds) return FirstWordAction.GiveUp;
            return FirstWordAction.None;
        }
    }
}
