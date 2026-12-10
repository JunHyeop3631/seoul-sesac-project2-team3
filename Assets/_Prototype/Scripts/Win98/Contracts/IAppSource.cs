using System.Collections.Generic;

namespace Game.Prototype
{
    // 데스크톱에 올릴 앱을 만들어 주는 쪽. 셸은 앱의 구체 타입을 모른다.
    public interface IAppSource
    {
        // 돌려주는 순서가 바탕화면 아이콘과 시작 메뉴의 순서다
        IReadOnlyList<ProtoApp> CreateApps();
    }
}
