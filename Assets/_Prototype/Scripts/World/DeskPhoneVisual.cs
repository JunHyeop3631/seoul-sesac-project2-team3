using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Prototype
{
    // 책상 전화기: 거는 동안 빨간 불이 깜빡이고, 통화 중에는 수화기가 들려 있다.
    public class DeskPhoneVisual : MonoBehaviour
    {
        public Renderer led;
        public Transform handset;
        public Vector3 liftedOffset = new Vector3(-0.05f, 0.12f, -0.18f);
        public Vector3 liftedEuler = new Vector3(-35f, 25f, 10f);

        Vector3 restPos;
        Quaternion restRot;
        CallPhase phase;
        float lift;
        MaterialPropertyBlock block;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            if (handset) { restPos = handset.localPosition; restRot = handset.localRotation; }
            block = new MaterialPropertyBlock();
        }

        void OnEnable() => CallEvents.PhaseChanged += OnPhase;
        void OnDisable() => CallEvents.PhaseChanged -= OnPhase;
        void OnPhase(CallPhase p) => phase = p;

        void Update()
        {
            bool off = phase == CallPhase.Ringing || phase == CallPhase.InCall;
            lift = Mathf.MoveTowards(lift, off ? 1f : 0f, Time.deltaTime * 4f);
            if (handset)
            {
                float e = lift * lift * (3f - 2f * lift);
                handset.localPosition = restPos + liftedOffset * e;
                handset.localRotation = restRot * Quaternion.Euler(liftedEuler * e);
            }
            if (led)
            {
                float on = phase == CallPhase.Ringing ? (Mathf.Repeat(Time.time, 0.6f) < 0.3f ? 1f : 0f)
                         : phase == CallPhase.InCall ? 1f : 0.05f;
                led.GetPropertyBlock(block);
                block.SetColor(EmissionId, new Color(1f, 0.08f, 0.04f) * (on * 6f));
                led.SetPropertyBlock(block);
            }
        }
    }
}
