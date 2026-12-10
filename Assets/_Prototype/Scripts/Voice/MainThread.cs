using System;
using System.Collections.Concurrent;
using UnityEngine;

namespace Game.Prototype.Voice
{
    // 백그라운드 스레드에서 받은 결과를 게임(메인 스레드)으로 넘긴다.
    public class MainThread : MonoBehaviour
    {
        static readonly ConcurrentQueue<Action> queue = new ConcurrentQueue<Action>();
        static MainThread inst;

        public static void Ensure()
        {
            if (inst != null) return;
            var go = new GameObject("VoiceMainThread");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<MainThread>();
        }

        public static void Post(Action a) => queue.Enqueue(a);

        void Update()
        {
            while (queue.TryDequeue(out var a))
            {
                try { a(); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }
    }
}
