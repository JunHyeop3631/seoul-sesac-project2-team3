using System;

namespace Game.Prototype
{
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
}
