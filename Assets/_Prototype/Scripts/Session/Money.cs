namespace Game.Prototype
{
    // 금액 표기: 억, 만 단위로 끊어 적는다.
    public static class Money
    {
        public static string Won(long v)
        {
            if (v <= 0) return "0원";
            long eok = v / 100_000_000;
            long man = (v % 100_000_000) / 10_000;
            if (eok > 0 && man > 0) return $"{eok}억 {man:N0}만 원";
            if (eok > 0) return $"{eok}억 원";
            if (man > 0) return $"{man:N0}만 원";
            return $"{v:N0}원";
        }
    }
}
