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
        public string video;       // 영상 게시물이면 목소리 원본 품질(low | mid | high). 딥보이스 앱이 읽음(서브 2장)
        public string voiceOf;     // 영상 속 목소리 주인(예: 딸 김하은)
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
        public string scheme;      // 이 사람에게 잘 맞는 수법(prosecutor | loan). 실제 수법은 플레이어 말에서 판정함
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

        // ---- 서브 기획 확장 ----
        public int day = 1;            // 명단에 처음 올라오는 날(서브 1장: 날마다 5~7명 추가)
        public string listPhone;       // 명단에 적힌 번호. 비어 있으면 phone. 출처가 부정확하면 틀릴 수 있음(메인 6-1)
        public string listBank;        // 명단에 적힌 은행. 비어 있으면 bank
        public string listMemo;        // 고급 유출 DB 를 사면 memo 대신 보이는 정확한 메모
        public bool decoy;             // 역함정 피해자(경찰). 4일차부터 위험도 50을 넘을 때만 명단에 섞임(서브 7장)
        public bool baiter;            // 스캠 베이터: 속는 척 시간을 끌고 녹음함(서브 7장)
        public bool needsSms;          // 문자 링크를 누른 사람만 전화를 받음(주민센터 환급 사칭, 서브 2장)
        public string familyName;      // 가족 사칭에서 사칭할 자녀 이름
        public string familyCall;      // 그 자녀가 부모를 부르는 호칭(엄마, 아버지 등)
        public string[] familyHabits;  // 자녀 말버릇·이모티콘(메신저 피싱 말투 흉내)
        public string aftermath;       // 엔딩 뒤 후일담(서브 6장). 신문 기사나 가족 SNS 글 한 토막
        public string snsPhone;        // 마실넷 프로필에 적힌 번호(명단 번호가 틀렸을 때 찾는 곳)
        public bool lead;              // 문자 대량 발송에서 링크를 누른 사람. 다음 날 클릭 수만큼 명단에 올라옴(서브 3장)

        public string ListPhone => string.IsNullOrEmpty(listPhone) ? phone : listPhone;
        public string ListBank => string.IsNullOrEmpty(listBank) ? bank : listBank;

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
        public int day = 1;          // 대본이 열리는 날(서브 1장 표)
        public string[] keywords;    // 플레이어가 이 신분을 밝혔다고 볼 낱말(수법 판정, 메인 6-3)
        public string[] roles;       // 역할 교대 수법(카드 배송 사칭)의 정해진 순서
        public string[] roleWords;   // roles 와 같은 순서. 각 역할을 밝힐 때 쓰는 낱말을 '|'로 묶음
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
        public string[] cull;
        public string[] replies;
        public string[] watch;      // 모니터를 오래 안 볼 때(감시)
        public string[] threat;     // 오후까지 실적이 절반도 안 될 때, 미달 경고(협박)
        public string[] evalPass;   // 퇴근 평가: 할당량 달성
        public string[] evalFail;   // 퇴근 평가: 미달, 경고 1회
        public string[] fired;      // 미달 경고 2회째
        public string[] warned;     // 경고를 안고 출근한 날 아침
        public string[] guide;      // 첫 송금 전 단계별 안내(메인 6-11). 명단, SNS, 메모, 대본, 전화, 승인번호 순
        public string[] patrolCaught; // 순찰 중 업무 외 화면을 들킴(서브 9장)
        public string[] slack;      // 업무와 상관없는 앱을 오래 열어 둠(서브 8장)
        public string[] mailCensor; // 개인 메일 답장 검열(서브 4장)
        public string[] crackdown;  // 단속 뉴스 날 아침 "오늘은 조심해"
        public string[] riskHigh;   // 위험도 80 이상
        public string[] escape;     // 동료 탈주 다음 날
        public string[] quotaUp;    // 대형 성공 뒤 할당량 인상
        public string[] gradRaise;  // 졸업 금액 인상(서브 10장)
        public string[] shopOpen;   // 퇴근 뒤 장비 주문 안내
        public string[] perk;       // 상위권 특권(서브 8장)
        public string[] blocked;    // 번호 차단
        public string[] seat;       // 2일차 자리 이동("오늘부터 이 자리 써.")
        public string[] blackout;   // 정전
        public string[] day5;       // 5일차 퇴근 뒤 선택 전
    }

    // 날짜별 진행(서브 1장 표)
    [Serializable]
    public class DayConfig
    {
        public int day;
        public long quota;
        public string[] unlocks;     // 이 날 열리는 앱 id
        public string[] unlockNote;  // 실장님 안내
        public string[] news;        // 오늘의 뉴스(TV 자막, 뉴스 앱)
        public NewsItem[] headlines; // 오늘의 뉴스 중 대본에 녹이면 보너스가 붙는 것(서브 2장)
        public bool crackdown;       // 단속 기사가 뜬 날: 피해자들 의심이 높음(서브 9장)
        public string[] events;      // 이 날 일어나는 이벤트: blackout, escape, mail, patrol
    }

    [Serializable]
    public class NewsItem
    {
        public string title;
        public string body;
        public string[] keywords;    // 통화 중 이 낱말을 말하면 뉴스를 녹인 것으로 봄
        public float bonus = 8f;
    }

    // 톡톡(채팅 사기, 서브 3장)
    [Serializable]
    public class ChatTarget
    {
        public string id;
        public string kind;          // family | romance | reading | used
        public string name;          // 대화방 이름
        public int day = 3;
        public long amount;
        public int startTrust = 20;
        public string opener;        // 상대 첫 메시지(답장형) 또는 비어 있으면 플레이어가 먼저
        public string personaId;     // 연결된 페르소나(가족 사칭이면 말투 단서를 이 사람 SNS에서 찾음)
        public string[] want;        // 이 상대에게 먹히는 낱말
        public string[] hate;        // 의심을 사는 낱말
        public string[] replies;     // 일반 반응
        public string[] warm;        // 신뢰가 높을 때 반응
        public string[] cold;        // 신뢰가 낮을 때 반응
        public string paid;          // 송금했을 때 마지막 말
        public string aftermath;
    }

    [Serializable]
    public class TrashFile
    {
        public string id;
        public int day;
        public string name;
        public string kind;          // memo | photo | zip | mail | log
        public string body;
        public string password;      // zip 비밀번호(전임자 마실넷 게시물에서 찾음)
    }

    [Serializable]
    public class MailItem
    {
        public string id;
        public int day;
        public string from;
        public string subject;
        public string body;
        public bool draft;           // 임시 보관함(전임자의 쓰다 만 메일)
    }

    [Serializable]
    public class SmsTemplate
    {
        public string id;
        public string label;
        public string text;
        public float clickRate;      // 대량 발송 클릭률(0~1)
        public bool refund;          // 환급 사칭 타깃에게 먹히는 문구
    }

    [Serializable]
    public class EndingText
    {
        public string id;
        public string title;
        public string[] lines;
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
