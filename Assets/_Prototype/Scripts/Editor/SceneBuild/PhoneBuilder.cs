using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Prototype.Editor
{
    using static KeyboardBuilder;
    using static SceneAssets;
    using static SceneParts;

    // 전화기와 수화기.
    public static class PhoneBuilder
    {
        // 90년대 사무실 전화기: 뒤가 높은 쐐기형 몸체, 왼쪽 받침대에 길게 누운 수화기, 오른쪽에 액정과 버튼, 꼬인 줄.
        // -Z 가 앉은 사람 쪽.
        const float PhW = 0.19f, PhD = 0.2f, PhFrontH = 0.03f, PhBackH = 0.068f;
        static float PhSlope => Mathf.Atan2(PhBackH - PhFrontH, PhD) * Mathf.Rad2Deg;
        static float PhTop(float z) => Mathf.Lerp(PhFrontH, PhBackH, (z + PhD / 2) / PhD);

        // 수화기 단면 크기. s 는 앞(입 쪽, 0)에서 뒤(귀 쪽, 1)까지.
        static float HsEnd(float s) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.1f, s)) + Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 0.9f, s));
        const float HsLen = 0.205f, HsTopY = 0.032f;

        static Vector3[] HandsetRing(float s, float shrink)
        {
            float e = HsEnd(s);
            float w = Mathf.Lerp(0.033f, 0.05f, e) - shrink, h = Mathf.Lerp(0.019f, 0.032f, e) - shrink;
            float z = -HsLen / 2f + s * HsLen;
            // 윗면은 평평하게 두고 귀, 입 부분만 아래로 불룩하게
            return MeshKit.RoundRect(w, h, Mathf.Min(w, h) * 0.45f, 0, HsTopY - shrink * 0.5f - h / 2f, z, 5);
        }

        static Mesh HandsetMesh()
        {
            Mesh Half(float from, float to, Vector3 capDir)
            {
                var rings = new List<Vector3[]>();
                int n = 14;
                for (int i = 0; i <= n; i++) rings.Add(HandsetRing(Mathf.Lerp(from, to, i / (float)n), 0f));
                // 끝을 둥글게 오므린다
                float edge = to;
                float dir = Mathf.Sign(to - from);
                rings.Add(HandsetRing(edge, 0.004f).Select(p => p + new Vector3(0, 0, dir * 0.003f)).ToArray());
                rings.Add(HandsetRing(edge, 0.011f).Select(p => p + new Vector3(0, 0, dir * 0.0052f)).ToArray());
                return MeshKit.Loft(rings, p => new Vector3(p.x, p.y - 0.018f, 0f) + capDir * 0.004f, "HandsetHalf", capDir);
            }
            return MeshKit.Combine(new[]
            {
                (Half(0.5f, 0f, Vector3.back), Matrix4x4.identity),
                (Half(0.5f, 1f, Vector3.forward), Matrix4x4.identity),
            }, "Handset");
        }

        static Mesh PhoneKeysMesh(bool dark)
        {
            var parts = new List<(Mesh, Matrix4x4)>();
            var tilt = Quaternion.Euler(-PhSlope, 0, 0);
            var cap = MeshKit.Combine(new[] { (MeshKit.Frustum(new Vector2(0.0155f, 0.012f), new Vector2(0.0125f, 0.009f), 0.0045f, Vector2.zero, "K"), Matrix4x4.Rotate(Quaternion.Euler(-90, 0, 0))) }, "PhoneKey");
            var wide = MeshKit.Combine(new[] { (MeshKit.Frustum(new Vector2(0.024f, 0.009f), new Vector2(0.021f, 0.0065f), 0.0035f, Vector2.zero, "K"), Matrix4x4.Rotate(Quaternion.Euler(-90, 0, 0))) }, "PhoneKeyWide");
            void Add(Mesh m, float x, float z) => parts.Add((m, Matrix4x4.TRS(new Vector3(x, PhTop(z) - 0.0005f, z), tilt, Vector3.one)));
            if (!dark)
            {
                // 숫자 버튼 4줄 3칸
                for (int r = 0; r < 4; r++)
                for (int c = 0; c < 3; c++)
                    Add(cap, 0.011f + c * 0.0195f, 0.026f - r * 0.0185f);
            }
            else
            {
                // 오른쪽 기능 버튼 한 줄과 아래 넓은 버튼 세 개 (재다이얼, 보류, 스피커)
                for (int r = 0; r < 4; r++) Add(cap, 0.077f, 0.026f - r * 0.0185f);
                for (int c = 0; c < 3; c++) Add(wide, 0.018f + c * 0.028f, -0.058f);
            }
            return MeshKit.Combine(parts, dark ? "PhoneKeysDark" : "PhoneKeys");
        }

        internal static void Phone(Transform parent, Vector3 pos, bool player)
        {
            var p = Group("Phone", parent, pos, new Vector3(0, 18, 0)).transform;
            var deck = new Vector3(-PhSlope, 0, 0);
            Part("Body", p, Cached("phone_body", () => WedgeBody(PhW, PhD, PhFrontH, PhBackH, 0.018f, "PhoneBody")), mPhone, Vector3.zero);
            // 수화기 받침: 귀, 입 자리에 낮은 받침 두 개와 가운데 훅 스위치
            float hx = -0.052f;
            foreach (float z in new[] { -0.07f, 0.07f })
                Part("Cradle", p, Box(0.054f, 0.008f, 0.04f), mPhone, new Vector3(hx, PhTop(z) + 0.002f, z), deck);
            Part("Hook", p, Box(0.012f, 0.006f, 0.008f), mKeyGray, new Vector3(hx, PhTop(0.04f) + 0.001f, 0.04f), deck, null, false);
            // 액정 (테두리와 화면)
            Part("LcdBezel", p, Box(0.066f, 0.002f, 0.026f), mBlack, new Vector3(0.038f, PhTop(0.066f) + 0.0004f, 0.066f), deck, null, false);
            Part("Lcd", p, Box(0.058f, 0.002f, 0.018f), mLcd, new Vector3(0.038f, PhTop(0.066f) + 0.0008f, 0.066f), deck, null, false);
            Part("Keys", p, Cached("phone_keys", () => PhoneKeysMesh(false)), mBeigeKey, Vector3.zero);
            Part("KeysDark", p, Cached("phone_keys_dark", () => PhoneKeysMesh(true)), mDarkPlastic, Vector3.zero);
            // 앞쪽 스피커 구멍
            for (int i = 0; i < 6; i++)
                Part("Grille", p, Box(0.022f, 0.0012f, 0.0016f), mBlack, new Vector3(0.05f, PhTop(-0.081f + i * 0.0032f) + 0.0002f, -0.081f + i * 0.0032f), deck, null, false);
            var led = Part("Led", p, Box(0.006f, 0.003f, 0.004f), mLedRed, new Vector3(0.0f, PhTop(0.084f) + 0.001f, 0.084f), deck, null, false);

            // 수화기는 받침 위에 길게 눕는다. 원점이 귀, 입 부분의 바닥.
            var hs = Group("Handset", p, new Vector3(hx, PhTop(0f) + 0.006f, 0f), deck).transform;
            Part("Shell", hs, Cached("phone_handset", HandsetMesh), mPhone, Vector3.zero);

            // 꼬인 줄: 수화기 입 쪽 끝에서 나와 책상 위로 늘어졌다가 몸체 왼쪽 옆으로 들어간다
            var guide = MeshKit.Spline(new[]
            {
                new Vector3(hx, PhFrontH + 0.01f, -0.104f),
                new Vector3(hx - 0.012f, 0.006f, -0.135f),
                new Vector3(-0.13f, 0.005f, -0.155f),
                new Vector3(-0.165f, 0.005f, -0.09f),
                new Vector3(-0.13f, 0.006f, -0.035f),
                new Vector3(-PhW / 2f - 0.002f, 0.012f, -0.04f),
            }, 288);
            var coil = new List<Vector3>();
            float len = 0f;
            for (int i = 0; i < guide.Count; i++)
            {
                if (i > 0) len += Vector3.Distance(guide[i], guide[i - 1]);
                var t = (guide[Mathf.Min(i + 1, guide.Count - 1)] - guide[Mathf.Max(i - 1, 0)]).normalized;
                var side = Vector3.Cross(Vector3.up, t).normalized;
                var up = Vector3.Cross(t, side);
                float a = len / 0.0045f * Mathf.PI * 2f;
                coil.Add(guide[i] + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * 0.0038f + Vector3.up * 0.0035f);
            }
            var cord = Group("Cord", p).transform;
            var lr = cord.gameObject.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.widthMultiplier = 0.0022f;
            lr.sharedMaterial = mPhone;
            lr.shadowCastingMode = ShadowCastingMode.On;
            lr.positionCount = coil.Count;
            lr.SetPositions(coil.ToArray());

            if (player)
            {
                var vis = p.gameObject.AddComponent<DeskPhoneVisual>();
                vis.led = led.GetComponent<Renderer>();
                vis.handset = hs;
            }
        }
    }
}
