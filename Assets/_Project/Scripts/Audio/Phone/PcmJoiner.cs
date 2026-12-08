using System.Collections.Generic;

namespace Game.Audio.Phone
{
    /// <summary>
    /// C5. 16비트 리틀 엔디언 PCM 조각을 이어 붙여 샘플(-1~1)로 바꾼다.
    /// 조각이 홀수 바이트로 끊겨 와도 남은 바이트를 다음 조각 앞에 붙여 샘플이 어긋나지 않게 한다.
    /// </summary>
    public sealed class PcmJoiner
    {
        bool hasLeftover;
        byte leftover;

        /// <summary>조각을 넣고 완성된 샘플을 output 끝에 더한다.</summary>
        public void Push(byte[] chunk, int offset, int count, List<float> output)
        {
            if (chunk == null || count <= 0) return;
            int i = offset;
            int end = offset + count;

            if (hasLeftover)
            {
                output.Add(ToSample(leftover, chunk[i]));
                hasLeftover = false;
                i++;
            }

            for (; i + 1 < end; i += 2)
                output.Add(ToSample(chunk[i], chunk[i + 1]));

            if (i < end)
            {
                leftover = chunk[i];
                hasLeftover = true;
            }
        }

        public void Push(byte[] chunk, List<float> output) => Push(chunk, 0, chunk?.Length ?? 0, output);

        /// <summary>남은 바이트를 버린다(통화 종료, 끼어들기).</summary>
        public void Reset() => hasLeftover = false;

        public bool HasLeftover => hasLeftover;

        static float ToSample(byte lo, byte hi) => (short)(lo | (hi << 8)) / 32768f;
    }
}
