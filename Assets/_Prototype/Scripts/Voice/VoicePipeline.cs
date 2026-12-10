using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Debug = UnityEngine.Debug;

namespace Game.Prototype.Voice
{
    // ------------------------------------------------------------ 공통 바탕
    public abstract class VoicePipeline
    {
        protected readonly Persona persona;
        protected readonly IVoiceEvents events;
        protected readonly PhoneVoiceOut output;
        protected readonly CancellationTokenSource cts = new CancellationTokenSource();
        protected readonly Dictionary<string, object> pc;
        protected readonly Stopwatch clock = Stopwatch.StartNew();

        protected VoicePipeline(Persona p, IVoiceEvents e, PhoneVoiceOut o)
        {
            persona = p; events = e; output = o;
            pc = AiSettings.PersonaConfig(p.id);
        }

        public static VoicePipeline Create(VoiceMode m, Persona p, IVoiceEvents e, PhoneVoiceOut o)
        {
            switch (m)
            {
                case VoiceMode.A: return new ClaudeElevenPipeline(p, e, o);
            }
            return null;
        }

        public abstract string Name { get; }
        public virtual Task Connect() => Task.CompletedTask;     // 신호가 가는 동안 미리 연결
        public abstract void Answer(string greeting);             // 전화를 받아 첫마디
        public abstract void PlayerAudio(float[] samples, int rate, TurnContext ctx);
        public abstract void PlayerText(string line, TurnContext ctx);
        public virtual void SayLine(string text) { }                 // 판정 없이 정해진 한마디를 목소리로 냄(첫마디 되묻기, 통화 대기)
        public virtual void Interrupt() => output.Clear();
        public virtual void Close() => cts.Cancel();

        protected double Now => clock.Elapsed.TotalSeconds;

        protected void Post(Action<IVoiceEvents> a)
        {
            var e = events;
            MainThread.Post(() => a(e));
        }

        protected void Fail(Exception ex)
        {
            if (cts.IsCancellationRequested) return;
            Debug.LogWarning($"[Voice {Name}] {ex}");
            var msg = ex.Message;
            Post(e => e.OnVoiceError(msg));
        }

        protected void Run(Func<Task> work)
        {
            Task.Run(async () =>
            {
                try { await work(); }
                catch (Exception ex) { Fail(ex); }
            });
        }

        protected static async Task<T> WithTimeout<T>(Task<T> t, int ms, T fallback)
        {
            var done = await Task.WhenAny(t, Task.Delay(ms));
            return done == t ? t.Result : fallback;
        }
    }
}
