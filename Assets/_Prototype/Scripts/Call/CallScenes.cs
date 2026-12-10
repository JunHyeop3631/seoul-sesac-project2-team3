using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Prototype
{
    // 통화 중 연출(코루틴 본문): 알아보고 끊기, 통화 대기, 역함정, 말 끝나고 끊기.
    // 돌리는 쪽은 CallController다. Dial과 HangUp의 StopAllCoroutines가 한 번에 끊는다.
    public class CallScenes
    {
        readonly CallSession session;
        readonly VoiceLink voice;
        readonly IScoreboard scores;
        readonly IRiskMeter risk;
        readonly Action<string> end;

        // end: 통화를 끝낸다(끊긴 이유)
        public CallScenes(CallSession session, VoiceLink voice, IScoreboard scores, IRiskMeter risk, Action<string> end)
        {
            this.session = session;
            this.voice = voice;
            this.scores = scores;
            this.risk = risk;
            this.end = end;
        }

        // 판정 없이 상대가 한마디 하는 경우(첫마디 되묻기, 통화 대기). 음성 통화면 목소리로도 낸다.
        public void VictimLine(string text)
        {
            session.Say(false, text);
            voice.SayLine(text);
        }

        // 같은 사람에게 다시 걸었다: 아까 그 목소리를 알아보고 끊는다. 돈을 보낸 사람은 그사이 사기임을 알고 신고한다.
        static readonly string[] RecognizeLines =
        {
            "아까 전화하신 분 맞죠? 목소리 다 기억나요. 다시는 전화하지 마세요.",
            "또 그쪽이에요? 아까 그 얘기면 됐어요. 끊을게요.",
            "방금 그 번호네. 우리 애가 이런 전화 오면 그냥 끊으랬어요.",
        };

        public IEnumerator Recognized(Persona p, Vector2 ringSeconds)
        {
            yield return new WaitForSeconds(Random.Range(ringSeconds.x, ringSeconds.y));
            bool paid = DayRecord.Paid.Contains(p.id);
            session.State = OpeningRules.Recognized(p, OpeningRules.Tier(scores));
            session.HangingUp = true;
            session.SetPhase(CallPhase.InCall);
            CallEvents.RaiseState(session.State.Trust, session.State.Mood);
            yield return new WaitForSeconds(0.6f);
            session.Say(false, paid
                ? "...아까 그분이죠? 은행 갔더니 사기라더라고요. 경찰에 다 말했어요. 이 번호도요."
                : RecognizeLines[Mathf.Abs(p.id.GetHashCode()) % RecognizeLines.Length]);
            yield return new WaitForSeconds(1.6f);
            DayRecord.Refused.Add(p.id);
            if (paid)
            {
                CallEvents.RaiseLine(false, "[돈을 보낸 사람이 목소리를 알아봄. 신고 접수]");
                risk.Report(p);
            }
            else
            {
                CallEvents.RaiseLine(false, "[아까 통화한 목소리를 알아봄. 이제 이 번호는 수신 거부]");
                risk.AddRisk(3f, p.name + "에게 다시 걺");
            }
            Watch.Log($"{p.name}에게 다시 걸었다가 들킴");
            yield return new WaitForSeconds(0.8f);
            end("상대가 알아봄");
        }

        public IEnumerator HangUpAfterSpeech()
        {
            session.HangingUp = true;
            voice.SetListening(false);
            float t = 0f;
            while (voice.OutBusy && t < 15f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.3f);
            end("상대가 끊음");
        }

        // 기획서 6-4 통화 대기: 상대가 "통장 찾아볼게요" 하고 자리를 비우는 동안 플레이어는 조사나 메모를 할 수 있다.
        public IEnumerator Hold(CallState s, Vector2 holdSeconds)
        {
            s.Held = true;
            // 상대 대답(음성)이 끝날 때까지 기다린다
            float t = 0f;
            while ((session.Busy || voice.OutBusy) && t < 15f) { t += Time.deltaTime; yield return null; }
            if (session.State != s || session.Phase != CallPhase.InCall || session.HangingUp) yield break;
            yield return new WaitForSeconds(0.6f);
            VictimLine("아, 잠깐만요. 통장 좀 찾아올게요. 끊지 마세요.");
            s.OnHold = true;
            voice.SetListening(false);
            voice.ClearQueued();
            CallEvents.RaiseHold(true);
            CallEvents.RaiseLine(false, "[상대가 자리를 비움. 그동안 다른 창을 볼 수 있음]");
            yield return new WaitForSeconds(Random.Range(holdSeconds.x, holdSeconds.y));
            if (session.State != s || session.Phase != CallPhase.InCall) yield break;
            s.OnHold = false;
            CallEvents.RaiseHold(false);
            VictimLine("여보세요? 찾았어요. 이제 어떻게 하면 돼요?");
            if (voice.Live) voice.SetListening(true);
        }

        public IEnumerator EndSoon(string reason, float delay)
        {
            session.HangingUp = true;
            yield return new WaitForSeconds(delay);
            end(reason);
        }

        // 역함정 피해자(경찰)에게 송금을 요구함: 위험도 +25(서브 7장)
        public IEnumerator Sting(CallState s)
        {
            session.HangingUp = true;
            voice.SetListening(false);
            float t = 0f;
            while (voice.OutBusy && t < 10f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.8f);
            session.HangingUp = false;
            VictimLine("...방금 하신 말씀 전부 녹음됐습니다. 사이버수사대입니다. 발신 위치 추적 중이니 끊지 마세요.");
            session.HangingUp = true;
            t = 0f;
            while (voice.OutBusy && t < 10f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.6f);
            DayRecord.Reported.Add(s.Persona.id);
            end("역함정");
            risk.AddRisk(25f, "역함정 피해자에게 송금 요구");
        }
    }
}
