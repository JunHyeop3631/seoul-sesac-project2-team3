using UnityEngine;

namespace Game.Prototype
{
    // 동료 자리.
    public interface ICoworkerSeats
    {
        // 처분되거나 사라진 동료의 자리를 비운다
        void HideSeat(string name);
        // 그 동료의 머리 위치. 못 찾으면 null
        Transform Head(string name);
    }
}
