using System;
using System.Threading.Tasks;
using Game.Prototype.Voice;
using UnityEngine;

namespace Game.Prototype
{
    // 음성 연결: AI 파이프, 마이크, 수화기 스피커, 상대가 말하는 동안 밀린 내 목소리.
    // 가짜 모드면 파이프가 없다(Live == false).
    public class VoiceLink
    {
        CallSession session;
        Func<TurnContext> snapshot;
        VoicePipelineTable pipelines;
        VoicePipeline pipe;
        MicVad mic;
        PhoneVoiceOut voiceOut;
        (float[] samples, int rate)? queuedAudio;

        public bool Live => pipe != null;
        public float MicLevel => mic != null ? mic.Level : 0f;
        public PhoneVoiceOut Out => voiceOut;
        public MicVad Mic => mic;
        public bool OutBusy => voiceOut != null && voiceOut.Busy;
        public bool MicSpeaking => mic != null && mic.Speaking;
        // 통화 중이라 마이크를 쓰고 있는지 (설정 창이 마음대로 끄면 안 됨)
        public bool InUse => pipe != null && session.Phase == CallPhase.InCall;

        public string Status
        {
            get
            {
                if (pipe == null || session.Phase != CallPhase.InCall) return null;
                if (mic != null && mic.Speaking) return "듣는 중";
                if (voiceOut != null && voiceOut.Busy) return "상대가 말하는 중";
                if (session.Busy) return "상대가 생각하는 중";
                return mic != null && mic.Error != null ? mic.Error : "말씀하세요";
            }
        }

        // snapshot: 내 말이 끝났을 때 AI에 넘길 턴 상황을 만든다
        public void Build(Transform parent, CallSession session, Func<TurnContext> snapshot, VoicePipelineTable pipelines)
        {
            this.session = session;
            this.snapshot = snapshot;
            this.pipelines = pipelines;
            var go = new GameObject("PhoneVoice");
            go.transform.SetParent(parent, false);
            go.AddComponent<AudioSource>();
            voiceOut = go.AddComponent<PhoneVoiceOut>();
            mic = go.AddComponent<MicVad>();
            mic.OutputBusy = () => voiceOut.Busy;
            mic.SpeechStarted += OnMicStart;
            mic.SpeechEnded += OnMicEnd;
        }

        // 신호가 가는 동안 AI 쪽 연결을 미리 열어 둔다. 가짜 모드거나 키가 없으면 null
        public Task Open(VoiceMode mode, Persona p, IVoiceEvents events)
        {
            if (mode == VoiceMode.Mock) return null;
            if (!AiSettings.HasKeys(mode))
            {
                CallEvents.RaiseLine(false, $"[AI 키 없음({AiSettings.MissingKeys(mode)}). {AiSettings.KeysHint} 파일을 만들면 AI 통화가 됨. 지금은 가짜 모드로 받음]");
                return null;
            }
            pipe = pipelines.Create(mode, p, events, voiceOut);
            return pipe.Connect();
        }

        // 신호가 끝날 때까지 연결이 안 됐으면 가짜 모드로 받는다
        public void DropIfFailed(Task connect, VoiceMode mode)
        {
            if (connect != null && (!connect.IsCompleted || connect.IsFaulted))
            {
                var why = connect.IsFaulted ? connect.Exception.GetBaseException().Message : "시간 초과";
                Debug.LogWarning($"[Voice] 연결 실패: {why}");
                CallEvents.RaiseLine(false, $"[{AiSettings.ModeLabel(mode)} 연결 실패, 가짜 모드로 받음: {why}]");
                Close();
            }
        }

        // 전화를 받아 첫마디를 목소리로 내고 마이크를 연다
        public void Answer(string greeting, bool micEnabled)
        {
            voiceOut.LineOpen = true;
            pipe.Answer(greeting);
            mic.AllowBargeIn = AiSettings.Bool("bargeIn", true);
            mic.Listening = true;
            if (micEnabled && !mic.Begin()) CallEvents.RaiseLine(false, $"[{mic.Error}. 글자로 말할 수 있음]");
        }

        // 판정 없이 정해진 한마디를 목소리로 낸다
        public void SayLine(string text)
        {
            if (pipe != null) pipe.SayLine(text);
        }

        public void PlayerText(string line, TurnContext ctx) => pipe.PlayerText(line, ctx);

        public void SetListening(bool on)
        {
            if (mic != null) mic.Listening = on;
        }

        public void ClearQueued() => queuedAudio = null;

        void OnMicStart()
        {
            // 상대가 말하는 도중에 끼어들면 상대 목소리를 멈춘다
            if (pipe != null && voiceOut.Busy && !session.HangingUp) pipe.Interrupt();
        }

        void OnMicEnd(float[] samples, int rate)
        {
            if (pipe == null || session.Phase != CallPhase.InCall || session.HangingUp || (session.State != null && session.State.OnHold)) return;
            if (session.Busy) { queuedAudio = (samples, rate); return; }
            session.Busy = true;
            CallEvents.RaiseWaiting();
            pipe.PlayerAudio(samples, rate, snapshot());
        }

        public void RunQueued()
        {
            if (queuedAudio == null || session.Busy) return;
            var q = queuedAudio.Value;
            queuedAudio = null;
            OnMicEnd(q.samples, q.rate);
        }

        public void Close()
        {
            pipe?.Close();
            pipe = null;
            if (mic != null) { mic.Listening = false; mic.Stop(); }
            if (voiceOut != null) { voiceOut.Clear(); voiceOut.LineOpen = false; }
        }
    }
}
