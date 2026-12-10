using System.Collections.Generic;
using UnityEngine;

namespace Game.Prototype.Editor
{
    using static KeyboardBuilder;
    using static SceneAssets;
    using static SceneParts;

    // 마우스.
    public static class MouseBuilder
    {
        // 마우스: 뒤가 불룩한 달걀형 몸체, 앞쪽 위에 회색 버튼 두 개, 앞으로 나가는 케이블. +Z 가 버튼 쪽.
        const float MouseL = 0.112f, MouseW = 0.062f, MouseH = 0.035f;

        static float MouseHalfW(float s) => MouseW / 2f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(s))), 0.42f) * (1f - 0.1f * s);
        static float MouseHt(float s) => MouseH * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(s))), 0.6f) * (1f - 0.38f * Mathf.Max(0f, s - 0.42f));

        static Vector3 MousePoint(float s, float ang, float grow)
        {
            float w = MouseHalfW(s) + grow, h = MouseHt(s) + grow;
            float sn = Mathf.Sin(ang);
            float y = sn > 0f ? h * Mathf.Pow(sn, 0.85f) : 0f;
            return new Vector3(w * Mathf.Cos(ang), y, -MouseL / 2f + s * MouseL);
        }

        static Mesh MouseShell(float s0, float s1, float a0, float a1, float grow, bool closed, int rings, int seg, string name)
        {
            var list = new List<Vector3[]>();
            for (int j = 0; j <= rings; j++)
            {
                float s = Mathf.Lerp(s0, s1, j / (float)rings);
                var ring = new Vector3[closed ? seg : seg + 1];
                for (int i = 0; i < ring.Length; i++)
                    ring[i] = MousePoint(s, Mathf.Lerp(a0, a1, i / (float)(closed ? seg : seg)), grow);
                list.Add(ring);
            }
            return MeshKit.Loft(list, p => new Vector3(p.x, p.y - MouseH * 0.3f, p.z * 0.6f), name, null, closed);
        }

        internal static void Mouse(Transform parent, Vector3 pos, float yaw)
        {
            var m = Group("Mouse", parent, pos, new Vector3(0, yaw, 0)).transform;
            Part("Body", m, Cached("mouse_body", () => MouseShell(0f, 1f, 0f, Mathf.PI * 2f, 0f, true, 28, 32, "MouseBody")), mBeige, Vector3.zero);
            // 왼쪽, 오른쪽 버튼 (가운데에 틈)
            Part("BtnL", m, Cached("mouse_btn_l", () => MouseShell(0.56f, 0.995f, Mathf.PI * 0.52f, Mathf.PI * 0.9f, 0.0007f, false, 12, 10, "MouseBtnL")), mKeyGray, Vector3.zero);
            Part("BtnR", m, Cached("mouse_btn_r", () => MouseShell(0.56f, 0.995f, Mathf.PI * 0.1f, Mathf.PI * 0.48f, 0.0007f, false, 12, 10, "MouseBtnR")), mKeyGray, Vector3.zero);
            Cable(m, new[] { new Vector3(0, 0.006f, MouseL / 2f), new Vector3(0, 0.003f, MouseL / 2f + 0.05f), new Vector3(-0.04f, 0.003f, MouseL / 2f + 0.16f), new Vector3(-0.12f, 0.003f, MouseL / 2f + 0.3f) });
        }
    }
}
