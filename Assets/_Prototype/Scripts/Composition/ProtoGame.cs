using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Prototype
{
    // 하루 근무 상태: 시계, 실적, 동료 실적, 찾은 단서, 메모장 내용.
    [DefaultExecutionOrder(-200)]
    public class ProtoGame : MonoBehaviour
    {
        public static ProtoGame I { get; private set; }

        [Serializable]
        public class Agent
        {
            public string name;
            public long amount;
            public int count;      // 성공 횟수
            public bool isPlayer;
        }

        public ProtoDatabase Db { get; private set; }
        public readonly List<Agent> Agents = new List<Agent>();
        public Agent Player { get; private set; }
        // 날짜별 할당량(서브 1장) + 전날 동료 탈주로 오른 몫 + 오늘 대형 성공 뒤 인상분(서브 9장)
        public long Quota => Campaign.BaseQuota + QuotaBonus + QuotaRaised;
        public long QuotaBonus { get; private set; }
        public long QuotaRaised { get; private set; }
        public void RaiseQuota(long add) { QuotaRaised += add; Changed?.Invoke(); }

        // 정전 같은 이벤트 동안 동료 실적과 근무 시계를 잠깐 멈춘다
        public bool Paused;

        [Header("시간")]
        public float startMinutes = 9 * 60;
        public float gameMinutesPerSecond = 0.25f;   // 실제 4초가 게임 1분
        public float endMinutes = 18 * 60;           // 퇴근 시각(기획서 6-7)
        public float Minutes { get; private set; }
        public bool DayOver { get; private set; }
        public int Day => DayRecord.Day;

        [Header("동료 실적")]
        public Vector2 coworkerInterval = new Vector2(40f, 80f);
        public bool coworkersActive = true;
        float nextCoworker;

        public readonly HashSet<string> Clues = new HashSet<string>();
        public string NoteText = "";

        // 성공 1건. TV, 실장님, 사운드가 듣는다.
        public event Action<Agent, long> Success;
        public event Action Changed;
        public event Action<string, string> ClueAdded; // personaId, clueId
        public event Action NoteChanged;
        public event Action DayEnded;
        public event Action<Agent> AgentRemoved;        // 최하위 처분으로 순위표에서 빠짐                  // 18시가 됨. 진행 중인 통화는 마저 끝냄

        public PendingTransfer Pending;

        public class PendingTransfer
        {
            public string code;
            public long amount;
            public Persona victim;
        }

        void Awake()
        {
            I = this;
            Db = ProtoDatabase.Load();
            Minutes = startMinutes;
            gameMinutesPerSecond = ProtoSettings.MinutesPerSecond;
            // 하루가 시작될 때 전날 주문한 장비와 문자 클릭, 할당량 인상을 오늘로 옮긴다
            DayRecord.PremiumDb = DayRecord.PremiumDbTomorrow;
            DayRecord.PremiumDbTomorrow = false;
            DayRecord.SmsLeadsToday = DayRecord.SmsLeadsTomorrow;
            DayRecord.SmsLeadsTomorrow = 0;
            QuotaBonus = DayRecord.QuotaBonusTomorrow;
            DayRecord.QuotaBonusTomorrow = 0;
            Player = new Agent { name = string.IsNullOrEmpty(Db.playerName) ? "19번" : Db.playerName, isPlayer = true };
            Agents.Add(Player);
            if (Db.coworkers != null)
                foreach (var c in Db.coworkers)
                    if (!DayRecord.Removed.Contains(c.name)) Agents.Add(new Agent { name = c.name, amount = c.amount });
            nextCoworker = Random.Range(coworkerInterval.x * 0.4f, coworkerInterval.y * 0.5f);
            if (GetComponent<DayCycle>() == null) gameObject.AddComponent<DayCycle>();
            // 서브 기획 시스템은 씬을 고치지 않고 여기서 붙인다
            if (GetComponent<MuleAccount>() == null) gameObject.AddComponent<MuleAccount>();
            if (GetComponent<EventDirector>() == null) gameObject.AddComponent<EventDirector>();
            if (GetComponent<Endings>() == null) gameObject.AddComponent<Endings>();
            if (GetComponent<CallLogWriter>() == null) gameObject.AddComponent<CallLogWriter>();
            if (GetComponent<KidnapTimer>() == null) gameObject.AddComponent<KidnapTimer>();
            if (GetComponent<FrontEnd>() == null) gameObject.AddComponent<FrontEnd>();
        }

        // 개발용: 퇴근 직전으로 시계를 옮긴다(DayCycle 의 F9)
        public void SkipTo(float minutes)
        {
            if (!DayOver) Minutes = Mathf.Max(Minutes, minutes);
        }

        void Update()
        {
            if (DayOver || Paused) return;
            Minutes += Time.deltaTime * gameMinutesPerSecond;
            if (Minutes >= endMinutes)
            {
                Minutes = endMinutes;
                EndDayNow();
                return;
            }
            if (!coworkersActive) return;
            nextCoworker -= Time.deltaTime;
            if (nextCoworker <= 0f)
            {
                nextCoworker = Random.Range(coworkerInterval.x, coworkerInterval.y);
                CoworkerSuccess();
            }
        }

        // 18시가 되거나, 할당량을 채운 뒤 플레이어가 먼저 퇴근할 때
        public void EndDayNow()
        {
            if (DayOver) return;
            DayOver = true;
            coworkersActive = false;
            DayEnded?.Invoke();
        }

        public void CoworkerSuccess(long amount = 0)
        {
            var pool = Agents.FindAll(a => !a.isPlayer);
            if (pool.Count == 0) return;
            var a = pool[Random.Range(0, pool.Count)];
            if (amount <= 0)
            {
                long[] amounts = { 3_000_000, 4_500_000, 8_000_000, 12_000_000, 18_000_000, 32_000_000 };
                amount = amounts[Random.Range(0, amounts.Length)];
            }
            AddSuccess(a, amount);
        }

        public void AddSuccess(Agent a, long amount)
        {
            a.amount += amount;
            a.count++;
            if (a.isPlayer) Campaign.OnPlayerEarned(amount);
            Success?.Invoke(a, amount);
            Changed?.Invoke();
        }

        public void RemoveAgent(Agent a)
        {
            if (a == null || !Agents.Remove(a)) return;
            if (!a.isPlayer) DayRecord.Removed.Add(a.name);
            if (CoworkersLeft == 0) coworkersActive = false;
            AgentRemoved?.Invoke(a);
            Changed?.Invoke();
        }

        public int CoworkersLeft => Agents.FindAll(x => !x.isPlayer).Count;

        public List<Agent> Ranked()
        {
            var list = new List<Agent>(Agents);
            list.Sort((x, y) => y.amount.CompareTo(x.amount));
            return list;
        }

        public bool AddClue(Persona p, Clue c)
        {
            if (c == null || !Clues.Add(c.id)) return false;
            AddNote($"- [{p.name}] {c.note}");
            ClueAdded?.Invoke(p.id, c.id);
            Changed?.Invoke();
            return true;
        }

        public void AddNote(string line)
        {
            if (NoteText.Length > 0 && !NoteText.EndsWith("\n")) NoteText += "\n";
            NoteText += line;
            NoteChanged?.Invoke();
        }

        // 메모장에서 직접 고친 내용
        public void SetNote(string text)
        {
            NoteText = text ?? "";
        }

        public string ClockText
        {
            get
            {
                int m = Mathf.FloorToInt(Minutes);
                int h = (m / 60) % 24, mm = m % 60;
                string ampm = h < 12 ? "오전" : "오후";
                int h12 = h % 12 == 0 ? 12 : h % 12;
                return $"{ampm} {h12}:{mm:00}";
            }
        }

        public static string Won(long v)
        {
            if (v <= 0) return "0원";
            long eok = v / 100_000_000;
            long man = (v % 100_000_000) / 10_000;
            if (eok > 0 && man > 0) return $"{eok}억 {man:N0}만 원";
            if (eok > 0) return $"{eok}억 원";
            if (man > 0) return $"{man:N0}만 원";
            return $"{v:N0}원";
        }
    }
}
