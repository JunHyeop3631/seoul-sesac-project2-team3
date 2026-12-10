namespace Game.Prototype.Voice
{
    // 16비트 PCM 조각이 홀수 바이트로 끊겨 와도 샘플이 어긋나지 않게 이어 준다
    public class PcmJoiner
    {
        readonly PhoneVoiceOut output;
        int leftover = -1;
        public PcmJoiner(PhoneVoiceOut o) { output = o; }

        public void Push(byte[] b, int n)
        {
            if (n <= 0) return;
            int start = 0;
            if (leftover >= 0)
            {
                output.Enqueue(new[] { (byte)leftover, b[0] }, 0, 2);
                leftover = -1;
                start = 1;
            }
            int len = n - start;
            if (len % 2 == 1) { leftover = b[n - 1]; len--; }
            if (len > 0) output.Enqueue(b, start, len);
        }
    }
}
