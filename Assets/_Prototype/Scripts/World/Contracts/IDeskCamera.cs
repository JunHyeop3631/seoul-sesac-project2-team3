using UnityEngine;

namespace Game.Prototype
{
    // 자리에 앉은 시점을 보고 움직이는 쪽.
    public interface IDeskCamera
    {
        // 모니터를 가까이 보고 있는지
        bool AtMonitor { get; }
        // 앉은 자리의 위치와 방향(소리가 날 곳을 잡을 때 쓴다)
        Transform Seat { get; }
        // 화면을 흔든다(총성, 끌려 나갈 때)
        void Kick(float amount);
        // 천장 TV 쪽으로 시점을 돌린다
        void LookAtTv();
        // 마우스를 따라 시점이 도는 폭(도)
        void SetLookDegrees(float degrees);
    }
}
