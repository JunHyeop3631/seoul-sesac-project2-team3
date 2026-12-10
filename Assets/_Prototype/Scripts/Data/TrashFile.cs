using System;

namespace Game.Prototype
{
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
}
