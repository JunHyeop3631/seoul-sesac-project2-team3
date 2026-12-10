using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Prototype.Editor
{
    using static SceneAssets;
    using static SceneParts;

    // 키보드와 케이블.
    public static class KeyboardBuilder
    {
        // ------------------------------------------------------------ 키보드와 마우스 (90년대 베이지 104키, 볼 마우스)

        const float KeyU = 0.019f, KbW = 0.462f, KbD = 0.178f, KbFrontH = 0.016f, KbBackH = 0.034f;
        static float KbSlope => Mathf.Atan2(KbBackH - KbFrontH, KbD) * Mathf.Rad2Deg;
        static float KbTop(float z) => Mathf.Lerp(KbFrontH, KbBackH, (z + KbD / 2) / KbD);

        struct KeyDef { public float x, z, w, d; public bool mod; public string a, b; }

        // 키 배열. x 는 왼쪽 끝 기준 u, z 는 키보드 중심 기준 미터(+Z 가 모니터 쪽).
        static List<KeyDef> KeyLayout()
        {
            var list = new List<KeyDef>();
            float x0 = -23f * KeyU / 2f;
            float zF = 0.062f, z1 = zF - 1.4f * KeyU, z2 = z1 - KeyU, z3 = z2 - KeyU, z4 = z3 - KeyU, z5 = z4 - KeyU;
            void K(float u, float z, float w, string a, bool mod = false, string b = null, float d = 1f, float zOff = 0f)
                => list.Add(new KeyDef { x = x0 + (u + w / 2f) * KeyU, z = z + zOff, w = w, d = d, mod = mod, a = a, b = b });

            // 펑션 줄
            K(0, zF, 1, "Esc", true);
            for (int i = 0; i < 4; i++) K(2 + i, zF, 1, "F" + (i + 1));
            for (int i = 0; i < 4; i++) K(6.5f + i, zF, 1, "F" + (i + 5));
            for (int i = 0; i < 4; i++) K(11 + i, zF, 1, "F" + (i + 9));
            K(15.5f, zF, 1, "Prt", true); K(16.5f, zF, 1, "Scr", true); K(17.5f, zF, 1, "Pau", true);

            // 숫자 줄
            string[] num = { "`", "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=" };
            for (int i = 0; i < num.Length; i++) K(i, z1, 1, num[i]);
            K(13, z1, 2, "Back", true);
            // 윗줄
            K(0, z2, 1.5f, "Tab", true);
            string[] q = { "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "[", "]" };
            string[] qh = { "ㅂ", "ㅈ", "ㄷ", "ㄱ", "ㅅ", "ㅛ", "ㅕ", "ㅑ", "ㅐ", "ㅔ", null, null };
            for (int i = 0; i < q.Length; i++) K(1.5f + i, z2, 1, q[i], false, qh[i]);
            K(13.5f, z2, 1.5f, "\\", false);
            // 가운데 줄
            K(0, z3, 1.75f, "Caps", true);
            string[] a = { "A", "S", "D", "F", "G", "H", "J", "K", "L", ";", "'" };
            string[] ah = { "ㅁ", "ㄴ", "ㅇ", "ㄹ", "ㅎ", "ㅗ", "ㅓ", "ㅏ", "ㅣ", null, null };
            for (int i = 0; i < a.Length; i++) K(1.75f + i, z3, 1, a[i], false, ah[i]);
            K(12.75f, z3, 2.25f, "Enter", true);
            // 아랫줄
            K(0, z4, 2.25f, "Shift", true);
            string[] zr = { "Z", "X", "C", "V", "B", "N", "M", ",", ".", "/" };
            string[] zh = { "ㅋ", "ㅌ", "ㅊ", "ㅍ", "ㅠ", "ㅜ", "ㅡ", null, null, null };
            for (int i = 0; i < zr.Length; i++) K(2.25f + i, z4, 1, zr[i], false, zh[i]);
            K(12.25f, z4, 2.75f, "Shift", true);
            // 맨 아랫줄
            float u = 0;
            foreach (var (w, l) in new[] { (1.25f, "Ctrl"), (1.25f, "Win"), (1.25f, "Alt"), (6.25f, ""), (1.25f, "한/영"), (1.25f, "Win"), (1.25f, "Menu"), (1.25f, "한자") })
            {
                K(u, z5, w, l, l != "");
                u += w;
            }
            // 편집키와 방향키
            K(15.5f, z1, 1, "Ins", true); K(16.5f, z1, 1, "Home", true); K(17.5f, z1, 1, "PgUp", true);
            K(15.5f, z2, 1, "Del", true); K(16.5f, z2, 1, "End", true); K(17.5f, z2, 1, "PgDn", true);
            K(16.5f, z4, 1, "↑", true);
            K(15.5f, z5, 1, "←", true); K(16.5f, z5, 1, "↓", true); K(17.5f, z5, 1, "→", true);
            // 숫자 패드
            K(19, z1, 1, "Num", true); K(20, z1, 1, "/", true); K(21, z1, 1, "*", true); K(22, z1, 1, "-", true);
            K(19, z2, 1, "7"); K(20, z2, 1, "8"); K(21, z2, 1, "9");
            K(22, z2, 1, "+", true, null, 2f, -KeyU / 2f);
            K(19, z3, 1, "4"); K(20, z3, 1, "5"); K(21, z3, 1, "6");
            K(19, z4, 1, "1"); K(20, z4, 1, "2"); K(21, z4, 1, "3");
            K(22, z4, 1, "Ent", true, null, 2f, -KeyU / 2f);
            K(19, z5, 2, "0"); K(21, z5, 1, ".");
            return list;
        }

        // 위가 좁고 살짝 뒤로 치우친 키캡 하나 (바닥이 y=0)
        static Mesh KeyCap(float w, float d)
        {
            float bw = w * KeyU - 0.0018f, bd = d * KeyU - 0.0018f, h = 0.0085f;
            var f = MeshKit.Frustum(new Vector2(bw, bd), new Vector2(bw - 0.0042f, bd - 0.0048f), h, new Vector2(0, -0.0006f), "Cap");
            return MeshKit.Combine(new[] { (f, Matrix4x4.Rotate(Quaternion.Euler(-90, 0, 0))) }, "Cap");
        }

        static Mesh KeysMesh(bool mod)
        {
            var parts = new List<(Mesh, Matrix4x4)>();
            var capCache = new Dictionary<string, Mesh>();
            var tilt = Quaternion.Euler(-KbSlope, 0, 0);
            foreach (var k in KeyLayout())
            {
                if (k.mod != mod) continue;
                string ck = k.w + "x" + k.d;
                if (!capCache.TryGetValue(ck, out var cap)) capCache[ck] = cap = KeyCap(k.w, k.d);
                parts.Add((cap, Matrix4x4.TRS(new Vector3(k.x, KbTop(k.z) + 0.0012f, k.z), tilt, Vector3.one)));
            }
            return MeshKit.Combine(parts, mod ? "KeysMod" : "KeysAlpha");
        }

        static Mesh KeyboardBody()
            => WedgeBody(KbW, KbD, KbFrontH, KbBackH, 0.016f, "KeyboardBody");

        // 바닥은 평평하고 윗면은 뒤(+Z)로 갈수록 높아지는 둥근 상자. 모서리는 살짝 굴린다.
        internal static Mesh WedgeBody(float w, float d, float hF, float hB, float r, string name)
        {
            float Top(float z) => Mathf.Lerp(hF, hB, (z + d / 2) / d);
            Vector3[] Ring(float rw, float rd, float rr, System.Func<float, float> y)
            {
                var pts = MeshKit.RoundRect(rw, rd, rr, 0, 0, 0, 6);
                for (int i = 0; i < pts.Length; i++) pts[i] = new Vector3(pts[i].x, y(pts[i].y), pts[i].y);
                return pts;
            }
            float slope = Mathf.Atan2(hB - hF, d) * Mathf.Rad2Deg;
            var slopeN = Quaternion.Euler(-slope, 0, 0) * Vector3.up;
            return MeshKit.Loft(new[]
            {
                Ring(w - 0.008f, d - 0.008f, r - 0.004f, z => 0f),
                Ring(w, d, r, z => 0.004f),
                Ring(w, d, r, z => Top(z) - 0.004f),
                Ring(w - 0.003f, d - 0.003f, r - 0.0015f, z => Top(z) - 0.0008f),
                Ring(w - 0.008f, d - 0.008f, r - 0.004f, z => Top(z)),
            }, p => new Vector3(p.x, 0.15f, p.z * w / d), name, slopeN);
        }

        // 키가 박힌 오목한 판. 키 사이 틈이 어둡게 보이게 한다.
        static void KeyWell(Transform k, float u0, float u1, float zBack, float zFront)
        {
            float x0 = -23f * KeyU / 2f;
            float cx = x0 + (u0 + u1) / 2f * KeyU, w = (u1 - u0) * KeyU + 0.003f;
            float cz = (zBack + zFront) / 2f, d = zBack - zFront + 0.003f;
            Part("Well", k, Box(w, 0.002f, d), mKeyWell, new Vector3(cx, KbTop(cz) + 0.0002f, cz), new Vector3(-KbSlope, 0, 0), null, false);
        }

        internal static void Keyboard(Transform parent, Vector3 pos, bool legends, TMP_FontAsset font)
        {
            var k = Group("Keyboard", parent, pos).transform;
            Part("Body", k, Cached("kb_body", KeyboardBody), mBeige, Vector3.zero);
            float zF = 0.062f, z1 = zF - 1.4f * KeyU, z5 = z1 - 4 * KeyU, h = KeyU / 2f;
            KeyWell(k, 0, 15, zF + h, zF - h);
            KeyWell(k, 15.5f, 18.5f, zF + h, zF - h);
            KeyWell(k, 0, 15, z1 + h, z5 - h);
            KeyWell(k, 15.5f, 18.5f, z1 + h, z5 - h);
            KeyWell(k, 19, 23, z1 + h, z5 - h);
            Part("KeysAlpha", k, Cached("kb_alpha", () => KeysMesh(false)), mBeigeKey, Vector3.zero);
            Part("KeysMod", k, Cached("kb_mod", () => KeysMesh(true)), mKeyGray, Vector3.zero);
            // 숫자 패드 위 표시등 세 개 (Num Lock 만 켜짐)
            float x0 = -23f * KeyU / 2f;
            for (int i = 0; i < 3; i++)
            {
                var lx = x0 + (19.5f + i) * KeyU;
                Part("LedWindow", k, Box(0.007f, 0.001f, 0.004f), mBlack, new Vector3(lx, KbTop(zF) + 0.0006f, zF), new Vector3(-KbSlope, 0, 0), null, false);
                Part("Led", k, Box(0.004f, 0.0012f, 0.0022f), i == 0 ? mLedGreen : mBlack, new Vector3(lx, KbTop(zF) + 0.0009f, zF), new Vector3(-KbSlope, 0, 0), null, false);
            }
            // 뒤쪽 케이블
            Cable(k, new[] { new Vector3(0.0f, 0.012f, KbD / 2f), new Vector3(0.01f, 0.003f, KbD / 2f + 0.04f), new Vector3(0.06f, 0.003f, KbD / 2f + 0.14f), new Vector3(0.16f, 0.003f, KbD / 2f + 0.32f) });

            if (!legends || font == null) return;
            var tilt = new Vector3(90f - KbSlope, 0, 0);
            var ink = new Color(0.2f, 0.2f, 0.22f);
            var hangul = new Color(0.45f, 0.18f, 0.16f);
            foreach (var key in KeyLayout())
            {
                if (string.IsNullOrEmpty(key.a)) continue;
                float top = KbTop(key.z) + 0.0012f + 0.0086f;
                float tw = key.w * KeyU - 0.006f, td = key.d * KeyU - 0.007f;
                bool small = key.a.Length > 1;
                var t = WorldText(k, key.a, font, new Vector3(key.x, top, key.z), tilt, small ? 0.0032f : 0.0048f, new Vector2(tw, td), ink,
                    key.b != null ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Center);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.overflowMode = TextOverflowModes.Overflow;
                if (key.b != null)
                {
                    var hb = WorldText(k, key.b, font, new Vector3(key.x, top, key.z), tilt, 0.0042f, new Vector2(tw, td), hangul, TextAlignmentOptions.BottomRight);
                    hb.textWrappingMode = TextWrappingModes.NoWrap;
                }
            }
        }

        internal static void Cable(Transform parent, Vector3[] pts)
        {
            var go = Group("Cable", parent).transform;
            var lr = go.gameObject.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.widthMultiplier = 0.0035f;
            lr.sharedMaterial = mKeyGray;
            lr.numCapVertices = 2;
            lr.shadowCastingMode = ShadowCastingMode.On;
            var smooth = new List<Vector3>();
            for (int i = 0; i < pts.Length - 1; i++)
            for (int s = 0; s < 8; s++)
            {
                var p0 = pts[Mathf.Max(0, i - 1)]; var p1 = pts[i]; var p2 = pts[i + 1]; var p3 = pts[Mathf.Min(pts.Length - 1, i + 2)];
                float t = s / 8f, t2 = t * t, t3 = t2 * t;
                smooth.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
            }
            smooth.Add(pts[pts.Length - 1]);
            lr.positionCount = smooth.Count;
            lr.SetPositions(smooth.ToArray());
        }
    }
}
