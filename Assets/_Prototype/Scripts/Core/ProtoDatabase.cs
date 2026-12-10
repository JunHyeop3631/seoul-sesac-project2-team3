using System;
using UnityEngine;

namespace Game.Prototype
{
    // 기획서 10장 계약 1: 페르소나 데이터 형식. Resources/Proto/proto_data.json 에서 읽는다.
    [Serializable]
    public class ProtoDatabase
    {
        public long quota;
        public string playerName;
        public Persona[] personas;
        public Coworker[] coworkers;
        public ScriptDoc[] scripts;
        public BossLines boss;
        public string[] news;

        // ---- 서브 기획 확장 ----
        public DayConfig[] days;
        public ChatTarget[] chats;
        public TrashFile[] trash;
        public MailItem[] mails;
        public SmsTemplate[] sms;
        public EndingText[] endings;
        public Persona predecessor;    // 전임자(죽은 동료). 마실넷에서 찾을 수 있고 zip 비밀번호 단서가 있음
        public string[] readingMembers; // 리딩방 진짜 회원 이름
        public string[] usedItems;      // 중고거래 매물 후보
        public string[] romanceProfiles; // 로맨스 스캠 가짜 프로필 후보 "이름|직업|소개"

        public DayConfig DayConf(int d)
        {
            if (days == null || days.Length == 0) return null;
            DayConfig best = null;
            foreach (var c in days) if (c.day <= d && (best == null || c.day > best.day)) best = c;
            return best;
        }

        public DayConfig DayExact(int d)
        {
            if (days == null) return null;
            foreach (var c in days) if (c.day == d) return c;
            return null;
        }

        public ScriptDoc FindScript(string id)
        {
            if (scripts == null) return null;
            foreach (var s in scripts) if (s.id == id) return s;
            return null;
        }

        public static ProtoDatabase Load()
        {
            var asset = Resources.Load<TextAsset>("Proto/proto_data");
            if (asset == null)
            {
                Debug.LogError("[Proto] Resources/Proto/proto_data.json 이 없음");
                return new ProtoDatabase();
            }
            return JsonUtility.FromJson<ProtoDatabase>(asset.text);
        }

        public Persona FindByPhone(string digits)
        {
            if (personas == null) return null;
            foreach (var p in personas)
                if (Digits(p.phone) == digits) return p;
            if (predecessor != null && Digits(predecessor.phone) == digits) return predecessor;
            return null;
        }

        public Persona FindById(string id)
        {
            if (personas == null) return null;
            foreach (var p in personas) if (p.id == id) return p;
            return null;
        }

        public static string Digits(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new System.Text.StringBuilder();
            foreach (var ch in s) if (char.IsDigit(ch)) sb.Append(ch);
            return sb.ToString();
        }
    }
}
