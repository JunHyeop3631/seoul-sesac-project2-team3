using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Game.Prototype
{
    // 자리에 앉은 시점. W 로 고개를 들고 S 로 내린다(모니터 -> 책상 -> 천장 TV). Tab 은 모니터와 TV 사이를 바로 오간다.
    // 글자를 치는 중에는 키를 무시한다.
    public class DeskView : MonoBehaviour
    {
        public static DeskView I { get; private set; }

        public enum Pose { Monitor = 0, Desk = 1, Tv = 2 }

        public Camera cam;
        public Transform monitorPose, deskPose, tvPose;
        public float monitorFov = 50f, deskFov = 58f, tvFov = 30f;
        public Pose pose = Pose.Monitor;
        public float speed = 5f;

        [Header("흔들림")]
        public float breathe = 0.0025f;
        public float lookDegrees = 2.5f;

        Vector3 pos;
        Quaternion rot;
        float fov;

        // 총성 연출: 흔들림
        float shake;

        public void Kick(float amount) => shake = Mathf.Max(shake, amount);

        void Awake()
        {
            I = this;
            if (cam == null) cam = GetComponent<Camera>();
            // 법선이 0인 정점 등에서 생긴 NaN 픽셀을 블룸이 화면 크기 하얀 얼룩으로 번지게 하던 문제 방지
            var data = cam != null ? cam.GetComponent<UniversalAdditionalCameraData>() : null;
            if (data != null) data.stopNaN = true;
            Snap();
        }

        public void Set(Pose p, bool snap = false)
        {
            pose = p;
            if (snap) Snap();
        }

        void Snap()
        {
            var t = Target(out var f);
            pos = t.position;
            rot = t.rotation;
            fov = f;
            Apply(0f);
        }

        Transform Target(out float f)
        {
            switch (pose)
            {
                case Pose.Tv: f = tvFov; return tvPose;
                case Pose.Desk: f = deskFov; return deskPose;
                default: f = monitorFov; return monitorPose;
            }
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && !Win98Desktop.Typing)
            {
                if (kb.wKey.wasPressedThisFrame && pose < Pose.Tv) Change(pose + 1);
                if (kb.sKey.wasPressedThisFrame && pose > Pose.Monitor) Change(pose - 1);
                if (kb.tabKey.wasPressedThisFrame) Change(pose == Pose.Tv ? Pose.Monitor : Pose.Tv);
            }

            var t = Target(out var f);
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * speed);
            pos = Vector3.Lerp(pos, t.position, k);
            rot = Quaternion.Slerp(rot, t.rotation, k);
            fov = Mathf.Lerp(fov, f, k);

            if (MonitorScreen.I != null) MonitorScreen.I.inputEnabled = pose != Pose.Tv;
        }

        void Change(Pose p)
        {
            pose = p;
            ProtoSfx.Play("chair_creak", 0.25f);
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            shake = Mathf.Max(0f, shake - dt * 1.6f);
            Apply(Time.time);
        }

        void Apply(float time)
        {
            // 모니터를 볼 때는 화면 조준이 흔들리지 않게 거의 고정
            float sway = pose == Pose.Monitor ? 0.15f : 1f;
            var offset = new Vector3(Mathf.Sin(time * 0.9f) * 0.6f, Mathf.Sin(time * 1.3f), 0f) * breathe * sway;
            var look = Quaternion.identity;
            if (pose != Pose.Monitor && MonitorScreen.I != null)
            {
                var m = MonitorScreen.I.RealMouse();
                if (m != null && Screen.width > 0)
                {
                    var p = m.position.ReadValue();
                    float nx = Mathf.Clamp(p.x / Screen.width * 2f - 1f, -1f, 1f);
                    float ny = Mathf.Clamp(p.y / Screen.height * 2f - 1f, -1f, 1f);
                    look = Quaternion.Euler(-ny * lookDegrees, nx * lookDegrees * 1.6f, 0f);
                }
            }
            var finalRot = rot * look;
            if (shake > 0f)
            {
                float s = shake * shake;
                float t = Time.unscaledTime * 38f;
                offset += new Vector3(Mathf.PerlinNoise(t, 0.1f) - 0.5f, Mathf.PerlinNoise(0.3f, t) - 0.5f, 0f) * 0.05f * s;
                finalRot *= Quaternion.Euler((Mathf.PerlinNoise(t, 5.1f) - 0.5f) * 7f * s, (Mathf.PerlinNoise(9.3f, t) - 0.5f) * 7f * s, (Mathf.PerlinNoise(t, 13.7f) - 0.5f) * 4f * s);
            }
            transform.SetPositionAndRotation(pos + rot * offset, finalRot);
            if (cam != null) cam.fieldOfView = fov;
        }
    }
}
