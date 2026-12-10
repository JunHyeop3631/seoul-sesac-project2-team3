using TMPro;
using UnityEngine;

namespace Game.Prototype.Editor
{
    using static CrtBuilder;
    using static SceneAssets;
    using static SceneParts;

    // 플레이어 책상 위의 잡동사니.
    public static class ClutterBuilder
    {
        internal static void BuildPlayerClutter(Transform desk, TMP_FontAsset font, TMP_FontAsset bold)
        {
            // 머그잔
            var mug = Group("Mug", desk, new Vector3(0.5f, 0.75f, -0.2f), new Vector3(0, 40f, 0)).transform;
            // 바깥 유약면: 바닥 가운데에서 굽, 옆벽을 지나 입술 위까지
            var outer = new[]
            {
                new Vector2(0f, 0.0015f), new Vector2(0.026f, 0.0015f), new Vector2(0.03f, 0f), new Vector2(0.0332f, 0.0004f),
                new Vector2(0.0348f, 0.0022f), new Vector2(0.0356f, 0.006f), new Vector2(0.0362f, 0.02f), new Vector2(0.0372f, 0.05f),
                new Vector2(0.0382f, 0.08f), new Vector2(0.0388f, 0.09f), new Vector2(0.039f, 0.0938f), new Vector2(0.0385f, 0.0957f),
                new Vector2(0.0375f, 0.0963f),
            };
            // 안쪽 흰 면: 입술 안쪽에서 바닥까지
            var inner = new[]
            {
                new Vector2(0.0375f, 0.0963f), new Vector2(0.0364f, 0.0955f), new Vector2(0.036f, 0.0925f), new Vector2(0.0345f, 0.05f),
                new Vector2(0.0334f, 0.016f), new Vector2(0.0322f, 0.0105f), new Vector2(0.029f, 0.0088f), new Vector2(0f, 0.0085f),
            };
            Part("Cup", mug, Keep(MeshKit.Lathe(outer, 40, "MugOuter")), mMug, Vector3.zero);
            Part("Inside", mug, Keep(MeshKit.Lathe(inner, 40, "MugInner")), mMugInner, Vector3.zero, default, null, false);
            Part("Coffee", mug, Keep(MeshKit.Disc(0.0357f, 0.001f, 40, "MugCoffee")), mCoffee, new Vector3(0, 0.08f, 0), new Vector3(90, 0, 0), null, false);
            // 손잡이: 위가 조금 더 크게 튀어나온 C 자, 납작한 타원 단면
            var handlePath = MeshKit.Spline(new[]
            {
                new Vector3(0.0355f, 0.079f, 0), new Vector3(0.05f, 0.081f, 0), new Vector3(0.0605f, 0.07f, 0),
                new Vector3(0.0618f, 0.05f, 0), new Vector3(0.055f, 0.031f, 0), new Vector3(0.0345f, 0.024f, 0),
            }, 8);
            Part("Handle", mug, Keep(MeshKit.Tube(handlePath, 0.0068f, 0.0042f, 14, Vector3.forward, "MugHandle")), mMug, Vector3.zero);
            // 커피 자국
            Part("Ring", desk, Keep(MeshKit.Lathe(new[] { new Vector2(0.0312f, 0f), new Vector2(0.0296f, 0f) }, 40, "CoffeeRing")), mCoffee, new Vector3(0.42f, 0.7503f, -0.28f), default, null, false);
            // 출력한 명단과 대본
            Part("PaperA", desk, Box(0.21f, 0.002f, 0.297f), mPaper, new Vector3(0.43f, 0.752f, 0.12f), new Vector3(0, -8, 0));
            Part("PaperB", desk, Box(0.21f, 0.002f, 0.297f), mPaper, new Vector3(0.46f, 0.755f, 0.1f), new Vector3(0, 6, 0));
            var sheet = Group("ScriptSheet", desk, new Vector3(0.46f, 0.7575f, 0.1f), new Vector3(90, 6, 0)).transform;
            WorldText(sheet, "상담 대본\n\n1. 본인 확인\n2. 상황 주입\n3. 정보 획득\n4. 송금 유도\n\n승인번호 받아 적을 것", font,
                Vector3.zero, Vector3.zero, 0.011f, new Vector2(0.17f, 0.25f), new Color(0.12f, 0.12f, 0.14f), TextAlignmentOptions.TopLeft);
            // 모니터 베젤 오른쪽 위 포스트잇
            var note = Group("StickyNote", desk.Find("CRT"), new Vector3(0.165f, 0.372f, CrtFrontZ - 0.002f), new Vector3(0, 0, -6)).transform;
            Part("Note", note, Box(0.075f, 0.075f, 0.002f), mSticky, Vector3.zero);
            WorldText(note, "목표\n5,000", font, new Vector3(0, 0, -0.0015f), Vector3.zero, 0.016f, new Vector2(0.07f, 0.07f), new Color(0.1f, 0.1f, 0.25f));
        }
    }
}
