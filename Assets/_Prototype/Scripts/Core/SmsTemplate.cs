using System;

namespace Game.Prototype
{
    [Serializable]
    public class SmsTemplate
    {
        public string id;
        public string label;
        public string text;
        public float clickRate;      // 대량 발송 클릭률(0~1)
        public bool refund;          // 환급 사칭 타깃에게 먹히는 문구
    }
}
