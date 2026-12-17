using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Game.Prototype
{
    // 실장님 모델: 순찰 발소리가 나는 자리를 따라 걷고, 다 가면 서 있는다
    public class BossWalker : MonoBehaviour
    {
        const string Model = "Proto/Characters/head animation";
        // walk 클립을 원래 속도로 틀 때 발이 미끄러지지 않는 이동 속도(m/s). 보폭 0.72m, 한 바퀴 1.13초에 두 걸음
        const float StrideSpeed = 1.3f;

        AnimationClip walk, idle;
        PlayableGraph graph;
        AnimationClipPlayable playing;
        Vector3 from, to;
        Vector3? face;
        float seconds, t;

        // 모델 파일이 없으면 null 을 돌려준다(발소리만 난다)
        public static BossWalker Spawn()
        {
            var prefab = Resources.Load<GameObject>(Model);
            if (prefab == null) return null;
            var w = Instantiate(prefab).AddComponent<BossWalker>();
            w.name = "BossWalker";
            foreach (var c in Resources.LoadAll<AnimationClip>(Model))
            {
                if (c.name == "walk") w.walk = c;
                else if (c.name == "idle") w.idle = c;
            }
            return w;
        }

        // 발소리는 눈높이에서 나지만 모델은 바닥(y 0)에 세운다. face 를 주면 다 가서 그쪽으로 돌아선다
        public void Walk(Vector3 from, Vector3 to, float seconds, Vector3? face = null)
        {
            from.y = to.y = 0f;
            this.from = from;
            this.to = to;
            this.seconds = seconds;
            this.face = face;
            t = 0f;
            transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            Play(walk, Vector3.Distance(from, to) / seconds / StrideSpeed);
        }

        void Update()
        {
            // 클립이 반복 설정이 아니라서 끝나면 처음으로 돌린다
            if (graph.IsValid() && playing.GetTime() >= playing.GetAnimationClip().length) playing.SetTime(0);
            if (t >= seconds)
            {
                if (face.HasValue)
                {
                    var look = face.Value - transform.position;
                    look.y = 0f;
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(look), 360f * Time.deltaTime);
                }
                return;
            }
            t += Time.deltaTime;
            transform.position = Vector3.Lerp(from, to, t / seconds);
            if (t >= seconds) Play(idle, 1f);
        }

        void Play(AnimationClip clip, float speed)
        {
            if (graph.IsValid()) graph.Destroy();
            if (clip == null) return;
            var animator = GetComponent<Animator>();
            if (animator == null) animator = gameObject.AddComponent<Animator>();
            playing = AnimationPlayableUtilities.PlayClip(animator, clip, out graph);
            playing.SetSpeed(speed);
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
