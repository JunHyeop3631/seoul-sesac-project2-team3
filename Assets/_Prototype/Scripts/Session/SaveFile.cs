using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Game.Prototype
{
    // 저장 파일(서브 12장): 회차 기록(DayRecord)을 파일 하나에 쓰고 읽는다. 저장 칸은 하나다.
    public static class SaveFile
    {
        [Serializable]
        class Snapshot
        {
            public int day, warnings, numberReports, numberIndex, gradRaises, voiceUpgrade, overDays, orgStrikes, smsLeadsTomorrow;
            public long total, cut, graduation, quotaBonusTomorrow;
            public float risk;
            public bool numberBlocked, premiumDbTomorrow, gratitudeUsed, zipOpened, seatMoved;
            public List<string> paid, removed, reported, trash, evidence, mailRead, smsClicked, contacted, refused;
            public List<DayRecord.Victim> victims;
            public List<DayRecord.ChatSave> chats;
        }

        public static string SavePath => Path.Combine(Application.persistentDataPath, "sogang2_save.json");
        public static bool HasSave => File.Exists(SavePath);

        // 근무 종료 창이 뜰 때 부른다. 저장되는 날짜는 '다음 날 아침'이다(이어하기는 다음 날 출근부터).
        public static void Save(int nextDay, long totalAfter)
        {
            if (DevKeys.SandboxActive) return;
            try
            {
                var s = new Snapshot
                {
                    day = nextDay, warnings = DayRecord.Warnings, numberReports = DayRecord.NumberReports, numberIndex = DayRecord.NumberIndex,
                    gradRaises = DayRecord.GradRaises, voiceUpgrade = DayRecord.VoiceUpgrade, overDays = DayRecord.OverDays, orgStrikes = DayRecord.OrgStrikes,
                    smsLeadsTomorrow = DayRecord.SmsLeadsTomorrow, total = totalAfter, cut = DayRecord.Cut, graduation = DayRecord.Graduation,
                    quotaBonusTomorrow = DayRecord.QuotaBonusTomorrow, risk = DayRecord.Risk, numberBlocked = DayRecord.NumberBlocked,
                    premiumDbTomorrow = DayRecord.PremiumDbTomorrow, gratitudeUsed = DayRecord.GratitudeUsed, zipOpened = DayRecord.ZipOpened, seatMoved = DayRecord.SeatMoved,
                    paid = new List<string>(DayRecord.Paid), removed = new List<string>(DayRecord.Removed), reported = new List<string>(DayRecord.Reported),
                    trash = new List<string>(DayRecord.Trash), evidence = new List<string>(DayRecord.Evidence), mailRead = new List<string>(DayRecord.MailRead),
                    smsClicked = new List<string>(DayRecord.SmsClicked), contacted = new List<string>(DayRecord.Contacted), refused = new List<string>(DayRecord.Refused), victims = new List<DayRecord.Victim>(DayRecord.Victims), chats = new List<DayRecord.ChatSave>(DayRecord.Chats.Values),
                };
                File.WriteAllText(SavePath, JsonUtility.ToJson(s, true));
            }
            catch (Exception e) { Debug.LogWarning("[Proto] 저장 실패: " + e.Message); }
        }

        public static bool Load()
        {
            try
            {
                if (!HasSave) return false;
                var s = JsonUtility.FromJson<Snapshot>(File.ReadAllText(SavePath));
                if (s == null) return false;
                DayRecord.Reset();
                DayRecord.Day = Mathf.Clamp(s.day, 1, DayRecord.LastDay); DayRecord.Warnings = s.warnings; DayRecord.NumberReports = s.numberReports; DayRecord.NumberIndex = s.numberIndex;
                DayRecord.GradRaises = s.gradRaises; DayRecord.VoiceUpgrade = s.voiceUpgrade; DayRecord.OverDays = s.overDays; DayRecord.OrgStrikes = s.orgStrikes;
                DayRecord.SmsLeadsTomorrow = s.smsLeadsTomorrow; DayRecord.Total = s.total; DayRecord.Cut = s.cut; DayRecord.Graduation = s.graduation > 0 ? s.graduation : DayRecord.Graduation;
                DayRecord.QuotaBonusTomorrow = s.quotaBonusTomorrow; DayRecord.Risk = s.risk; DayRecord.NumberBlocked = s.numberBlocked;
                DayRecord.PremiumDbTomorrow = s.premiumDbTomorrow; DayRecord.GratitudeUsed = s.gratitudeUsed; DayRecord.ZipOpened = s.zipOpened; DayRecord.SeatMoved = s.seatMoved;
                Add(DayRecord.Paid, s.paid); Add(DayRecord.Removed, s.removed); Add(DayRecord.Reported, s.reported); Add(DayRecord.Trash, s.trash);
                Add(DayRecord.MailRead, s.mailRead); Add(DayRecord.SmsClicked, s.smsClicked); Add(DayRecord.Contacted, s.contacted); Add(DayRecord.Refused, s.refused);
                if (s.evidence != null) DayRecord.Evidence.AddRange(s.evidence);
                if (s.victims != null) DayRecord.Victims.AddRange(s.victims);
                if (s.chats != null) foreach (var c in s.chats) if (c != null && !string.IsNullOrEmpty(c.id)) DayRecord.Chats[c.id] = c;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Proto] 불러오기 실패: " + e.Message);
                return false;
            }
        }

        public static void DeleteSave()
        {
            if (DevKeys.SandboxActive) return;
            try { if (HasSave) File.Delete(SavePath); } catch { }
        }

        static void Add(HashSet<string> set, List<string> list)
        {
            if (list != null) foreach (var x in list) set.Add(x);
        }

        // 저장 파일을 다 읽지 않고 저장된 날짜 숫자만 꺼낸다. 못 찾으면 null
        public static string PeekDay()
        {
            try
            {
                var json = File.ReadAllText(SavePath);
                int i = json.IndexOf("\"day\":", StringComparison.Ordinal);
                if (i >= 0)
                {
                    int j = i + 6, k = j;
                    while (k < json.Length && char.IsDigit(json[k])) k++;
                    return json.Substring(j, k - j);
                }
            }
            catch { }
            return null;
        }
    }
}
