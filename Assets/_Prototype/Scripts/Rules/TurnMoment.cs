using System.Text;

namespace Game.Prototype
{
    // 수법 규칙이 보는 이번 턴: 통화 상태, 플레이어 말, 대화 모듈이 낸 반응.
    // 규칙은 Extra에 증감을 더하고, 필요하면 Reply를 고친다.
    public class TurnMoment
    {
        public CallState State;
        public string Line;
        public LineKind Kind;
        public bool Mock;          // 가짜 모드. 이때만 대답 글 앞에 말을 덧붙인다
        public VictimReply Reply;
        public TurnExtra Extra;
        public readonly StringBuilder Said = new StringBuilder();
    }
}
