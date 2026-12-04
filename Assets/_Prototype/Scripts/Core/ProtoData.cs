using System;
using UnityEngine;

namespace Game.Prototype
{
    // 기획서 10장 계약 1: 페르소나 데이터 형식. Resources/Proto/proto_data.json 에서 읽는다.

    [Serializable]
    public class Clue
    {
        public string id;
        public string note;        // 메모장에 남는 한 줄
        public string[] keywords;  // 플레이어가 통화 중 이 단어를 말하면 단서를 쓴 것으로 봄
        public string reaction;    // 단서를 처음 들었을 때 피해자 반응
    }

    [Serializable]
    public class SnsPost
    {
        public string date;
        public string text;
        public string clue;        // 비어 있으면 단서 없음
    }

    [Serializable]
    public class Persona
    {
        public string id;
        public string name;
        public int age;
        public string phone;
        public string address;
        public string job;
        public string bank;
        public string memo;
        public string source;      // 명단 출처
        public string scheme;      // prosecutor | loan
        public bool answers = true;
        public int startTrust;
        public int startMood;
        public float temper = 1f;  // 기분 변화 배율
        public long amount;        // 송금 성공 시 금액(원)
        public string greeting;
        public string snsName;
        public string snsBio;
        public Clue[] clues;
        public SnsPost[] posts;

        public Clue FindClue(string clueId)
        {
            if (clues == null) return null;
            foreach (var c in clues) if (c.id == clueId) return c;
            return null;
        }
    }

    [Serializable]
    public class Coworker
    {
        public string name;
        public long amount;
    }

    [Serializable]
    public class ScriptDoc
    {
        public string id;
        public string title;
        public string[] steps;
        public string[] tips;
    }

    [Serializable]
    public class BossLines
    {
        public string[] start;
        public string[] idle;
        public string[] hangup;
        public string[] success;
        public string[] coworkerBig;
        public string[] dayEnd;
        public string[] replies;
    }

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
