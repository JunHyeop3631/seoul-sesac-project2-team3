using System.Collections.Generic;

namespace Game.Prototype.Voice
{
    // 한 턴을 시작할 때 게임이 넘겨주는 상황. 메인 스레드에서 만든 사본이라 백그라운드에서 읽어도 안전하다.
    public class TurnContext
    {
        public Persona Persona;
        public float Trust, Mood;
        public int Stage;
        public string Code;
        public int Tier;
        public float TransferGate;
        public string Scheme;   // 게임이 지금까지 판정한 수법
        public string Notes;    // 이번 턴 상황 메모(뉴스, 딥보이스, 공문, 역할 교대 등. 서브 2장)
        public List<(bool player, string text)> Log = new List<(bool, string)>();
        public List<string> UsedClues = new List<string>();   // 이번 통화에서 이미 인정한 단서 id(한 통화에 한 번만 인정)
    }
}
