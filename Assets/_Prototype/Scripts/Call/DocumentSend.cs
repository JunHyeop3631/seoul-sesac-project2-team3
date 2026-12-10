using UnityEngine;

namespace Game.Prototype
{
    // 공문 생성기(서브 4장, 4일차): 통화 중 상대 휴대폰으로 가짜 공문을 보낸다. 한 통화에 한 번.
    public static class DocumentSend
    {
        // live: 음성 통화(AI)인지. 이번 통화에서 이미 보냈거나 통화 중이 아니면 false
        public static bool Send(CallSession session, bool live)
        {
            var s = session.State;
            if (session.Phase != CallPhase.InCall || s == null || s.DocSent) return false;
            s.DocSent = true;
            s.DocJustSent = true;
            bool fits = s.Stage >= 2 && (s.Scheme == SchemeRules.Prosecutor || s.Scheme == SchemeRules.Card || s.Scheme == SchemeRules.Refund);
            float d = fits ? 10f : -3f;
            s.Trust = Mathf.Clamp(s.Trust + d, 0f, 100f);
            CallEvents.RaiseLine(false, fits ? "[공문을 상대 휴대폰으로 보냄. 신뢰 +10]" : "[공문을 보냈지만 지금 하는 얘기와 맞지 않음]");
            CallEvents.RaiseState(s.Trust, s.Mood);
            if (!live)
                session.Say(false, fits ? "어머, 문자로 뭐가 왔네요... 진짜 사건 번호가 있네." : "이게 뭐예요? 갑자기 무슨 서류를 보내요?");
            return true;
        }
    }
}
