namespace Game.Prototype
{
    // 스캠 베이터: 끝까지 송금하지 않고 시간을 끌다가 녹음했다며 끊는다
    public class BaiterRule : ITurnRule
    {
        readonly IRiskMeter risk;

        public BaiterRule(IRiskMeter risk)
        {
            this.risk = risk;
        }

        public void Apply(TurnMoment t)
        {
            var s = t.State;
            var p = s.Persona;
            if (p.baiter)
            {
                if (t.Reply.Action == VictimAction.Comply)
                {
                    t.Reply.Action = VictimAction.Hesitate;
                    if (t.Mock) t.Reply.Text = "아 잠깐만요, 은행 앱이 안 열리네... 한 번만 더 처음부터 말씀해 주실래요?";
                }
                if (s.Turns >= 9 && t.Reply.Action != VictimAction.HangUp)
                {
                    t.Reply.Action = VictimAction.HangUp;
                    t.Reply.Text = "네~ 녹음 잘 됐습니다. 덕분에 영상 하나 나오겠네요. 수고하세요.";
                    t.Extra.report = true;
                    risk.AddRisk(4f, "스캠 베이터에게 녹음됨");
                }
            }
        }
    }
}
