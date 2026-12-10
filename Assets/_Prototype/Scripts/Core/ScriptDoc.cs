using System;

namespace Game.Prototype
{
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
}
