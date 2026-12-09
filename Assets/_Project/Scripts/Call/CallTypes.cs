using System;

namespace Game.Call
{
    // 통화 상태(B2)와 통화 이벤트 계약(B12)이 함께 쓰는 값의 종류다. 동작은 없다.

    /// <summary>판정된 수법. 판정 전에는 None이다.</summary>
    public enum Scheme { None, Prosecutor, Loan, Card, Family, Kidnap, Refund, Other }

    /// <summary>수법 값과 데이터·AI가 쓰는 글자("prosecutor" 등)를 서로 바꾼다.</summary>
    public static class SchemeIds
    {
        public static string Of(Scheme scheme)
        {
            switch (scheme)
            {
                case Scheme.Prosecutor: return "prosecutor";
                case Scheme.Loan: return "loan";
                case Scheme.Card: return "card";
                case Scheme.Family: return "family";
                case Scheme.Kidnap: return "kidnap";
                case Scheme.Refund: return "refund";
                case Scheme.Other: return "other";
                default: return "";
            }
        }

        /// <summary>모르는 글자는 None으로 돌려준다.</summary>
        public static Scheme Parse(string id)
        {
            switch ((id ?? "").Trim().ToLowerInvariant())
            {
                case "prosecutor": return Scheme.Prosecutor;
                case "loan": return Scheme.Loan;
                case "card": return Scheme.Card;
                case "family": return Scheme.Family;
                case "kidnap": return Scheme.Kidnap;
                case "refund": return Scheme.Refund;
                case "other": return Scheme.Other;
                default: return Scheme.None;
            }
        }
    }

    public enum Difficulty { Easy, Normal, Hard }

    /// <summary>통화 단계. Idle은 값으로만 있고 알림으로 나가지 않는다.</summary>
    public enum CallPhase { Idle, Ringing, Talking, Ended }

    /// <summary>말한 쪽. 시스템 안내는 글자 모양이 아니라 이 값으로 구분한다.</summary>
    public enum Speaker { Player, Victim, System }

    /// <summary>대사 한 줄.</summary>
    public readonly struct CallLine
    {
        public CallLine(Speaker speaker, string text)
        {
            Speaker = speaker;
            Text = text ?? "";
        }

        public Speaker Speaker { get; }
        public string Text { get; }

        public bool IsPlayer => Speaker == Speaker.Player;
        public bool IsSystem => Speaker == Speaker.System;

        /// <summary>화면과 로그에 적는 모양. 시스템 안내는 "[...]"로 감싼다.</summary>
        public string Display => IsSystem ? "[" + Text + "]" : Text;
    }

    /// <summary>통화가 끝난 이유. 문구를 고쳐도 동작이 깨지지 않게 종류로 둔다.</summary>
    public enum HangUpReason
    {
        NoSuchNumber,
        NoAnswer,
        PlayerHungUp,
        VictimHungUp,
        Refused,
        Recognized,
        Sting,
        Blackout,
    }

    /// <summary>끊긴 이유를 화면과 로그에 적는 글자로 바꾼다.</summary>
    public static class HangUpText
    {
        public static string For(HangUpReason reason)
        {
            switch (reason)
            {
                case HangUpReason.NoSuchNumber: return "없는 번호";
                case HangUpReason.NoAnswer: return "받지 않음";
                case HangUpReason.PlayerHungUp: return "내가 끊음";
                case HangUpReason.VictimHungUp: return "상대가 끊음";
                case HangUpReason.Refused: return "수신 거부";
                case HangUpReason.Recognized: return "상대가 알아봄";
                case HangUpReason.Sting: return "역함정";
                case HangUpReason.Blackout: return "정전으로 끊김";
                default: throw new ArgumentOutOfRangeException(nameof(reason));
            }
        }
    }
}
