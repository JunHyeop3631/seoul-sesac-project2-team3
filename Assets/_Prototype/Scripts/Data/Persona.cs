using System;

namespace Game.Prototype
{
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
        public string familyVoice;     // 그 자녀 목소리의 나이와 성별(young_male 등). 목소리 변조기 어울림 판정(VoiceFitRule)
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
}
