using System;

namespace Game.Prototype
{
    // 날짜 표에 따라 열리는 앱(서브 1장).
    public interface IUnlocks
    {
        // 하루 중에 새 앱이 열림(감시 로그)
        event Action Unlocked;
        bool AppUnlocked(string id);
        void NotifyUnlocked();
    }
}
