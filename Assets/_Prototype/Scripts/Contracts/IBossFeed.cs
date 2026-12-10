using System;
using System.Collections.Generic;

namespace Game.Prototype
{
    // 실장님과의 대화 기록. 메신저 창과 알림음이 본다.
    public interface IBossFeed
    {
        IReadOnlyList<BossMessage> Log { get; }
        event Action<BossMessage> Posted;
        void Post(string text, bool fromBoss = true);
    }
}
