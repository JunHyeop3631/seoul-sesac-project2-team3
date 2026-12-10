namespace Game.Prototype
{
    // 천장 TV 에 공지와 속보를 띄우는 쪽.
    public interface ITvBoard
    {
        // 실장님 공지, 사내 방송(메인 6-8, 6-9)
        void Notice(string title, string text);
        // 속보: 자막 맨 앞에 끼워 넣고 공지로도 띄운다
        void Breaking(string text);
    }
}
