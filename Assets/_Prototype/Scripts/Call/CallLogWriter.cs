using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Game.Prototype
{
    // 통화 로그(서브 12장): 통화 하나가 끝날 때마다 글자 기록만 한 줄(JSON)로 남긴다. 녹음은 남기지 않는다.
    // 위치: persistentDataPath/logs/calls_YYYYMMDD.jsonl. 사분면 반응 튜닝과 플레이테스트 분석용.
    public class CallLogWriter : MonoBehaviour
    {
        [Serializable]
        class Turn { public bool player; public string text; public float t; }

        [Serializable]
        class Record
        {
            public string started, persona, scheme, end, clock;
            public int day, stage;
            public float trust, mood, seconds, risk;
            public long amount;
            public bool live;
            public List<Turn> turns = new List<Turn>();
        }

        Record cur;
        float startTime;
        ICallStatus calls;
        IVoiceLinkStatus voice;
        IWorkClock workClock;

        public void Init(ICallStatus calls, IVoiceLinkStatus voice, IWorkClock workClock)
        {
            this.calls = calls;
            this.voice = voice;
            this.workClock = workClock;
        }

        void OnEnable()
        {
            CallEvents.PhaseChanged += OnPhase;
            CallEvents.Line += OnLine;
            CallEvents.HungUp += OnHungUp;
            CallEvents.TransferPromised += OnTransfer;
        }

        void OnDisable()
        {
            CallEvents.PhaseChanged -= OnPhase;
            CallEvents.Line -= OnLine;
            CallEvents.HungUp -= OnHungUp;
            CallEvents.TransferPromised -= OnTransfer;
        }

        void OnPhase(CallPhase p)
        {
            var cc = calls;
            if (p == CallPhase.InCall && cur == null && cc != null && cc.State != null)
            {
                startTime = Time.time;
                cur = new Record
                {
                    started = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    persona = cc.State.Persona.id,
                    day = DayRecord.Day,
                    clock = workClock != null ? workClock.ClockText : "",
                    live = voice.Live,
                };
            }
            else if ((p == CallPhase.Ended || p == CallPhase.Idle) && cur != null) Flush();
        }

        void OnLine(bool player, string text)
        {
            if (cur == null || string.IsNullOrEmpty(text)) return;
            cur.turns.Add(new Turn { player = player, text = text, t = Mathf.Round((Time.time - startTime) * 10f) / 10f });
        }

        void OnHungUp(string reason) { if (cur != null) cur.end = reason; }
        void OnTransfer(string code, long amount) { if (cur != null) cur.amount = amount; }

        void Flush()
        {
            var cc = calls;
            var s = cc != null ? cc.State : null;
            if (s != null)
            {
                cur.scheme = s.Scheme;
                cur.stage = s.Stage;
                cur.trust = s.Trust;
                cur.mood = s.Mood;
            }
            cur.seconds = Time.time - startTime;
            cur.risk = DayRecord.Risk;
            try
            {
                string dir = Path.Combine(Application.persistentDataPath, "logs");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "calls_" + DateTime.Now.ToString("yyyyMMdd") + ".jsonl");
                File.AppendAllText(path, JsonUtility.ToJson(cur) + "\n", Encoding.UTF8);
            }
            catch (Exception e) { Debug.LogWarning("[Proto] 통화 로그 저장 실패: " + e.Message); }
            cur = null;
        }
    }
}
