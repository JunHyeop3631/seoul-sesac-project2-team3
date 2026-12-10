namespace Game.Prototype
{
    // 작업 표시줄 위 알림 풍선.
    public interface INotifier
    {
        void ShowBalloon(string title, string text, float seconds = 5f);
    }
}
