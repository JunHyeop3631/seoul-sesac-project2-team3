using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Game.Prototype.Voice
{
    // 백그라운드 스레드에서 받은 결과를 게임(메인 스레드)으로 넘긴다.
    public class MainThread : MonoBehaviour
    {
        static readonly ConcurrentQueue<Action> queue = new ConcurrentQueue<Action>();
        static MainThread inst;

        public static void Ensure()
        {
            if (inst != null) return;
            var go = new GameObject("VoiceMainThread");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<MainThread>();
        }

        public static void Post(Action a) => queue.Enqueue(a);

        void Update()
        {
            while (queue.TryDequeue(out var a))
            {
                try { a(); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }
    }

    public static class Http
    {
        public static readonly HttpClient Client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

        public static async Task<string> PostJson(string url, string json, Action<HttpRequestMessage> headers, CancellationToken ct)
        {
            using (var req = new HttpRequestMessage(HttpMethod.Post, url))
            {
                headers?.Invoke(req);
                req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                using (var res = await Client.SendAsync(req, ct))
                {
                    var body = await res.Content.ReadAsStringAsync();
                    if (!res.IsSuccessStatusCode) throw new Exception($"{(int)res.StatusCode} {Short(body)}");
                    return body;
                }
            }
        }

        // 서버 전송 이벤트(SSE)의 data: 줄을 하나씩 넘겨준다
        public static async Task StreamSse(string url, string json, Action<HttpRequestMessage> headers, Action<string> onData, CancellationToken ct)
        {
            using (var req = new HttpRequestMessage(HttpMethod.Post, url))
            {
                headers?.Invoke(req);
                req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                using (var res = await Client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct))
                {
                    if (!res.IsSuccessStatusCode) throw new Exception($"{(int)res.StatusCode} {Short(await res.Content.ReadAsStringAsync())}");
                    using (var s = await res.Content.ReadAsStreamAsync())
                    using (var r = new StreamReader(s, Encoding.UTF8))
                    {
                        string line;
                        while ((line = await r.ReadLineAsync()) != null)
                        {
                            ct.ThrowIfCancellationRequested();
                            if (line.StartsWith("data:")) onData(line.Substring(5).Trim());
                        }
                    }
                }
            }
        }

        // 응답 본문을 받는 대로 조각조각 넘겨준다 (음성 스트리밍)
        public static async Task StreamBytes(string url, string json, Action<HttpRequestMessage> headers, Action<byte[], int> onChunk, CancellationToken ct)
        {
            using (var req = new HttpRequestMessage(HttpMethod.Post, url))
            {
                headers?.Invoke(req);
                req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                using (var res = await Client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct))
                {
                    if (!res.IsSuccessStatusCode) throw new Exception($"{(int)res.StatusCode} {Short(await res.Content.ReadAsStringAsync())}");
                    using (var s = await res.Content.ReadAsStreamAsync())
                    {
                        var buf = new byte[8192];
                        int n;
                        while ((n = await s.ReadAsync(buf, 0, buf.Length, ct)) > 0) onChunk(buf, n);
                    }
                }
            }
        }

        public static string Short(string s) => s == null ? "" : (s.Length > 240 ? s.Substring(0, 240) : s);
    }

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
