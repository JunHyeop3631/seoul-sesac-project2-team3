using UnityEngine;

namespace Game.Prototype
{
    // 턴 판정 적용: 대화 모듈(가짜든 AI든)이 낸 반응을 게임이 검증해서 통화 상태에 반영한다.
    public class TurnJudge
    {
        readonly IClueBook clues;
        readonly IRiskMeter risk;
        readonly ITransferDesk transfers;
        readonly SchemeTracker schemes;
        readonly TurnRules rules;

        public TurnJudge(IClueBook clues, IRiskMeter risk, ITransferDesk transfers, SchemeTracker schemes, TurnRules rules)
        {
            this.clues = clues;
            this.risk = risk;
            this.transfers = transfers;
            this.schemes = schemes;
            this.rules = rules;
        }

        // maxDelta: 한 턴 증감 상한. live: 음성 통화(AI)인지. speak: 대답을 통화 창에 적을지
        public TurnOutcome Apply(CallSession session, string line, VictimReply r, float maxDelta, bool live, bool speak)
        {
            var s = session.State;
            s.Turns++;
            s.LastPlayerLine = line;

            // 게임이 수치를 검증한다: 찾지 않은 단서와 이번 통화에서 이미 인정한 단서는 빼고, 증감 폭을 자른다.
            float dT = r.TrustDelta;
            if (r.UsedClues != null && r.UsedClues.Length > 0)
            {
                int found = 0;
                foreach (var id in r.UsedClues)
                {
                    // 같은 단서는 한 통화에 한 번만 인정(메인 6-2). Add 가 false 면 이미 인정한 단서다
                    if (clues.Knows(id) && s.UsedClues.Add(id)) found++;
                }
                if (found < r.UsedClues.Length)
                    dT -= r.ClueBonus * (r.UsedClues.Length - found) / r.UsedClues.Length;
            }
            dT = Difficulty.TurnTrust(s.Tier, s.Trust, dT, maxDelta);
            float dM = Mathf.Clamp(r.MoodDelta, -maxDelta, maxDelta);
            schemes.Track(s, line, r, live);
            // 서브 기획 수법 규칙(뉴스, 역할 교대, 딥보이스, 납치 시간 제한, 역함정, 스캠 베이터). 게임이 정하는 몫이라 따로 더한다.
            var extra = rules.Apply(s, line, ref r, !live);
            s.Trust = Mathf.Clamp(s.Trust + dT + extra.trust, 0f, 100f);
            s.Mood = Mathf.Clamp(s.Mood + dM + extra.mood, 0f, 100f);

            if (speak) session.Say(false, r.Text);
            CallEvents.RaiseState(s.Trust, s.Mood);

            if (extra.sting) return TurnOutcome.Sting;
            if (r.Action == VictimAction.HangUp)
            {
                // 신뢰가 바닥인 채로 끊으면 신고한 것으로 본다(서브 7장)
                if (s.Trust < 30f || extra.report) risk.Report(s.Persona);
                return TurnOutcome.VictimHangsUp;
            }

            var kind = LineClassifier.Classify(line, s.Persona);
            // 단계와 상관없이 상대가 송금에 응했으면 그 턴에 4단계로 넘겨 송금까지 인정한다.
            // 판단은 AI가 대화 흐름으로 하고, 게임은 완전히 의심하는 상태(ComplyFloor 미만)만 막는다.
            if (s.Stage < 4 && r.Action == VictimAction.Comply && s.Trust >= StageRules.ComplyFloor)
            {
                if (s.Stage <= 3) CallEvents.RaiseInfo($"{s.Persona.bank} 계좌 보유");
                s.Stage = 4;
                CallEvents.RaiseStage(s.Stage);
            }
            if (s.Stage == 4)
            {
                // 송금은 모듈이 응했다고 하고, 게임 규칙도 통과해야 인정한다.
                bool gate = s.Trust >= StageRules.ComplyFloor;
                if (r.Action == VictimAction.Comply && gate && !string.IsNullOrEmpty(s.PendingCode) && transfers.Pending == null)
                {
                    transfers.Pending = new PendingTransfer { code = s.PendingCode, amount = s.Persona.amount, victim = s.Persona };
                    CallEvents.RaiseTransfer(s.PendingCode, s.Persona.amount);
                }
            }
            else if (StageRules.CanAdvance(s.Stage, s.Trust, s.Mood, kind, s.Tier))
            {
                if (s.Stage == 3) CallEvents.RaiseInfo($"{s.Persona.bank} 계좌 보유");
                s.Stage++;
                CallEvents.RaiseStage(s.Stage);
            }
            return TurnOutcome.Continue;
        }
    }
}
