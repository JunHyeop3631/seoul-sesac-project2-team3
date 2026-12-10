using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Game.Prototype.Editor
{
    using static CrtBuilder;
    using static KeyboardBuilder;
    using static MouseBuilder;
    using static PhoneBuilder;
    using static SceneAssets;
    using static SceneParts;

    // 사무실: 벽과 바닥, 천장 조명, 칸막이 자리, 의자, 동료, 천장 TV.
    public static class RoomBuilder
    {
        internal static TMP_FontAsset kbFont;

        // ------------------------------------------------------------ 방

        internal static void BuildShell(Transform room, TMP_FontAsset font, TMP_FontAsset bold)
        {
            const float x0 = -5f, x1 = 5f, z0 = -2.2f, z1 = 6.8f, h = 2.75f;
            float w = x1 - x0, d = z1 - z0, cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;

            Part("Floor", room, Box(w, 0.04f, d), mCarpet, new Vector3(cx, -0.02f, cz));
            var ceil = Part("Ceiling", room, Box(w, 0.04f, d), mCeiling, new Vector3(cx, h + 0.02f, cz), default, null, false);
            Part("Wall_Front", room, Box(w, h, 0.1f), mWall, new Vector3(cx, h / 2, z1 + 0.05f), default, null, false);
            Part("Wall_Back", room, Box(w, h, 0.1f), mWall, new Vector3(cx, h / 2, z0 - 0.05f), default, null, false);
            Part("Wall_Left", room, Box(0.1f, h, d), mWall, new Vector3(x0 - 0.05f, h / 2, cz), default, null, false);
            Part("Wall_Right", room, Box(0.1f, h, d), mWall, new Vector3(x1 + 0.05f, h / 2, cz), default, null, false);
            // 걸레받이
            Part("Base_Front", room, Box(w, 0.1f, 0.015f), mDarkPlastic, new Vector3(cx, 0.05f, z1 - 0.008f));
            Part("Base_Left", room, Box(0.015f, 0.1f, d), mDarkPlastic, new Vector3(x0 + 0.008f, 0.05f, cz));
            Part("Base_Right", room, Box(0.015f, 0.1f, d), mDarkPlastic, new Vector3(x1 - 0.008f, 0.05f, cz));

            // 왼쪽 벽 창문: 내린 블라인드 틈으로 가로등 빛이 샘
            foreach (float z in new[] { 1.0f, 4.1f })
            {
                var win = Group("Window", room, new Vector3(x0 + 0.02f, 1.55f, z), new Vector3(0, -90, 0)).transform;
                Part("Frame", win, Box(1.7f, 1.4f, 0.03f), mTrim, new Vector3(0, 0, 0.01f));
                Part("Street", win, Box(1.6f, 1.3f, 0.01f), mStreet, new Vector3(0, 0, -0.005f), default, null, false);
                var slats = new List<(Vector3, Vector3)>();
                for (int i = 0; i < 30; i++) slats.Add((new Vector3(0, 0.63f - i * 0.0435f, 0), new Vector3(1.62f, 0.036f, 0.004f)));
                var slatMesh = Keep(MeshKit.Boxes(slats, "Blinds"));
                Part("Blinds", win, slatMesh, mBlind, new Vector3(0, 0, -0.03f), new Vector3(0, 0, 0), null, true);
                Part("Rail", win, Box(1.7f, 0.05f, 0.05f), mBlind, new Vector3(0, 0.69f, -0.03f));
            }

            // 앞벽: 게시판, 표어, 시계
            var front = Group("FrontWall", room, new Vector3(0, 0, z1 - 0.02f)).transform;
            Part("Cork", front, Box(2.4f, 1.1f, 0.025f), mCork, new Vector3(-1.4f, 1.5f, 0));
            Part("CorkFrame", front, Box(2.48f, 1.18f, 0.015f), mTrim, new Vector3(-1.4f, 1.5f, 0.01f));
            var rnd = new System.Random(7);
            for (int i = 0; i < 9; i++)
            {
                float px = -2.4f + (i % 5) * 0.46f + (float)rnd.NextDouble() * 0.08f;
                float py = 1.78f - (i / 5) * 0.52f - (float)rnd.NextDouble() * 0.06f;
                float rz = ((float)rnd.NextDouble() - 0.5f) * 8f;
                Part("Sheet", front, Box(0.21f, 0.297f, 0.002f), mPaper, new Vector3(px, py, -0.015f), new Vector3(0, 0, rz));
                Part("Pin", front, primSphere, mPinRed, new Vector3(px, py + 0.12f, -0.02f), default, Vector3.one * 0.014f);
            }
            Part("Banner", front, Box(2.8f, 0.36f, 0.004f), mPaper, new Vector3(1.55f, 2.2f, -0.01f));
            WorldText(front, "오늘도 목표 달성", bold ?? font, new Vector3(1.55f, 2.2f, -0.016f), Vector3.zero, 0.2f, new Vector2(2.7f, 0.3f), new Color(0.55f, 0.08f, 0.06f));
            var clock = Group("Clock", front, new Vector3(1.55f, 1.62f, -0.02f), new Vector3(-90, 0, 0)).transform;
            Part("Rim", clock, Keep(MeshKit.Cylinder(0.17f, 0.04f, 32, "ClockRim")), mDarkPlastic, Vector3.zero);
            Part("Face", clock, Keep(MeshKit.Cylinder(0.155f, 0.042f, 32, "ClockFace")), mPaper, Vector3.zero);
            Part("Hour", clock, Box(0.012f, 0.005f, 0.08f), mBlack, new Vector3(0.02f, 0.046f, 0.03f), new Vector3(0, -30, 0));
            Part("Minute", clock, Box(0.008f, 0.005f, 0.12f), mBlack, new Vector3(-0.0f, 0.047f, 0.06f), new Vector3(0, 5, 0));

            // 오른쪽 벽: 철문, 서류함
            var door = Group("Door", room, new Vector3(x1 - 0.03f, 0, 5.4f), new Vector3(0, 90, 0)).transform;
            Part("Leaf", door, Box(0.95f, 2.1f, 0.05f), mDoor, new Vector3(0, 1.05f, 0));
            Part("FrameL", door, Box(0.06f, 2.16f, 0.08f), mMetal, new Vector3(-0.5f, 1.08f, 0));
            Part("FrameR", door, Box(0.06f, 2.16f, 0.08f), mMetal, new Vector3(0.5f, 1.08f, 0));
            Part("FrameT", door, Box(1.06f, 0.06f, 0.08f), mMetal, new Vector3(0, 2.16f, 0));
            Part("Handle", door, Box(0.14f, 0.025f, 0.04f), mTrim, new Vector3(0.33f, 1.0f, -0.05f));
            for (int i = 0; i < 3; i++)
            {
                var cab = Group("Cabinet", room, new Vector3(x1 - 0.33f, 0, 1.2f + i * 0.5f), new Vector3(0, 90, 0)).transform;
                Part("Body", cab, Box(0.47f, 1.32f, 0.62f), mMetal, new Vector3(0, 0.66f, 0));
                for (int k = 0; k < 4; k++)
                {
                    Part("Drawer", cab, Box(0.43f, 0.29f, 0.01f), mMetal, new Vector3(0, 0.18f + k * 0.32f, -0.315f));
                    Part("Pull", cab, Box(0.12f, 0.02f, 0.025f), mTrim, new Vector3(0, 0.27f + k * 0.32f, -0.33f));
                }
            }
            // 기둥
            Part("Pillar", room, Box(0.5f, h, 0.5f), mConcrete, new Vector3(-4.2f, h / 2, 2.9f));
        }

        internal static void BuildCeilingLights(Transform parent)
        {
            float[] xs = { -2.6f, 0.2f, 3.0f };
            float[] zs = { 0.35f, 3.0f, 5.6f };
            for (int i = 0; i < 3; i++)
            for (int k = 0; k < 3; k++)
            {
                var pos = new Vector3(xs[i], 2.735f, zs[k]);
                bool dead = (i == 0 && k == 0) || (i == 1 && k == 2);
                bool unstable = i == 0 && k == 1;
                bool main = i == 1 && k == 0;
                var g = Group("CeilingLight", parent, pos).transform;
                Part("Housing", g, Box(0.64f, 0.03f, 1.24f), mTrim, new Vector3(0, 0.01f, 0), default, null, false);
                var panel = Part("Panel", g, Box(0.58f, 0.012f, 1.18f), dead ? mPaper : mPanelLight, new Vector3(0, -0.01f, 0), default, null, false);
                if (dead) continue;
                var lgo = Group("Spot", g, new Vector3(0, -0.05f, 0), new Vector3(90, 0, 0));
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Spot;
                l.spotAngle = 140f;
                l.innerSpotAngle = 70f;
                l.range = 6.5f;
                l.intensity = main ? 2.6f : 4.2f;
                l.color = new Color(0.93f, 0.96f, 1f);
                l.shadows = main || unstable ? LightShadows.Soft : LightShadows.None;
                l.shadowStrength = 0.85f;
                l.shadowNearPlane = 0.1f;
                var f = g.gameObject.AddComponent<FluorescentFlicker>();
                f.lamp = l;
                f.panel = panel.GetComponent<Renderer>();
                f.unstable = unstable;
            }
        }

        // ------------------------------------------------------------ 칸막이 한 칸

        internal static Transform Cubicle(Transform parent, Vector3 o, bool player, string worker, bool lastInRow, int seed, TMP_FontAsset font, List<Transform> heads)
        {
            var cube = Group(player ? "PlayerDesk" : "Cubicle", parent, o).transform;
            var rnd = new System.Random(seed * 31 + 5);
            Part("DeskTop", cube, Box(1.4f, 0.03f, 0.75f), mDesk, new Vector3(0, 0.735f, 0));
            Part("DeskEdge", cube, Box(1.4f, 0.03f, 0.012f), mDarkPlastic, new Vector3(0, 0.735f, -0.38f));
            Part("SideL", cube, Box(0.03f, 0.72f, 0.7f), mMetal, new Vector3(-0.68f, 0.36f, 0));
            Part("SideR", cube, Box(0.03f, 0.72f, 0.7f), mMetal, new Vector3(0.68f, 0.36f, 0));
            Part("Modesty", cube, Box(1.33f, 0.4f, 0.02f), mMetal, new Vector3(0, 0.5f, 0.33f));

            Part("PartFront", cube, Box(1.52f, 1.15f, 0.05f), mFabric, new Vector3(0, 0.575f, 0.41f));
            Part("TrimFront", cube, Box(1.54f, 0.03f, 0.07f), mTrim, new Vector3(0, 1.165f, 0.41f));
            Part("PartLeft", cube, Box(0.05f, 1.25f, 1.25f), mFabric, new Vector3(-0.76f, 0.625f, -0.2f));
            Part("TrimLeft", cube, Box(0.07f, 0.03f, 1.27f), mTrim, new Vector3(-0.76f, 1.265f, -0.2f));
            if (lastInRow)
            {
                Part("PartRight", cube, Box(0.05f, 1.25f, 1.25f), mFabric, new Vector3(0.76f, 0.625f, -0.2f));
                Part("TrimRight", cube, Box(0.07f, 0.03f, 1.27f), mTrim, new Vector3(0.76f, 1.265f, -0.2f));
            }

            bool occupied = player || !string.IsNullOrEmpty(worker);
            Crt(cube, new Vector3(0, 0.75f, 0.12f), player, occupied);
            Keyboard(cube, new Vector3(0, 0.75f, -0.19f), player, player ? kbFont : null);
            Part("MousePad", cube, Box(0.21f, 0.003f, 0.18f), mDarkPlastic, new Vector3(0.355f, 0.7515f, -0.16f));
            Mouse(cube, new Vector3(0.355f, 0.753f, -0.17f), -8f);
            Phone(cube, new Vector3(-0.47f, 0.75f, -0.02f), player);

            if (!player && string.IsNullOrEmpty(worker))
            {
                Chair(cube, new Vector3(((float)rnd.NextDouble() - 0.5f) * 0.1f, 0, -0.62f), ((float)rnd.NextDouble() - 0.5f) * 30f);
                // 종이 더미
                Part("Papers", cube, Box(0.22f, 0.02f, 0.3f), mPaper, new Vector3(0.5f, 0.76f, 0.1f), new Vector3(0, (float)rnd.NextDouble() * 20f - 10f, 0));
            }
            if (!string.IsNullOrEmpty(worker))
            {
                var head = Coworker(cube, new Vector3(0, 0, -0.6f), seed);
                heads.Add(head);
                // 칸막이 위 사번 명패
                Part("Plate", cube, Box(0.16f, 0.05f, 0.005f), mPaper, new Vector3(0.55f, 1.1f, 0.38f));
            }
            if (player)
            {
                Part("Plate", cube, Box(0.16f, 0.05f, 0.005f), mPaper, new Vector3(0.55f, 1.1f, 0.38f));
                WorldText(cube, "19", font, new Vector3(0.55f, 1.1f, 0.376f), Vector3.zero, 0.035f, new Vector2(0.15f, 0.05f), new Color(0.1f, 0.1f, 0.1f));
            }
            return cube;
        }

        static void Chair(Transform parent, Vector3 pos, float yaw)
        {
            var c = Group("Chair", parent, pos, new Vector3(0, yaw, 0)).transform;
            Part("Seat", c, Box(0.46f, 0.07f, 0.44f), mChair, new Vector3(0, 0.47f, 0));
            Part("Back", c, Box(0.44f, 0.5f, 0.06f), mChair, new Vector3(0, 0.82f, -0.22f), new Vector3(-8, 0, 0));
            Part("Pole", c, Keep(MeshKit.Cylinder(0.025f, 0.4f, 12, "ChairPole")), mMetal, new Vector3(0, 0.05f, 0));
            for (int i = 0; i < 5; i++)
                Part("Leg", c, Box(0.03f, 0.03f, 0.3f), mDarkPlastic, new Vector3(0, 0.06f, 0), new Vector3(0, i * 72f, 0)).transform.localPosition += Quaternion.Euler(0, i * 72f, 0) * new Vector3(0, 0, 0.15f);
        }

        static Transform Coworker(Transform parent, Vector3 pos, int seed)
        {
            var g = Group("Coworker", parent, pos).transform;
            Chair(parent, pos + new Vector3(0, 0, -0.02f), 0);
            var body = Group("Body", g).transform;
            Part("Torso", body, primCapsule, mCloth, new Vector3(0, 0.86f, 0.02f), new Vector3(10, 0, 0), new Vector3(0.38f, 0.32f, 0.24f));
            Part("Neck", body, primCapsule, mSkin, new Vector3(0, 1.19f, 0.06f), default, new Vector3(0.09f, 0.06f, 0.09f));
            var head = Group("Head", body, new Vector3(0, 1.3f, 0.07f)).transform;
            Part("Skull", head, primSphere, mHair, Vector3.zero, default, new Vector3(0.175f, 0.215f, 0.2f));
            Part("Ears", head, primSphere, mSkin, new Vector3(0, -0.01f, 0.01f), default, new Vector3(0.19f, 0.05f, 0.04f));
            Part("HeadsetBand", head, Box(0.2f, 0.012f, 0.025f), mDarkPlastic, new Vector3(0, 0.1f, 0.0f));
            Part("CupL", head, Keep(MeshKit.Cylinder(0.03f, 0.02f, 12, "Cup")), mDarkPlastic, new Vector3(-0.1f, 0, 0.0f), new Vector3(0, 0, 90));
            Part("CupR", head, Keep(MeshKit.Cylinder(0.03f, 0.02f, 12, "Cup")), mDarkPlastic, new Vector3(0.12f, 0, 0.0f), new Vector3(0, 0, 90));
            Part("Mic", head, Box(0.006f, 0.006f, 0.12f), mDarkPlastic, new Vector3(-0.1f, -0.05f, 0.08f), new Vector3(10, 15, 0));
            Part("ArmL", body, primCapsule, mCloth, new Vector3(-0.2f, 0.92f, 0.2f), new Vector3(70, 10, 0), new Vector3(0.09f, 0.2f, 0.09f));
            Part("ArmR", body, primCapsule, mCloth, new Vector3(0.2f, 0.92f, 0.2f), new Vector3(70, -10, 0), new Vector3(0.09f, 0.2f, 0.09f));
            var idle = body.gameObject.AddComponent<CoworkerIdle>();
            idle.head = head;
            return head;
        }

        internal struct TvRefs { public Transform screen; }

        internal static TvRefs BuildTv(Transform room)
        {
            var tv = Group("CeilingTV", room, new Vector3(0.6f, 2.16f, 3.05f), new Vector3(8, 11, 0)).transform;
            Part("Pole", room, Keep(MeshKit.Cylinder(0.025f, 0.4f, 12, "TvPole")), mMetal, new Vector3(0.6f, 2.36f, 3.1f));
            Part("Mount", tv, Box(0.3f, 0.2f, 0.04f), mMetal, new Vector3(0, 0.12f, 0.06f));
            Part("Body", tv, Box(1.46f, 0.86f, 0.06f), mTvBody, Vector3.zero);
            var screenMesh = Keep(MeshKit.CurvedScreen(1.40f, 0.7875f, 0f, 1, 1, "TvScreen"));
            var screen = Part("Screen", tv, screenMesh, mTvScreen, new Vector3(0, 0.01f, -0.031f), default, null, false);
            Part("Logo", tv, Box(0.06f, 0.012f, 0.002f), mTrim, new Vector3(0, -0.415f, -0.031f));

            var glowGo = Group("TvGlow", tv, new Vector3(0, -0.1f, -0.35f));
            var l = glowGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 3.6f;
            l.intensity = 0.8f;
            l.color = new Color(0.55f, 0.75f, 0.85f);
            l.shadows = LightShadows.None;
            var glow = tv.gameObject.AddComponent<TvGlow>();
            glow.glow = l;
            glow.screen = screen.GetComponent<Renderer>();
            glow.intensity = 2.5f;
            return new TvRefs { screen = screen.transform };
        }
    }
}
