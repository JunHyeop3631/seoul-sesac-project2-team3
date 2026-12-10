using System;

namespace Game.Prototype
{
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
}
