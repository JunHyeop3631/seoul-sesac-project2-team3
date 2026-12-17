using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;

namespace Game.Prototype
{
    // 3D 모니터 화면을 마우스로 쓰게 한다.
    // 실제 마우스 위치로 화면 메시를 레이캐스트하고, 셰이더와 같은 왜곡을 거쳐 렌더 텍스처 좌표로 바꾼 다음
    // 'Monitor' 용도의 가상 마우스에 넣는다. UI 입력 모듈은 그 가상 마우스만 듣는다.
    public class MonitorScreen : MonoBehaviour
    {
        public static MonitorScreen I { get; private set; }

        public Camera viewCamera;
        public Collider screenCollider;
        public Win98Desktop desktop;
        public Vector2Int resolution = new Vector2Int(1600, 1200);
        [Tooltip("캔버스 scaleFactor. UI 좌표는 resolution / uiScale (800x600) 기준")]
        public float uiScale = 2f;
        [Tooltip("화면 셰이더의 _Border 와 같아야 한다 (유리 둘레 중 영상이 없는 부분, uv 비율)")]
        public Vector2 border = new Vector2(0.04f, 0.047f);
        [Tooltip("화면 셰이더의 _Barrel 과 같아야 한다")]
        public float barrel = 0.03f;

        public bool inputEnabled = true;
        // Awake 가 돌았는지. 그 전에는 시점이 마우스를 따라 돌지 않는다
        public bool Ready { get; private set; }
        public bool Hovering { get; private set; }
        public Vector2 Pixel { get; private set; }

        // 캡처 스크립트가 커서를 원하는 곳에 그릴 때 쓴다 (UI 좌표, 800x600 기준)
        public Vector2? forcedPixel;

        Mouse virtualMouse, realMouse;
        bool held;
        Vector2 lastPixel;
        ICallStatus calls;
        IFrontEndState front;

        // 조립 지점이 Awake 전에 부른다
        public void Bind(ICallStatus calls, IFrontEndState front)
        {
            this.calls = calls;
            this.front = front;
        }

        // CRT 영상 둘레의 검은 관 테두리. 두꺼우면 화면과 베젤 사이가 빈 것처럼 보여 얇게 줄임(QA 피드백)
        public static readonly Vector2 CrtBorder = new Vector2(0.004f, 0.005f);

        void Awake()
        {
            I = this;
            Ready = true;
            if (border.x > CrtBorder.x)
            {
                border = CrtBorder;
                var r = GetComponent<Renderer>();
                if (r != null)
                {
                    r.material.SetVector("_Border", new Vector4(CrtBorder.x, CrtBorder.y, 0, 0));
                    r.material.SetFloat("_Corner", 0.02f);
                }
            }
            AddBacking();
            SetupEventSystem();
        }

        // CRT 화면 메시와 베젤 안쪽 사이에 1~2픽셀 틈이 있어 좌우 가장자리로 모니터 뒤가 비쳤다(플레이 피드백).
        // 화면 바로 뒤에 베젤 구멍보다 큰 검은 판을 대서 틈으로는 검은색만 보이게 한다.
        void AddBacking()
        {
            var mf = GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || transform.Find("ScreenBacking") != null) return;
            var b = mf.sharedMesh.bounds;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "ScreenBacking";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(b.center.x, b.center.y, b.max.z + 0.002f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(b.size.x + 0.04f, b.size.y + 0.04f, 1f);
            // Unlit 은 쓰는 머티리얼이 없어 빌드에서 빠진다(Shader.Find 가 null 이라 Awake 가 멈춤). 빌드에 들어가는 Lit 을 쓴다
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "ScreenBacking" };
            mat.SetColor("_BaseColor", Color.black);
            mat.SetFloat("_Smoothness", 0f);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void OnEnable()
        {
            virtualMouse = InputSystem.AddDevice<Mouse>("MonitorMouse");
            InputSystem.SetDeviceUsage(virtualMouse, "Monitor");
            InputSystem.onAfterUpdate += AfterInputUpdate;
        }

        void OnDisable()
        {
            InputSystem.onAfterUpdate -= AfterInputUpdate;
            if (virtualMouse != null && virtualMouse.added) InputSystem.RemoveDevice(virtualMouse);
            virtualMouse = null;
            Cursor.visible = true;
        }

        void SetupEventSystem()
        {
            var es = FindAnyObjectByType<EventSystem>();
            if (es != null) Destroy(es.gameObject);

            var go = new GameObject("EventSystem (Monitor)");
            go.SetActive(false);
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();

            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "MonitorUIActions";
            var map = asset.AddActionMap("UI");
            var point = map.AddAction("Point", InputActionType.PassThrough, "<Mouse>{Monitor}/position", expectedControlLayout: "Vector2");
            var click = map.AddAction("Click", InputActionType.PassThrough, "<Mouse>{Monitor}/leftButton", expectedControlLayout: "Button");
            var scroll = map.AddAction("ScrollWheel", InputActionType.PassThrough, "<Mouse>{Monitor}/scroll", expectedControlLayout: "Vector2");

            module.actionsAsset = asset;
            module.point = InputActionReference.Create(point);
            module.leftClick = InputActionReference.Create(click);
            module.scrollWheel = InputActionReference.Create(scroll);
            module.move = null;
            module.submit = null;
            module.cancel = null;
            module.rightClick = null;
            module.middleClick = null;
            module.trackedDevicePosition = null;
            module.trackedDeviceOrientation = null;
            module.deselectOnBackgroundClick = true;
            go.SetActive(true);
            asset.Enable();
        }

        public Mouse RealMouse()
        {
            if (realMouse != null && realMouse.added) return realMouse;
            realMouse = null;
            foreach (var d in InputSystem.devices)
                if (d is Mouse m && m != virtualMouse) { realMouse = m; break; }
            return realMouse;
        }

        public static Vector2 Distort(Vector2 uv, float k)
        {
            var c = uv * 2f - Vector2.one;
            c *= (1f + k * Vector2.Dot(c, c)) / (1f + k);
            return c * 0.5f + new Vector2(0.5f, 0.5f);
        }

        void AfterInputUpdate()
        {
            if (!Application.isPlaying || virtualMouse == null) return;
            if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;

            var real = RealMouse();
            bool hit = false;
            Vector2 pixel = lastPixel;
            bool press = false;
            Vector2 scroll = Vector2.zero;

            if (forcedPixel.HasValue)
            {
                hit = true;
                pixel = forcedPixel.Value * uiScale;
            }
            else if (real != null && front != null && front.OverlayPointer)
            {
                // 타이틀·일시정지·설정은 화면 위 오버레이라 실제 마우스 화면 좌표를 그대로 넘긴다(모니터 좌표로 바꾸면 클릭이 엉뚱한 곳에 감)
                pixel = real.position.ReadValue();
                press = real.leftButton.isPressed;
                held = false;
                scroll = real.scroll.ReadValue();
            }
            else if (real != null && inputEnabled && viewCamera != null && screenCollider != null)
            {
                var ray = viewCamera.ScreenPointToRay(real.position.ReadValue());
                if (screenCollider.Raycast(ray, out var h, 20f))
                {
                    var g = h.textureCoord;
                    var pu = new Vector2((g.x - border.x) / (1f - 2f * border.x), (g.y - border.y) / (1f - 2f * border.y));
                    var uv = Distort(pu, barrel);
                    if (uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f)
                    {
                        hit = true;
                        pixel = new Vector2(uv.x * resolution.x, uv.y * resolution.y);
                    }
                }
                bool down = real.leftButton.isPressed;
                press = down && (hit || held);
                held = press;
                if (hit) scroll = real.scroll.ReadValue();
            }
            else held = false;

            Hovering = hit;
            Pixel = pixel;

            virtualMouse.CopyState<MouseState>(out var state);
            state.position = pixel;
            state.delta = pixel - lastPixel;
            state.scroll = scroll;
            state = state.WithButton(MouseButton.Left, press);
            InputState.Change(virtualMouse, state);
            lastPixel = pixel;
        }

        void LateUpdate()
        {
            bool busy = calls != null && calls.Busy;
            if (desktop != null) desktop.SetCursor(Pixel / uiScale, Hovering, busy);
            if (!forcedPixel.HasValue) Cursor.visible = !Hovering;
        }
    }
}
