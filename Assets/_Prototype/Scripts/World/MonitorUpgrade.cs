using UnityEngine;

namespace Game.Prototype
{
    // 2일차부터 15인치 CRT(4:3, 800x600)를 와이드 LCD(16:9, 1067x600)로 바꾼다.
    // 앱이 늘어 창을 빽빽하게 겹쳐야 하던 문제(플레이 피드백) 해결용. 씬 에셋은 건드리지 않고 실행 중에 바꾼다.
    public class MonitorUpgrade : MonoBehaviour
    {
        public const int FromDay = 2;
        public const int Width = 2134, Height = 1200;          // UI 좌표 1067x600 (uiScale 2)
        const float ScreenW = 0.46f, ScreenH = ScreenW * Height / Width, ScreenY = 0.24f, ScreenZ = -0.16f;

        public static bool Applied { get; private set; }
        public static RenderTexture Texture { get; private set; }

        Transform screen;
        Vector2 screenSize;
        Camera viewCam;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Applied = false; }

        public static bool Due => DayRecord.Day >= FromDay;

        // 씬이 시작될 때(Win98Desktop.Start) 부른다. 이미 바꿨으면 아무 일도 안 함.
        public static void Apply()
        {
            var ms = MonitorScreen.I;
            if (ms == null || ms.desktop == null) return;
            if (ms.GetComponentInParent<MonitorUpgrade>() != null || (ms.transform.parent != null && ms.transform.parent.parent != null && ms.transform.parent.parent.Find("WideLCD") != null)) { Applied = true; return; }

            var crt = ms.transform.parent;        // CRT 그룹
            var desk = crt.parent;
            var oldRenderer = ms.GetComponent<Renderer>();
            var canvas = ms.desktop.GetComponent<Canvas>();
            var uiCam = canvas != null ? canvas.worldCamera : null;
            if (uiCam == null || oldRenderer == null) return;

            // 새 렌더 텍스처. 캔버스(Screen Space - Camera)는 카메라 픽셀 크기를 따라 1067x600 으로 늘어난다.
            if (Texture == null)
            {
                Texture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                {
                    name = "MonitorWideRT", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, antiAliasing = 1, useMipMap = false,
                };
                Texture.Create();
            }
            uiCam.targetTexture = Texture;

            // LCD 본체: 외부 모델(CC0, Resources/Proto/Models/CREDITS.txt). 없으면 단순한 상자로 대신한다.
            var root = new GameObject("WideLCD").transform;
            root.SetParent(desk, false);
            root.localPosition = crt.localPosition + new Vector3(0, 0, -0.05f);
            root.localRotation = crt.localRotation;
            var up = root.gameObject.AddComponent<MonitorUpgrade>();

            float sw = ScreenW, sh = ScreenH, sy = ScreenY, sz = ScreenZ;
            var screenRot = Quaternion.identity;
            var prefab = Resources.Load<GameObject>("Proto/Models/WideMonitor");
            if (prefab != null && PlaceModel(prefab, root, out var rect))
            {
                sw = rect.width; sh = rect.height; sy = rect.center.y; sz = rect.center.z;
                // 쿼드 앞면은 -Z(로컬)를 향한다: forward = -화면 법선
                screenRot = Quaternion.LookRotation(-rect.normal, Vector3.up);
                Debug.Log($"[Proto] 모니터 모델 화면 {sw:0.000}x{sh:0.000}m, 중심 {rect.center}, 법선 {rect.normal}");
            }
            else BuildBoxes(root);

            // 화면: 평평한 사각형, 휘어짐과 관 테두리 없음
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Screen";
            quad.transform.SetParent(root, false);
            quad.transform.localPosition = new Vector3(0, sy, sz);
            quad.transform.localRotation = screenRot;
            quad.transform.localScale = new Vector3(sw, sh, 1f);
            var mat = new Material(oldRenderer.sharedMaterial) { name = "MonitorWide" };
            mat.SetTexture("_MainTex", Texture);
            mat.SetFloat("_Barrel", 0f);
            mat.SetVector("_Border", Vector4.zero);
            mat.SetFloat("_Corner", 0f);
            mat.SetFloat("_Edge", 0.0008f);
            mat.SetFloat("_Scan", 0.04f);
            mat.SetFloat("_Mask", 0.03f);
            mat.SetFloat("_Vignette", 0.18f);
            mat.SetFloat("_Flicker", 0f);
            mat.SetFloat("_TexelX", 1f / Width);
            quad.GetComponent<MeshRenderer>().sharedMaterial = mat;
            quad.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var col = quad.GetComponent<MeshCollider>();
            up.screen = quad.transform;
            up.screenSize = new Vector2(sw, sh);

            // CRT 숨기기. 포스트잇(오늘 목표)은 새 베젤 오른쪽 위로 옮겨 붙인다.
            var note = crt.Find("StickyNote");
            if (note != null)
            {
                note.SetParent(root, false);
                note.localPosition = new Vector3(sw / 2f - 0.03f, sy + sh / 2f + 0.045f, sz - 0.004f);
                note.localRotation = Quaternion.Euler(0, 0, -6);
            }
            foreach (var r in crt.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            foreach (var c in crt.GetComponentsInChildren<Collider>(true)) c.enabled = false;

            // 마우스 매핑: 평평한 화면이라 테두리·왜곡 없음
            ms.screenCollider = col;
            ms.resolution = new Vector2Int(Width, Height);
            ms.border = Vector2.zero;
            ms.barrel = 0f;

            if (DeskView.I != null) up.viewCam = DeskView.I.cam;
            up.FitPose();
            Applied = true;
            ms.desktop.RefreshIcons();
            Debug.Log("[Proto] 모니터 교체: 16:9 와이드 LCD (UI 1067x600)");
        }

        public struct ScreenRect { public float width, height; public Vector3 center, normal; }

        // 옛날식 검은 16:9 LCD 모델(CC BY 3.0, Resources/Proto/Models/CREDITS.txt).
        // 모델은 Body(검은 플라스틱), Trim(은색 띠·버튼·받침 윗면), ScreenMarker(화면 세 모서리 + 화면 앞 2cm 꼭짓점)로 되어 있다.
        static bool PlaceModel(GameObject prefab, Transform root, out ScreenRect rect)
        {
            rect = default;
            var inst = Object.Instantiate(prefab, root, false);
            inst.name = "Model";
            MeshFilter marker = null;
            var parts = new System.Collections.Generic.List<MeshFilter>();
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.name.StartsWith("ScreenMarker")) marker = mf;
                else parts.Add(mf);
            }
            if (marker == null || parts.Count == 0 || !marker.sharedMesh.isReadable) { Object.Destroy(inst); return false; }
            var mr = marker.GetComponent<MeshRenderer>();
            if (mr != null) Object.Destroy(mr);

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var black = new Material(lit) { name = "LcdBlackPlastic" };
            black.SetColor("_BaseColor", new Color(0.035f, 0.035f, 0.038f));
            black.SetFloat("_Smoothness", 0.62f);
            var trim = new Material(lit) { name = "LcdSilverTrim" };
            trim.SetColor("_BaseColor", new Color(0.55f, 0.56f, 0.58f));
            trim.SetFloat("_Metallic", 0.6f);
            trim.SetFloat("_Smoothness", 0.5f);
            foreach (var mf in parts)
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null) continue;
                var m = mf.name.StartsWith("Trim") ? trim : black;
                var arr = new Material[Mathf.Max(1, mf.sharedMesh.subMeshCount)];
                for (int i = 0; i < arr.Length; i++) arr[i] = m;
                r.sharedMaterials = arr;
            }

            // 크기(가로 0.50m)와 원점(바닥 가운데)
            Vector3 mn = Vector3.positiveInfinity, mx = Vector3.negativeInfinity;
            void Bounds()
            {
                mn = Vector3.positiveInfinity; mx = Vector3.negativeInfinity;
                foreach (var mf in parts)
                {
                    var m = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                    foreach (var v in mf.sharedMesh.vertices) { var q = m.MultiplyPoint3x4(v); mn = Vector3.Min(mn, q); mx = Vector3.Max(mx, q); }
                }
            }
            Bounds();
            float wide = Mathf.Max(mx.x - mn.x, mx.z - mn.z);
            if (wide < 1e-4f) { Object.Destroy(inst); return false; }
            float k = 0.50f / wide;
            inst.transform.localScale *= k;
            Bounds();
            inst.transform.localPosition -= new Vector3((mn.x + mx.x) / 2f, mn.y, (mn.z + mx.z) / 2f);

            for (int pass = 0; pass < 2; pass++)
            {
                var m = root.worldToLocalMatrix * marker.transform.localToWorldMatrix;
                var vs = marker.sharedMesh.vertices;
                if (vs.Length < 4) { Object.Destroy(inst); return false; }
                var pts = new Vector3[vs.Length];
                for (int i = 0; i < vs.Length; i++) pts[i] = m.MultiplyPoint3x4(vs[i]);
                // 꼭짓점: 나머지 점들과의 거리 합이 가장 작은 점(화면 가운데 앞)
                int apex = 0; float bestSum = float.MaxValue;
                for (int i = 0; i < pts.Length; i++)
                {
                    float sum = 0f;
                    for (int j = 0; j < pts.Length; j++) sum += Vector3.Distance(pts[i], pts[j]);
                    if (sum < bestSum) { bestSum = sum; apex = i; }
                }
                Vector3 cmn = Vector3.positiveInfinity, cmx = Vector3.negativeInfinity;
                for (int i = 0; i < pts.Length; i++) if (i != apex) { cmn = Vector3.Min(cmn, pts[i]); cmx = Vector3.Max(cmx, pts[i]); }
                var center = (cmn + cmx) * 0.5f;
                var normal = (pts[apex] - center).normalized;
                // 화면은 보는 사람 쪽(-Z)을 향해야 한다
                if (normal.z > 0f && pass == 0) { inst.transform.RotateAround(root.position, root.up, 180f); continue; }
                rect.normal = normal;
                rect.width = (cmx.x - cmn.x) - 0.0004f;   // 화면 면에 꽉 맞게(둘레 0.2mm)
                rect.height = rect.width * Height / Width;
                rect.center = center + normal * 0.0008f;
                return rect.width > 0.1f;
            }
            return false;
        }

        static void BuildBoxes(Transform root)
        {
            var plastic = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            plastic.SetColor("_BaseColor", new Color(0.075f, 0.078f, 0.085f));
            plastic.SetFloat("_Smoothness", 0.42f);
            Box(root, "Bezel", new Vector3(ScreenW + 0.022f, ScreenH + 0.03f, 0.022f), new Vector3(0, ScreenY - 0.003f, ScreenZ + 0.0115f), plastic);
            Box(root, "Back", new Vector3(ScreenW - 0.08f, ScreenH - 0.06f, 0.03f), new Vector3(0, ScreenY, ScreenZ + 0.035f), plastic);
            Box(root, "Neck", new Vector3(0.05f, ScreenY - ScreenH / 2f + 0.02f, 0.02f), new Vector3(0, (ScreenY - ScreenH / 2f) / 2f + 0.005f, ScreenZ + 0.055f), plastic);
            Box(root, "Foot", new Vector3(0.22f, 0.012f, 0.16f), new Vector3(0, 0.006f, ScreenZ + 0.05f), plastic);
        }

        static GameObject Box(Transform parent, string name, Vector3 size, Vector3 pos, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        void LateUpdate() => FitPose();

        // 모니터 시점이 화면 전체(조금 여유)를 담도록 거리를 맞춘다. 창 비율이 바뀌어도 따라간다.
        void FitPose()
        {
            var view = DeskView.I;
            if (view == null || view.monitorPose == null || screen == null) return;
            var cam = viewCam != null ? viewCam : view.cam;
            // 자동 캡처는 1920x1080 으로 찍는다
            float aspect = Application.isBatchMode || cam == null || cam.aspect < 0.1f ? 16f / 9f : cam.aspect;
            float tanV = Mathf.Tan(view.monitorFov * 0.5f * Mathf.Deg2Rad);
            const float margin = 1.05f;
            float d = Mathf.Max(screenSize.y * 0.5f * margin / tanV, screenSize.x * 0.5f * margin / (tanV * aspect));
            var center = screen.position;
            var fwd = screen.forward;    // 쿼드 앞면은 -Z 를 향하고, 보는 사람은 -Z 쪽에 있다
            view.monitorPose.position = center - fwd * d;
            view.monitorPose.rotation = Quaternion.LookRotation(fwd, Vector3.up);
        }
    }
}
