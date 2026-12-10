using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Prototype
{
    // 지금 씬을 다시 불러온다. 씬을 넘어 남는 것(멈춤, 소리 크기, 통화 이벤트 구독)을 먼저 되돌린다.
    public class SceneReloader : ISceneReloader
    {
        readonly IGamePause pause;

        public SceneReloader(IGamePause pause)
        {
            this.pause = pause;
        }

        public void Reload()
        {
            pause.Set(false);
            AudioListener.volume = ProtoSettings.Master;
            CallEvents.ResetStatics();
            var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }
    }
}
