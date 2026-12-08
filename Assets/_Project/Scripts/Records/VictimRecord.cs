namespace Game.Records
{
    /// <summary>후일담용 피해자 기록 한 건(A15에서 남기고 A17에서 보여 준다).</summary>
    public sealed class VictimRecord
    {
        public VictimRecord(string name, long amount, int day, string afterword)
        {
            Name = name ?? "";
            Amount = amount;
            Day = day;
            Afterword = afterword ?? "";
        }

        public string Name { get; }
        public long Amount { get; }
        public int Day { get; }

        /// <summary>데이터의 후일담 문장. 없으면 빈 글자.</summary>
        public string Afterword { get; }

        /// <summary>지급정지로 일부 돌려받았는지.</summary>
        public bool PartlyRecovered { get; set; }
    }
}
