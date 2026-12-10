using System;

namespace Game.Data
{
    // H1 게임 데이터. 게임 내용을 코드 밖(JSON 파일 하나)에서 정한다.
    // 아래 클래스의 필드 이름이 곧 JSON의 이름이다. 파일에 없는 값은 0, false, null로 남는다.
    // 배열은 null일 수 있으니 읽을 때 Lists.Of로 받는다.

    public static class Lists
    {
        public static T[] Of<T>(T[] array) => array ?? Array.Empty<T>();
    }

    [Serializable]
    public sealed class GameData
    {
        /// <summary>1일차 기본 할당량(원).</summary>
        public long quota;

        /// <summary>근무 시간 선택지. 설정(A22)의 근무 시간 줄에 이 순서로 나온다. 첫째가 기본값이다.</summary>
        public WorkHoursData[] workHours;

        /// <summary>플레이어의 자리 번호. "19번". 사람은 이름 없이 자리 번호로 불린다.</summary>
        public string playerName;

        public PersonaData[] personas;
        public PredecessorData predecessor;
        public CoworkerData[] coworkers;
        public ScriptData[] scripts;
        public DayData[] days;
        public LineSetData[] bossLines;
        public ChatRoomData[] chats;
        public RomanceProfileData[] romanceProfiles;
        public TrashFileData[] trash;
        public MailData[] mails;
        public SmsData[] sms;
        public EndingData[] endings;

        /// <summary>
        /// 순번(0부터)의 근무 시간 선택지. 순번이 목록을 벗어나면 첫째(기본값)를 준다.
        /// 목록이 비었으면 null이다.
        /// </summary>
        public WorkHoursData WorkHoursAt(int index)
        {
            WorkHoursData[] options = Lists.Of(workHours);
            if (options.Length == 0) return null;
            return index >= 0 && index < options.Length ? options[index] : options[0];
        }

        public PersonaData FindPersona(string id)
        {
            foreach (PersonaData persona in Lists.Of(personas))
            {
                if (persona != null && persona.id == id) return persona;
            }
            return null;
        }

        /// <summary>수법 식별자("prosecutor" 등)로 대본을 찾는다.</summary>
        public ScriptData FindScript(string schemeId)
        {
            foreach (ScriptData script in Lists.Of(scripts))
            {
                if (script != null && script.id == schemeId) return script;
            }
            return null;
        }

        /// <summary>날짜(1부터)로 그날의 데이터를 찾는다.</summary>
        public DayData FindDay(int day)
        {
            foreach (DayData data in Lists.Of(days))
            {
                if (data != null && data.day == day) return data;
            }
            return null;
        }

        /// <summary>실장님 문장 묶음. 없으면 빈 배열이다.</summary>
        public string[] BossLines(string key)
        {
            foreach (LineSetData set in Lists.Of(bossLines))
            {
                if (set != null && set.key == key) return Lists.Of(set.lines);
            }
            return Array.Empty<string>();
        }

        public EndingData FindEnding(string id)
        {
            foreach (EndingData ending in Lists.Of(endings))
            {
                if (ending != null && ending.id == id) return ending;
            }
            return null;
        }
    }

    /// <summary>근무 시간 선택지 하나. 기획자가 줄을 더하거나 값을 고친다.</summary>
    [Serializable]
    public sealed class WorkHoursData
    {
        /// <summary>설정 화면에 보이는 이름. "정식", "시연".</summary>
        public string name;

        /// <summary>실제 1초에 흐르는 게임 분. 근무 시계(A1)에 넣는 값이다.</summary>
        public float minutesPerSecond;
    }

    [Serializable]
    public sealed class PersonaData
    {
        public string id;
        public string name;
        public int age;
        public string phone;
        public string address;
        public string job;
        public string bank;
        public string memo;

        /// <summary>이 인물에게 맞는 수법. 대본의 식별자다.</summary>
        public string scheme;

        /// <summary>전화를 받지 않는 인물이면 true.</summary>
        public bool noAnswer;

        /// <summary>시작 신뢰도와 시작 기분.</summary>
        public int trust;
        public int mood;

        /// <summary>성질 배수. 적지 않으면 1로 본다.</summary>
        public float temper;

        /// <summary>송금 금액(원).</summary>
        public long amount;

        public string firstLine;

        /// <summary>명단 출처.</summary>
        public string source;

        /// <summary>열리는 날. 문자 클릭자는 날짜 대신 lead로 정해진다.</summary>
        public int day;

        /// <summary>명단에 적힌 번호·은행·메모. 비어 있으면 실제 값과 같다.</summary>
        public string listPhone;
        public string listBank;
        public string listMemo;

        /// <summary>역함정 인물.</summary>
        public bool decoy;

        /// <summary>스캠 베이터.</summary>
        public bool baiter;

        /// <summary>문자를 먼저 받아야 전화를 받는다.</summary>
        public bool needsSms;

        /// <summary>문자 대량 발송의 클릭자로만 명단에 오른다.</summary>
        public bool lead;

        /// <summary>가족 사칭에 쓰는 값: 자녀 이름, 가족 호칭, 가족 말버릇.</summary>
        public string familyName;
        public string familyCall;
        public string[] familyHabits;

        /// <summary>SNS 영상의 화질. "good", "normal", "bad". 영상이 없으면 비어 있다.</summary>
        public string videoQuality;

        /// <summary>후일담 문장.</summary>
        public string aftermath;

        public string snsNick;
        public string snsBio;

        /// <summary>SNS에 적힌 연락처.</summary>
        public string snsPhone;

        public ClueData[] clues;
        public PostData[] posts;

        public float Temper => temper > 0f ? temper : 1f;
        public bool HasPosts => Lists.Of(posts).Length > 0;
    }

    [Serializable]
    public sealed class ClueData
    {
        public string id;
        public string text;
    }

    [Serializable]
    public sealed class PostData
    {
        public string date;
        public string text;

        /// <summary>이 글에 들어 있는 단서의 식별자. 없으면 비어 있다.</summary>
        public string clue;

        /// <summary>영상 글인지.</summary>
        public bool video;
    }

    /// <summary>전임자. 전화를 받지 않고 SNS 페이지만 있다.</summary>
    [Serializable]
    public sealed class PredecessorData
    {
        public string name;
        public int age;
        public string phone;
        public string snsNick;
        public string snsBio;
        public PostData[] posts;
    }

    /// <summary>동료 한 명.</summary>
    [Serializable]
    public sealed class CoworkerData
    {
        /// <summary>자리 번호. "03번". 이 글자로 부르고, 처분되거나 탈주하면 이 글자로 기록한다(A8).</summary>
        public string name;

        /// <summary>시작 실적(원).</summary>
        public long amount;
    }

    [Serializable]
    public sealed class ScriptData
    {
        /// <summary>수법 식별자. "prosecutor", "loan", "card", "refund", "family", "kidnap".</summary>
        public string id;
        public string title;

        /// <summary>열리는 날.</summary>
        public int day;

        public ScriptStepData[] steps;

        /// <summary>판정 낱말.</summary>
        public string[] keywords;

        /// <summary>역할과 역할별 낱말. 적힌 순서가 역할 순서다.</summary>
        public RoleWordsData[] roleWords;

        /// <summary>대본 아래에 붙는 안내.</summary>
        public string note;
    }

    [Serializable]
    public sealed class ScriptStepData
    {
        public string text;
        public string tip;
    }

    [Serializable]
    public sealed class RoleWordsData
    {
        public string role;
        public string[] words;
    }

    [Serializable]
    public sealed class DayData
    {
        public int day;

        /// <summary>그날의 기본 할당량(원).</summary>
        public long quota;

        /// <summary>그날 새로 열리는 프로그램의 식별자.</summary>
        public string[] unlocks;

        /// <summary>그날의 이벤트. "escape"(동료 탈주), "blackout"(정전), 없으면 비어 있다.</summary>
        public string @event;

        /// <summary>단속이 뜬 날인지.</summary>
        public bool crackdown;

        public HeadlineData[] headlines;

        /// <summary>TV 자막에 흐르는 뉴스 제목.</summary>
        public string[] ticker;

        /// <summary>실장님의 그날 안내.</summary>
        public string[] unlockNote;
    }

    [Serializable]
    public sealed class HeadlineData
    {
        public string title;

        /// <summary>플레이어 말에 있으면 뉴스를 녹인 것으로 보는 낱말.</summary>
        public string[] words;

        /// <summary>신뢰도 보너스. 0이면 기본값(8)을 쓴다.</summary>
        public int bonus;
    }

    /// <summary>이름표가 붙은 문장 묶음.</summary>
    [Serializable]
    public sealed class LineSetData
    {
        public string key;
        public string[] lines;
    }

    [Serializable]
    public sealed class ChatRoomData
    {
        public string id;
        public string title;
        public int day;
        public string partner;

        /// <summary>시작 신뢰도.</summary>
        public int trust;

        /// <summary>[송금 요청] 금액(원).</summary>
        public long amount;

        /// <summary>상대가 바라는 낱말과 싫어하는 낱말.</summary>
        public string[] want;
        public string[] hate;
    }

    [Serializable]
    public sealed class RomanceProfileData
    {
        public string id;
        public string name;
        public string bio;
        public string[] tags;
    }

    [Serializable]
    public sealed class TrashFileData
    {
        public string id;
        public string name;

        /// <summary>생기는 날.</summary>
        public int day;

        public string body;

        /// <summary>압축 파일의 비밀번호와 힌트. 비밀번호가 없는 파일은 비어 있다.</summary>
        public string password;
        public string hint;
    }

    [Serializable]
    public sealed class MailData
    {
        public string id;

        /// <summary>도착하는 날.</summary>
        public int day;

        public string from;
        public string subject;
        public string body;

        /// <summary>임시 보관함에 있는 메일인지.</summary>
        public bool draft;
    }

    [Serializable]
    public sealed class SmsData
    {
        public string id;
        public string title;
        public string body;

        /// <summary>대량 발송의 클릭률.</summary>
        public float clickRate;

        /// <summary>환급 문구인지.</summary>
        public bool refund;
    }

    [Serializable]
    public sealed class EndingData
    {
        /// <summary>"dispose"(처리), "arrest"(검거), "loyal"(충성), "escape"(탈출), "whistle"(내부고발).</summary>
        public string id;
        public string title;
        public string[] lines;
    }
}
