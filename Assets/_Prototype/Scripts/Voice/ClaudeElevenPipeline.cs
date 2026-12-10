using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Debug = UnityEngine.Debug;

namespace Game.Prototype.Voice
{
    // ------------------------------------------------------------ A: 받아쓰기(ElevenLabs) -> Claude -> ElevenLabs 목소리
    public class ClaudeElevenPipeline : VoicePipeline
    {
        public override string Name => "A";
        Task<byte[]> greetingAudio;
        string greetingText;
        volatile bool muted;   // 끼어들기로 끊긴 뒤 남은 음성 조각은 버린다

        public override void Interrupt()
        {
            muted = true;
            base.Interrupt();
        }

        public ClaudeElevenPipeline(Persona p, IVoiceEvents e, PhoneVoiceOut o) : base(p, e, o) { }

        string Voice => AiSettings.VoiceId(persona.id) ?? "";

        public override Task Connect()
        {
            // 신호가 가는 동안 첫마디 음성을 미리 받아 둔다
            greetingText = string.IsNullOrEmpty(persona.greeting) ? "여보세요?" : persona.greeting;
            greetingAudio = Task.Run(async () =>
            {
                var ms = new System.IO.MemoryStream();
                await Tts(greetingText, (b, n) => ms.Write(b, 0, n));
                return ms.ToArray();
            });
            PrepareFillers();
            return Task.CompletedTask;
        }

        // ---- 반응음: 목소리마다 한 번만 만들어 두고 통화가 바뀌어도 다시 쓴다
        static readonly Dictionary<string, Task<byte[]>> fillerCache = new Dictionary<string, Task<byte[]>>();
        string[] fillers;
        int lastFiller = -1;
        static readonly Random rng = new Random();

        bool FillersOn => AiSettings.Bool("fillerOn", true);

        string FillerKey(string text) =>
            $"{Voice}|{AiSettings.Str("elevenModel", "eleven_flash_v2_5")}|{AiSettings.Num("ttsSpeed", 1.12f)}|{text}";

        void PrepareFillers()
        {
            fillers = Filler.List();
            if (!FillersOn || string.IsNullOrEmpty(Voice)) return;
            lock (fillerCache)
            {
                foreach (var f in fillers)
                {
                    var key = FillerKey(f);
                    if (fillerCache.TryGetValue(key, out var t) && !t.IsFaulted && !t.IsCanceled) continue;
                    var text = f;
                    fillerCache[key] = Task.Run(async () =>
                    {
                        var ms = new System.IO.MemoryStream();
                        await Tts(text, (b, n) => ms.Write(b, 0, n), CancellationToken.None);
                        return ms.ToArray();
                    });
                }
            }
        }

        // 다 만들어진 반응음 가운데 하나를 고른다. 바로 앞 턴과 같은 소리는 피한다.
        bool PickFiller(out string text, out byte[] pcm)
        {
            text = null; pcm = null;
            if (fillers == null || fillers.Length == 0) return false;
            var ready = new List<int>();
            lock (fillerCache)
            {
                for (int i = 0; i < fillers.Length; i++)
                    if (fillerCache.TryGetValue(FillerKey(fillers[i]), out var t) && t.Status == TaskStatus.RanToCompletion && t.Result.Length > 1)
                        ready.Add(i);
            }
            if (ready.Count > 1) ready.Remove(lastFiller);
            if (ready.Count == 0) return false;
            int pick;
            lock (rng) pick = ready[rng.Next(ready.Count)];
            lastFiller = pick;
            text = fillers[pick];
            lock (fillerCache) pcm = fillerCache[FillerKey(text)].Result;
            return true;
        }

        public override void Answer(string greeting)
        {
            Run(async () =>
            {
                var bytes = await greetingAudio;
                new PcmJoiner(output).Push(bytes, bytes.Length);
                Post(e => e.OnVictimSaid(greetingText));
            });
        }

        public override void SayLine(string text)
        {
            muted = false;
            Run(async () =>
            {
                var joiner = new PcmJoiner(output);
                await Tts(text, (b, n) => { if (!muted) joiner.Push(b, n); });
            });
        }

        public override void PlayerAudio(float[] samples, int rate, TurnContext ctx)
        {
            double t0 = Now;
            muted = false;
            Run(async () =>
            {
                var wav = MicVad.ToWav(MicVad.Resample(samples, rate, 16000), 16000);
                var line = NameFix.Apply(await Stt(wav), persona);
                double tStt = Now - t0;
                if (string.IsNullOrWhiteSpace(line)) { Post(e => e.OnPlayerHeard("")); return; }
                Post(e => e.OnPlayerHeard(line));
                await Turn(line, ctx, t0, tStt);
            });
        }

        public override void PlayerText(string line, TurnContext ctx)
        {
            double t0 = Now;
            muted = false;
            Run(() => Turn(line, ctx, t0, 0));
        }

        async Task<string> Stt(byte[] wav)
        {
            using (var req = new HttpRequestMessage(HttpMethod.Post, "https://api.elevenlabs.io/v1/speech-to-text"))
            {
                req.Headers.Add("xi-api-key", AiSettings.Key("ELEVENLABS_API_KEY"));
                var form = new MultipartFormDataContent
                {
                    { new StringContent(AiSettings.Str("sttModel", "scribe_v2")), "model_id" },
                    { new StringContent("kor"), "language_code" },
                    { new StringContent("false"), "tag_audio_events" },
                };
                var file = new ByteArrayContent(wav);
                file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/wav");
                form.Add(file, "file", "say.wav");
                req.Content = form;
                using (var res = await Http.Client.SendAsync(req, cts.Token))
                {
                    var body = await res.Content.ReadAsStringAsync();
                    if (!res.IsSuccessStatusCode) throw new Exception("받아쓰기 " + (int)res.StatusCode + " " + Http.Short(body));
                    return (MiniJson.S(MiniJson.Parse(body), "text") ?? "").Trim();
                }
            }
        }

        Task Tts(string text, Action<byte[], int> onChunk) => Tts(text, onChunk, cts.Token);

        Task Tts(string text, Action<byte[], int> onChunk, CancellationToken ct)
        {
            var url = $"https://api.elevenlabs.io/v1/text-to-speech/{Voice}/stream?output_format=pcm_24000";
            var model = AiSettings.Str("elevenModel", "eleven_flash_v2_5");
            var body = MiniJson.O("text", text, "model_id", model,
                "voice_settings", MiniJson.O("speed", (double)AiSettings.Num("ttsSpeed", 1.12f)));
            if (model != "eleven_v3") body["language_code"] = "ko";
            return Http.StreamBytes(url, MiniJson.Write(body), r => r.Headers.Add("xi-api-key", AiSettings.Key("ELEVENLABS_API_KEY")), onChunk, ct);
        }

        async Task Turn(string line, TurnContext ctx, double t0, double tStt)
        {
            var system = VoicePrompt.System(persona) + "\n\n[출력 형식]\n매 턴 JSON 하나로 답한다. say는 네가 소리 내어 하는 말 그대로이고 괄호, 지문, 행동 묘사를 넣지 않는다. " + Claude.FieldNote;
            var user = VoicePrompt.Transcript(ctx) + "\n" + VoicePrompt.Memo(ctx) + "\n상대방: " + line;
            var body = Claude.Body(AiSettings.Str("claudeModel", "claude-sonnet-5-5"), system, user, Claude.Schema(true),
                AiSettings.Str("claudeEffort", "low"), true, AiSettings.Bool("claudeNoThinking", false));

            var text = new StringBuilder();
            string say = null;
            Task speak = null;
            bool refused = false;
            double tSay = 0, tAudio = 0, tFill = 0;
            var joiner = new PcmJoiner(output);

            // 반응음: 정해진 시간 안에 대사가 오지 않으면 짧은 소리를 먼저 낸다.
            // 대사가 먼저 왔으면 내지 않고, 낸 뒤에 온 대사는 앞머리의 겹치는 소리를 지운다. 둘 다 gate 안에서 정한다.
            var gate = new object();
            bool sayKnown = false;
            string filler = null;
            if (FillersOn)
            {
                Run(async () =>
                {
                    double wait = AiSettings.Num("fillerDelay", 0.6f) - (Now - t0);
                    if (wait > 0) await Task.Delay((int)(wait * 1000), cts.Token);
                    lock (gate)
                    {
                        if (sayKnown || muted || cts.IsCancellationRequested) return;
                        if (!PickFiller(out var f, out var pcm)) return;
                        filler = f;
                        tFill = Now - t0;
                        output.Enqueue(pcm, 0, pcm.Length - (pcm.Length % 2));
                    }
                    var lat = (float)tFill;
                    Post(e => e.OnLatency(lat));
                });
            }

            await Http.StreamSse("https://api.anthropic.com/v1/messages", MiniJson.Write(body), Claude.Headers, data =>
            {
                var ev = MiniJson.Obj(data);
                var type = MiniJson.S(ev, "type");
                if (type == "content_block_delta" && MiniJson.S(ev, "delta", "type") == "text_delta")
                {
                    text.Append(MiniJson.S(ev, "delta", "text"));
                    if (say == null && TryReadSay(text.ToString(), out var s))
                    {
                        // 대사가 끝나는 즉시 목소리를 만들기 시작한다 (나머지 수치는 그동안 마저 받음)
                        say = s;
                        tSay = Now - t0;
                        string spoken, shown;
                        lock (gate)
                        {
                            sayKnown = true;
                            spoken = filler == null ? s : Filler.StripLeading(s, filler);
                            shown = filler == null ? s : (spoken.Length == 0 ? filler : filler + " " + spoken);
                        }
                        Post(e => e.OnVictimSaid(shown));
                        if (spoken.Length > 0)
                        {
                            speak = Tts(spoken, (b, n) =>
                            {
                                if (tAudio == 0)
                                {
                                    tAudio = Now - t0;
                                    if (tFill == 0) { var lat = (float)tAudio; Post(e => e.OnLatency(lat)); }
                                }
                                if (!muted) joiner.Push(b, n);
                            });
                        }
                    }
                }
                else if (type == "message_delta" && MiniJson.S(ev, "delta", "stop_reason") == "refusal") refused = true;
                else if (type == "error") throw new Exception("Claude " + MiniJson.S(ev, "error", "message"));
            }, cts.Token);

            if (refused || say == null)
            {
                var r = new VictimReply { Text = say ?? "", Action = VictimAction.HangUp };
                Post(e => e.OnVerdict(line, r));
                return;
            }
            var reply = Claude.ToReply(MiniJson.Obj(text.ToString()), say, persona);
            Post(e => e.OnVerdict(line, reply));
            if (speak != null) await speak;
            Debug.Log(filler == null
                ? $"[Voice A] 받아쓰기 {tStt:0.00}s, 대사 완성 {tSay:0.00}s, 첫 소리 {tAudio:0.00}s"
                : $"[Voice A] 받아쓰기 {tStt:0.00}s, 반응음 '{filler}' {tFill:0.00}s, 대사 완성 {tSay:0.00}s, 대사 소리 {tAudio:0.00}s");
        }

        // 스트리밍 중인 JSON 에서 "say" 문자열이 다 나왔으면 꺼낸다
        static bool TryReadSay(string json, out string say)
        {
            say = null;
            int k = json.IndexOf("\"say\"", StringComparison.Ordinal);
            if (k < 0) return false;
            int q = json.IndexOf('"', json.IndexOf(':', k + 5) + 1);
            if (q < 0) return false;
            for (int i = q + 1; i < json.Length; i++)
            {
                if (json[i] == '\\') { i++; continue; }
                if (json[i] == '"')
                {
                    say = MiniJson.Parse(json.Substring(q, i - q + 1)) as string;
                    return say != null;
                }
            }
            return false;
        }
    }
}
