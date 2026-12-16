using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace Game.Prototype
{
    // 자리에 앉은 시점. 하루는 책상 전체가 보이는 시점에서 시작한다.
    // W 고개 들기, S 고개 내리기: 모니터, 책상, 천장 TV 순서. Tab 은 천장 TV 를 보고 다시 누르면 모니터로 돌아온다.
    // 글자를 치는 중에는 키를 무시한다.
    public class DeskView : MonoBehaviour, IDeskCamera
    {
        public static DeskView I { get; private set; }

        public enum Pose { Monitor = 0, Desk = 1, Tv = 2 }

        public Camera cam;
        public Transform monitorPose, deskPose, tvPose;
        public float monitorFov = 50f, deskFov = 58f, tvFov = 30f;
        public Pose pose = Pose.Desk;
        public float speed = 5f;

        [Header("흔들림")]
        public float breathe = 0.0025f;
        public float lookDegrees = 2.5f;

        Vector3 pos;
        Quaternion rot;
        float fov;

        // 총성 연출: 흔들림
        float shake;

        MonitorScreen monitor;
        ICallStatus calls;
        IFrontEndState front;
        IEndingTrigger endings;

        // 조립 지점이 Awake 전에 부른다
        public void Bind(MonitorScreen monitor, ICallStatus calls, IFrontEndState front, IEndingTrigger endings)
        {
            this.monitor = monitor;
            this.calls = calls;
            this.front = front;
            this.endings = endings;
        }

        public void Kick(float amount) => shake = Mathf.Max(shake, amount);

        bool IDeskCamera.AtMonitor => pose == Pose.Monitor;
        Transform IDeskCamera.Seat => transform;
        void IDeskCamera.LookAtTv() => Set(Pose.Tv);
        void IDeskCamera.SetLookDegrees(float degrees) => lookDegrees = degrees;

        void Awake()
        {
            I = this;
            if (cam == null) cam = GetComponent<Camera>();
            // 법선이 0인 정점 등에서 생긴 NaN 픽셀을 블룸이 화면 크기 하얀 얼룩으로 번지게 하던 문제 방지
            var data = cam != null ? cam.GetComponent<UniversalAdditionalCameraData>() : null;
            if (data != null) data.stopNaN = true;
            pose = Pose.Desk;   // 씬에 저장된 값과 상관없이 책상 시점에서 시작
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

        // 타이틀이나 오프닝이 떠 있는지
        bool Blocked => front != null && front.Blocking;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && !Win98Desktop.Typing && !Blocked && !DevMenu.Visible)
            {
                // W 는 고개를 들고 S 는 내린다: 모니터, 책상, 천장 TV 순서(메인 6-11). 끝에서는 더 가지 않는다
                bool w = kb.wKey.wasPressedThisFrame, s = kb.sKey.wasPressedThisFrame;
                if (w && pose != Pose.Tv) Change(pose + 1);
                if (s && pose != Pose.Monitor) Change(pose - 1);
                if (w || s) zoomLearned = true;
                if (kb.tabKey.wasPressedThisFrame) Change(pose == Pose.Tv ? Pose.Monitor : Pose.Tv);
            }
            UpdateHint();

            var t = Target(out var f);
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * speed);
            pos = Vector3.Lerp(pos, t.position, k);
            rot = Quaternion.Slerp(rot, t.rotation, k);
            fov = Mathf.Lerp(fov, f, k);

            if (monitor != null) monitor.inputEnabled = pose != Pose.Tv;
        }

        // ---------- 조작 안내 ----------
        // 처음 W/S 를 누를 때까지 화면 아래에 띄운다(게임을 켤 때마다 한 번)
        static bool zoomLearned;
        CanvasGroup hint;

        void UpdateHint()
        {
            if (hint == null)
            {
                if (zoomLearned || Win98.Font == null) return;
                BuildHint();
            }
            bool busy = calls != null && calls.Busy;
            bool show = !zoomLearned && !Blocked && !endings.Running && !busy;
            hint.alpha = Mathf.MoveTowards(hint.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * (show ? 1.5f : 3f));
            if (zoomLearned && hint.alpha <= 0f) { Destroy(hint.transform.root.gameObject); hint = null; }
        }

        void BuildHint()
        {
            var go = new GameObject("ZoomHint", typeof(Canvas), typeof(CanvasScaler));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 900;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 1f;
            var box = Win98.Panel(go.transform, "Box", null, new Color(0f, 0f, 0f, 0.55f));
            box.raycastTarget = false;
            var r = box.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0f);
            r.anchoredPosition = new Vector2(0f, 26f);
            r.sizeDelta = new Vector2(250f, 34f);
            var t = Win98.Label(box.transform, "W / S   고개 들기 / 내리기", 16, new Color(0.92f, 0.94f, 0.9f), false, TextAlignmentOptions.Center);
            t.rectTransform.Fill();
            hint = box.gameObject.AddComponent<CanvasGroup>();
            hint.alpha = 0f;
            hint.blocksRaycasts = false;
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
            // 모니터가 깨어난 뒤에만 마우스를 본다(이 시점의 Awake 가 먼저 돌면 첫 자세는 정면이다)
            if (pose != Pose.Monitor && monitor != null && monitor.Ready)
            {
                var m = monitor.RealMouse();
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
