using UnityEngine;

namespace Game.Net
{
    /// <summary>백그라운드에서 온 결과를 매 프레임 메인 스레드에서 꺼내 실행한다.</summary>
    public sealed class MainThreadPump : MonoBehaviour
    {
        public MainThreadQueue Queue { get; } = new MainThreadQueue();

        void Update()
        {
            Queue.Drain();
        }
    }
}
