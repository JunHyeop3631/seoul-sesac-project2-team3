using System;
using System.Collections.Generic;

namespace Game.Prototype
{
    // 데스크톱을 보기만 하는 쪽: 어떤 앱이 있고, 어느 창에 초점이 있고, 무엇이 열렸는지.
    public interface IDesktopView
    {
        IReadOnlyList<ProtoApp> Apps { get; }
        Win98Window Focused { get; }
        event Action<ProtoApp> AppOpened;
    }
}
