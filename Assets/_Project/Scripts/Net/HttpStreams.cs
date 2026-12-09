using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Game.Net
{
    /// <summary>SSE 이벤트 하나.</summary>
    public readonly struct SseEvent
    {
        public SseEvent(string name, string data)
        {
            Name = name ?? "";
            Data = data ?? "";
        }

        /// <summary>`event:` 줄의 값. 없으면 빈 글자다.</summary>
        public string Name { get; }

        /// <summary>`data:` 줄의 값. 여러 줄이면 줄바꿈으로 이어진다.</summary>
        public string Data { get; }
    }

    /// <summary>
    /// 바이트 조각을 받아 SSE 이벤트로 끊어 준다. 조각이 줄이나 글자 가운데에서 끊겨 와도 된다.
    /// </summary>
    public sealed class SseParser
    {
        readonly Decoder decoder = Encoding.UTF8.GetDecoder();
        readonly StringBuilder line = new StringBuilder();
        readonly StringBuilder data = new StringBuilder();
        char[] chars = new char[1024];
        string eventName = "";
        bool hasData;
        bool afterCarriageReturn;

        public void Push(byte[] bytes, int offset, int count, Action<SseEvent> emit)
        {
            if (emit == null) throw new ArgumentNullException(nameof(emit));
            if (bytes == null || count <= 0) return;

            int needed = decoder.GetCharCount(bytes, offset, count);
            if (chars.Length < needed) chars = new char[needed];
            int length = decoder.GetChars(bytes, offset, count, chars, 0);

            for (int i = 0; i < length; i++)
            {
                char c = chars[i];
                if (c == '\r')
                {
                    EndLine(emit);
                    afterCarriageReturn = true;
                    continue;
                }
                if (c == '\n')
                {
                    if (!afterCarriageReturn) EndLine(emit);
                    afterCarriageReturn = false;
                    continue;
                }
                afterCarriageReturn = false;
                line.Append(c);
            }
        }

        void EndLine(Action<SseEvent> emit)
        {
            if (line.Length == 0)
            {
                if (hasData) emit(new SseEvent(eventName, data.ToString()));
                eventName = "";
                data.Clear();
                hasData = false;
                return;
            }

            string text = line.ToString();
            line.Clear();
            if (text[0] == ':') return;

            int colon = text.IndexOf(':');
            string field = colon < 0 ? text : text.Substring(0, colon);
            string value = colon < 0 ? "" : text.Substring(colon + 1);
            if (value.Length > 0 && value[0] == ' ') value = value.Substring(1);

            if (field == "event")
            {
                eventName = value;
            }
            else if (field == "data")
            {
                if (hasData) data.Append('\n');
                data.Append(value);
                hasData = true;
            }
        }
    }

    /// <summary>스트리밍 응답을 받는 대로 넘긴다. <see cref="BackgroundRunner.RunStream{TChunk}"/>의 work로 쓴다.</summary>
    public static class HttpStreams
    {
        const int ErrorBodyLimit = 300;

        /// <summary>응답 본문을 바이트 조각으로 넘긴다.</summary>
        public static async Task ReadBytes(HttpClient client, HttpRequestMessage request, Action<byte[]> emit,
            CancellationToken token, int bufferSize = 8192)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (emit == null) throw new ArgumentNullException(nameof(emit));

            using (HttpResponseMessage response = await client
                       .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false))
            {
                if (!response.IsSuccessStatusCode)
                {
                    string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (body.Length > ErrorBodyLimit) body = body.Substring(0, ErrorBodyLimit);
                    throw new HttpRequestException("HTTP " + (int)response.StatusCode + ": " + body);
                }

                using (var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                {
                    var buffer = new byte[bufferSize];
                    while (true)
                    {
                        int read = await stream.ReadAsync(buffer, 0, buffer.Length, token).ConfigureAwait(false);
                        if (read <= 0) break;

                        var chunk = new byte[read];
                        Buffer.BlockCopy(buffer, 0, chunk, 0, read);
                        emit(chunk);
                    }
                }
            }
        }

        /// <summary>SSE 응답을 이벤트 단위로 넘긴다.</summary>
        public static Task ReadSse(HttpClient client, HttpRequestMessage request, Action<SseEvent> emit,
            CancellationToken token)
        {
            if (emit == null) throw new ArgumentNullException(nameof(emit));

            var parser = new SseParser();
            return ReadBytes(client, request, chunk => parser.Push(chunk, 0, chunk.Length, emit), token);
        }
    }
}
