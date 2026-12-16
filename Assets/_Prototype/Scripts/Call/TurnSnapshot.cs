using Game.Prototype.Voice;
using UnityEngine;

namespace Game.Prototype
{
    // AI에 넘길 이번 턴 상황. 메인 스레드에서 만든 사본이다.
    public class TurnSnapshot
    {
        readonly TurnNotes notes;

        public TurnSnapshot(TurnNotes notes)
        {
            this.notes = notes;
        }

        public TurnContext Take(CallState s)
        {
            EnsureCode(s);
            VoiceSlipRule.Prepare(s);
            var c = new TurnContext { Persona = s.Persona, Trust = s.Trust, Mood = s.Mood, Stage = s.Stage, Code = s.PendingCode, Tier = s.Tier, TransferGate = StageRules.Transfer(s.Tier), Scheme = s.Scheme };
            c.Log.AddRange(s.Log);
            c.UsedClues.AddRange(s.UsedClues);
            c.Notes = notes.Notes(s);
            s.DocJustSent = false;
            return c;
        }

        // 송금 유도 단계면 승인번호를 미리 만들어 둔다. 송금에 응하면 상대가 이 번호를 불러 준다
        public static void EnsureCode(CallState s)
        {
            if (s.Stage == 4 && string.IsNullOrEmpty(s.PendingCode))
                s.PendingCode = Random.Range(1000, 10000).ToString();
        }
    }
}
