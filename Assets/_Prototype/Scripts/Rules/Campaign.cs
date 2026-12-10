using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Prototype
{
    // 날짜별로 열리는 것, 오늘의 명단, 위험도, 내 몫과 졸업 금액(서브 1·7·10장).
    public static class Campaign
    {
        static ProtoDatabase Db => ProtoGame.I != null ? ProtoGame.I.Context.Db : null;
        public static int Day => DayRecord.Day;

        // 1일차 기본 앱. 나머지는 날짜 표(days[].unlocks)를 따라 열린다.
        static readonly string[] Base = { "list", "browser", "notepad", "phone", "script", "transfer", "messenger", "mic" };

        public static event Action<float, string> RiskChanged;   // 새 위험도, 이유
        public static event Action Unlocked;                       // 하루 중에 새 앱이 열림(감시 로그)

        public static bool AppUnlocked(string id)
        {
            if (Array.IndexOf(Base, id) >= 0) return true;
            if (id == "watch") return DayRecord.Trash.Contains("t5");
            var db = Db;
            if (db?.days == null) return false;
            foreach (var d in db.days)
            {
                if (d.day > Day || d.unlocks == null) continue;
                if (Array.IndexOf(d.unlocks, id) >= 0) return true;
            }
            return false;
        }

        public static void NotifyUnlocked() => Unlocked?.Invoke();

        public static bool ScriptUnlocked(ScriptDoc s) => s != null && s.day <= Day;

        public static List<ScriptDoc> Scripts()
        {
            var list = new List<ScriptDoc>();
            if (Db?.scripts == null) return list;
            foreach (var s in Db.scripts) if (ScriptUnlocked(s)) list.Add(s);
            return list;
        }

        public static long BaseQuota
        {
            get
            {
                var c = Db?.DayConf(Day);
                if (c != null && c.quota > 0) return c.quota;
                return Db != null && Db.quota > 0 ? Db.quota : 50_000_000;
            }
        }

        public static DayConfig Today => Db?.DayExact(Day) ?? Db?.DayConf(Day);
        public static bool Crackdown => Today != null && Today.crackdown;

        public static bool HasEvent(string id)
        {
            var t = Db?.DayExact(Day);
            return t?.events != null && Array.IndexOf(t.events, id) >= 0;
        }

        // 오늘 명단에 보일 사람(서브 1장: 날마다 새 사람이 추가되고, 송금했거나 신고한 사람은 빠짐)
        public static List<Persona> Roster()
        {
            var list = new List<Persona>();
            if (Db?.personas == null) return list;
            int leads = DayRecord.SmsLeadsToday;
            foreach (var p in Db.personas)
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

        public static bool OnRoster(Persona p) => p != null && Roster().Contains(p);

        // ---------- 위험도(서브 7장) ----------

        public static void AddRisk(float amount, string reason)
        {
            if (Day < 2 && amount > 0f) amount *= 0.5f;   // 첫날은 시연용이라 덜 오른다
            float before = DayRecord.Risk;
            DayRecord.Risk = Mathf.Clamp(DayRecord.Risk + amount, 0f, 100f);
            if (Mathf.Approximately(before, DayRecord.Risk)) return;
            Debug.Log($"[Proto] 위험도 {before:0} -> {DayRecord.Risk:0} ({reason})");
            RiskChanged?.Invoke(DayRecord.Risk, reason);
            if (DayRecord.Risk >= 100f && before < 100f) Endings.Trigger(Endings.Arrest);
        }

        // 신고하겠다며 끊김: 그 사람은 다시 안 받고, 번호에 신고가 쌓인다
        public const int BlockAfterReports = 4;

        public static void Report(Persona p)
        {
            if (p == null || DayRecord.Reported.Contains(p.id)) return;
            DayRecord.Reported.Add(p.id);
            DayRecord.NumberReports++;
            AddRisk(8f, p.name + " 신고");
            if (!DayRecord.NumberBlocked && DayRecord.NumberReports >= BlockAfterReports && Day >= 2)
            {
                DayRecord.NumberBlocked = true;
                BossScript.I?.PostLine(b => b.blocked);
            }
        }

        // ---------- 내 몫과 졸업 금액(서브 10장) ----------

        public static void OnPlayerEarned(long amount)
        {
            DayRecord.Cut += amount / 10;
        }

        // 하루가 끝날 때: 누적 실적이 졸업 금액의 절반을 넘으면 금액이 오른다
        public static bool CheckGraduation(long cumulative)
        {
            if (cumulative <= DayRecord.Graduation / 2) return false;
            DayRecord.Graduation += 500_000_000;
            DayRecord.GradRaises++;
            return true;
        }

        public static string MyNumber => "070-" + (4410 + DayRecord.NumberIndex * 37).ToString("0000") + "-" + (2219 + DayRecord.NumberIndex * 113).ToString("0000");
    }
}
