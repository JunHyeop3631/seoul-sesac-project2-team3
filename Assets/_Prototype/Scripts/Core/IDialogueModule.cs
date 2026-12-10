using System;
using System.Collections;

namespace Game.Prototype
{
    // 기획서 10장 계약 2: 대화 모듈 인터페이스.
    // 가짜 모드(MockDialogue)와 실제 AI 모드가 같은 인터페이스를 쓴다. AI 연결은 맨 마지막 단계.
    public interface IDialogueModule
    {
        string Name { get; }
        string Greeting(CallState state);
        IEnumerator Respond(CallState state, string playerLine, Action<VictimReply> done);
    }
}
