using System.Collections;

namespace Game.Prototype
{
    // 엔딩 하나의 사전 연출. 엔딩을 더할 때는 이것을 구현해 조립 지점의 목록에 넣는다.
    public interface IEndingIntro
    {
        // EndingId 의 값
        string Id { get; }
        // 엔딩이 끝난 뒤 1일차부터 다시 하는지(아니면 처음 화면으로)
        bool RestartsAtDayOne { get; }
        // 검은 화면이 덮이기 전의 연출
        IEnumerator Play();
    }
}
