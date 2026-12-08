namespace Game.Records
{
    /// <summary>A8 "화면 밖" 묶음.</summary>
    public sealed class ScreenFlags
    {
        /// <summary>타이틀을 지났는지. 초기화에서 빠진다(타이틀과 엔딩이 직접 고친다).</summary>
        public bool TitlePassed { get; set; }

        /// <summary>오프닝을 봤는지. 초기화에서 빠진다(타이틀과 엔딩이 직접 고친다).</summary>
        public bool OpeningSeen { get; set; }

        /// <summary>자리 옮김.</summary>
        public bool SeatMoved { get; set; }

        /// <summary>자리 옮김만 되돌린다.</summary>
        public void ResetExceptFrontEnd()
        {
            SeatMoved = false;
        }
    }
}
