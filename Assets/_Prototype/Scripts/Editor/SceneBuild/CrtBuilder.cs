using UnityEngine;

namespace Game.Prototype.Editor
{
    using static SceneAssets;
    using static SceneParts;

    // CRT 모니터.
    public static class CrtBuilder
    {
        // 90년대 베이지 15인치 CRT. 사진 기준: 두꺼운 베젤, 둥근 모서리, 유리 쪽으로 기울어진 안쪽 테두리,
        // 화면보다 작은 영상(셰이더가 검은 관 테두리를 그림), 턱의 버튼 줄과 사각 전원 버튼, 둥근 회전 받침.
        public const float CrtFrontZ = -0.20f;

        internal static void Crt(Transform parent, Vector3 pos, bool player, bool on)
        {
            var c = Group("CRT", parent, pos).transform;
            const float fz = CrtFrontZ, W = 0.40f, H = 0.343f, yb = 0.05f, gw = 0.306f, gh = 0.233f, yg = 0.23f;
            const float cyO = yb + H / 2;

            Vector3 Radial(Vector3 p, float zBias) => new Vector3(p.x, p.y - cyO, 0).normalized + new Vector3(0, 0, zBias);

            // 받침: 납작한 원판, 볼록한 윗면, 회전 목
            Part("StandBase", c, Keep(MeshKit.Cylinder(0.12f, 0.012f, 40, "CrtStandBase", 0.113f)), mBeige, new Vector3(0, 0, -0.09f));
            Part("StandDome", c, Keep(MeshKit.Cylinder(0.113f, 0.013f, 40, "CrtStandDome", 0.08f)), mBeige, new Vector3(0, 0.012f, -0.09f));
            Part("StandNeck", c, Keep(MeshKit.Cylinder(0.055f, 0.026f, 32, "CrtStandNeck", 0.062f)), mBeige, new Vector3(0, 0.025f, -0.1f));

            // 앞 껍데기 옆면과 둥근 앞 모서리
            var shell = Keep(MeshKit.Loft(new[]
            {
                MeshKit.RoundRect(W - 0.012f, H - 0.012f, 0.028f, 0, cyO, fz + 0.075f),
                MeshKit.RoundRect(W, H, 0.03f, 0, cyO, fz + 0.012f),
                MeshKit.RoundRect(W - 0.004f, H - 0.004f, 0.028f, 0, cyO, fz + 0.004f),
                MeshKit.RoundRect(W - 0.012f, H - 0.012f, 0.024f, 0, cyO, fz + 0.0008f),
                MeshKit.RoundRect(W - 0.02f, H - 0.02f, 0.02f, 0, cyO, fz),
            }, p => Radial(p, -0.5f), "CrtShell"));
            Part("Shell", c, shell, mBeige, Vector3.zero);

            // 앞면(평평), 화면 둘레 턱과 유리 쪽으로 기운 안쪽 테두리
            var face = Keep(MeshKit.Loft(new[]
            {
                MeshKit.RoundRect(W - 0.02f, H - 0.02f, 0.02f, 0, cyO, fz),
                MeshKit.RoundRect(gw + 0.034f, gh + 0.034f, 0.016f, 0, yg, fz),
            }, p => Vector3.back, "CrtFace"));
            Part("Face", c, face, mBeige, Vector3.zero);
            var bevel = Keep(MeshKit.Loft(new[]
            {
                MeshKit.RoundRect(gw + 0.034f, gh + 0.034f, 0.016f, 0, yg, fz),
                MeshKit.RoundRect(gw + 0.030f, gh + 0.030f, 0.014f, 0, yg, fz + 0.002f),
                MeshKit.RoundRect(gw + 0.026f, gh + 0.026f, 0.013f, 0, yg, fz + 0.0045f),
                MeshKit.RoundRect(gw + 0.002f, gh + 0.002f, 0.008f, 0, yg, fz + 0.026f),
            }, p => Vector3.back, "CrtBevel"));
            Part("Bevel", c, bevel, mBeige, Vector3.zero);

            // 앞 껍데기와 뒤 몸통 사이 이음새, 뒤로 갈수록 좁아지는 몸통
            var seam = Keep(MeshKit.Loft(new[]
            {
                MeshKit.RoundRect(W - 0.012f, H - 0.012f, 0.028f, 0, cyO, fz + 0.075f),
                MeshKit.RoundRect(W - 0.026f, H - 0.026f, 0.024f, 0, cyO, fz + 0.075f),
            }, p => Vector3.forward, "CrtSeam"));
            Part("Seam", c, seam, mDarkPlastic, Vector3.zero);
            var body = Keep(MeshKit.Loft(new[]
            {
                MeshKit.RoundRect(W - 0.026f, H - 0.026f, 0.024f, 0, cyO, fz + 0.075f),
                MeshKit.RoundRect(W - 0.03f, H - 0.03f, 0.026f, 0, cyO, fz + 0.09f),
                MeshKit.RoundRect(0.34f, 0.29f, 0.035f, 0, cyO + 0.008f, fz + 0.17f),
                MeshKit.RoundRect(0.25f, 0.215f, 0.04f, 0, cyO + 0.015f, fz + 0.35f),
            }, p => Radial(p, 0.3f), "CrtBody", Vector3.forward));
            Part("Body", c, body, mBeige, Vector3.zero);
            // 윗면 뒤쪽 환풍구
            for (int i = 0; i < 7; i++)
                Part("Vent", c, Box(0.16f, 0.002f, 0.006f), mDarkPlastic, new Vector3(0, cyO + 0.148f - i * 0.0085f, fz + 0.2f + i * 0.02f), new Vector3(-22, 0, 0), null, false);

            // 유리. 영상은 셰이더가 안쪽에만 그리고 둘레는 검은 관 유리로 남긴다.
            var screenMesh = Keep(MeshKit.CurvedScreen(gw, gh, 0.007f, 24, 18, "CrtScreen"));
            var mat = player ? mMonitorScreen : (on ? mScreenOff : mBlack);
            Part("Screen", c, screenMesh, mat, new Vector3(0, yg, fz + 0.026f), default, null, false);

            // 턱: 둥근 버튼 네 개, 가운데 타원 버튼, 다시 네 개, 그리고 표시등과 사각 전원 버튼
            float chin = (yb + (yg - gh / 2 - 0.017f)) / 2f;
            var btn = Keep(MeshKit.Disc(0.0045f, 0.0032f, 16, "CrtButton"));
            float[] xs = { -0.072f, -0.06f, -0.048f, -0.036f, 0.004f, 0.016f, 0.028f, 0.04f };
            foreach (var x in xs) Part("Btn", c, btn, mMetal, new Vector3(x, chin, fz), default, null, false);
            Part("BtnOval", c, btn, mMetal, new Vector3(-0.016f, chin, fz), default, new Vector3(2.4f, 1f, 1f), false);
            var led = Keep(MeshKit.Disc(0.0016f, 0.001f, 10, "CrtLed"));
            Part("Led", c, led, on ? mLedGreen : mBlack, new Vector3(0.085f, chin, fz), default, null, false);
            Part("PowerRing", c, Box(0.018f, 0.018f, 0.0012f), mDarkPlastic, new Vector3(0.11f, chin, fz - 0.0004f), default, null, false);
            Part("Power", c, Box(0.0145f, 0.0145f, 0.004f), mBeigeKey, new Vector3(0.11f, chin, fz - 0.0018f), default, null, false);
        }
    }
}
