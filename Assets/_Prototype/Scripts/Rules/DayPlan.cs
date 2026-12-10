using System;
using System.Collections.Generic;

namespace Game.Prototype
{
    // 날짜 표 읽기: 날짜별로 열리는 앱과 대본, 오늘의 명단, 할당량, 오늘 설정(서브 1장).
    public class DayPlan : IUnlocks, IRoster, IDayPlan
    {
        readonly ProtoDatabase db;
        static int Day => DayRecord.Day;

        // 1일차 기본 앱. 나머지는 날짜 표(days[].unlocks)를 따라 열린다.
        static readonly string[] Base = { "list", "browser", "notepad", "phone", "script", "transfer", "messenger", "mic" };

        public event Action Unlocked;                       // 하루 중에 새 앱이 열림(감시 로그)

        public DayPlan(ProtoDatabase db)
        {
            this.db = db;
        }

        public bool AppUnlocked(string id)
        {
            if (Array.IndexOf(Base, id) >= 0) return true;
            if (id == "watch") return DayRecord.Trash.Contains("t5");
            if (db?.days == null) return false;
            foreach (var d in db.days)
            {
                if (d.day > Day || d.unlocks == null) continue;
                if (Array.IndexOf(d.unlocks, id) >= 0) return true;
            }
            return false;
        }

        public void NotifyUnlocked() => Unlocked?.Invoke();

        static bool ScriptUnlocked(ScriptDoc s) => s != null && s.day <= Day;

        public List<ScriptDoc> Scripts()
        {
            var list = new List<ScriptDoc>();
            if (db?.scripts == null) return list;
            foreach (var s in db.scripts) if (ScriptUnlocked(s)) list.Add(s);
            return list;
        }

        public long BaseQuota
        {
            get
            {
                var c = db?.DayConf(Day);
                if (c != null && c.quota > 0) return c.quota;
                return db != null && db.quota > 0 ? db.quota : 50_000_000;
            }
        }

        public DayConfig Today => db?.DayExact(Day) ?? db?.DayConf(Day);
        public bool Crackdown => Today != null && Today.crackdown;

        public bool HasEvent(string id)
        {
            var t = db?.DayExact(Day);
            return t?.events != null && Array.IndexOf(t.events, id) >= 0;
        }

        // 오늘 명단에 보일 사람(서브 1장: 날마다 새 사람이 추가되고, 송금했거나 신고한 사람은 빠짐)
        public List<Persona> Roster()
        {
            var list = new List<Persona>();
            if (db?.personas == null) return list;
            int leads = DayRecord.SmsLeadsToday;
            foreach (var p in db.personas)
            {
                if (p.lead)
                {
                    if (leads <= 0 || DayRecord.Paid.Contains(p.id) || DayRecord.Reported.Contains(p.id)) continue;
                    leads--;
                    list.Add(p);
                    continue;
                }
                if (p.day > Day) continue;
                if (DayRecord.Paid.Contains(p.id) || DayRecord.Reported.Contains(p.id)) continue;
                if (p.decoy && (Day < 4 || DayRecord.Risk <= 50f)) continue;
                list.Add(p);
            }
            return list;
        }

        public bool OnRoster(Persona p) => p != null && Roster().Contains(p);
    }
}
