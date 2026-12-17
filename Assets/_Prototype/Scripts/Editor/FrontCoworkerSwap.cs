using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Prototype.Editor
{
    // 플레이어 바로 앞자리(22번, 칸막이 B줄 가운데) 동료를
    // 도형 실루엣 → NPC15 모델(구식 CRT를 보며 키보드를 치는 반복 동작)로 바꾼다.
    // 기존 도형 부품은 지우지 않고 꺼 두기만 한다(되돌리기 메뉴 있음).
    // Coworker > Body > Head 구조는 그대로 둔다(목소리 위치·숨쉬기·쓰러짐 연출이 이 구조를 쓴다).
    public static class FrontCoworkerSwap
    {
        const string Dir = "Assets/_Prototype/Characters/NPC15";
        const string Fbx = Dir + "/NPC15_SeatedTyping.fbx";
        const string Ctrl = Dir + "/NPC15_SitTyping.controller";
        const string ModelName = "NPC15_SeatedTyping";
        static readonly Vector3 FrontDeskPos = new Vector3(0f, 0f, 2.0f);   // 22번 칸막이 위치

        static readonly string[] BodyParts = { "Torso", "Neck", "ArmL", "ArmR" };
        static readonly string[] HeadParts = { "Skull", "Ears", "HeadsetBand", "CupL", "CupR", "Mic" };

        const string ProtoScene = "Assets/_Prototype/Scenes/강한아_Test.unity";

        // _Prototype/Scenes/강한아_Test 에 적용하고 저장한다(열려 있지 않으면 잠깐 열었다 닫음)
        [MenuItem("Tools/Game/Prototype/Front Coworker/Apply To _Prototype 강한아_Test (Save)")]
        static void ApplyToProtoScene()
        {
            if (Application.isPlaying) { Debug.LogWarning("[FrontCoworkerSwap] 플레이 모드를 끄고 실행하세요."); return; }
            var sc = SceneManager.GetSceneByPath(ProtoScene);
            bool opened = false;
            if (!sc.isLoaded) { sc = EditorSceneManager.OpenScene(ProtoScene, OpenSceneMode.Additive); opened = true; }
            if (!Swap(sc)) { if (opened) EditorSceneManager.CloseScene(sc, true); return; }
            EditorSceneManager.SaveScene(sc);
            if (opened) EditorSceneManager.CloseScene(sc, true);
            Debug.Log("[FrontCoworkerSwap] " + ProtoScene + " 에 적용하고 저장했습니다.");
        }

        [MenuItem("Tools/Game/Prototype/Front Coworker/Swap To NPC15 (Active Scene)")]
        static void SwapActive()
        {
            if (Application.isPlaying) { Debug.LogWarning("[FrontCoworkerSwap] 플레이 모드를 끄고 실행하세요."); return; }
            Swap(SceneManager.GetActiveScene());
        }

        static bool Swap(Scene scene)
        {
            SetupImport();
            var clip = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            if (prefab == null || clip == null) { Debug.LogError("[FrontCoworkerSwap] FBX 또는 애니메이션을 찾지 못했습니다: " + Fbx); return false; }

            var desk = FindFrontDesk(scene);
            if (desk == null) { Debug.LogError("[FrontCoworkerSwap] 앞자리(22번) 칸막이를 찾지 못했습니다: " + scene.path); return false; }
            var coworker = desk.Find("Coworker");
            var body = coworker.Find("Body");
            var head = body.Find("Head");

            var old = body.Find(ModelName);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            foreach (var n in BodyParts) SetActive(body.Find(n), false);
            foreach (var n in HeadParts) SetActive(head.Find(n), false);
            SetActive(desk.Find("Keyboard"), true);   // 원래 키보드·CRT를 그대로 쓴다

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, body);
            Undo.RegisterCreatedObjectUndo(go, "Swap Front Coworker");
            go.name = ModelName;
            go.transform.localPosition = new Vector3(0f, 0f, -0.02f);   // 의자 중심
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var anim = go.GetComponent<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = Controller(clip);
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            FaceDesk(go.transform, body);
            Materials(go);

            // 목소리 위치(Head)를 새 모델 머리 높이로
            var headBone = go.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Head");
            if (headBone != null) { Undo.RecordObject(head, "Swap Front Coworker"); head.position = headBone.position + Vector3.up * 0.08f; }

            EditorSceneManager.MarkSceneDirty(desk.gameObject.scene);
            Selection.activeGameObject = go;
            Debug.Log("[FrontCoworkerSwap] 22번 자리를 NPC15로 바꿨습니다: " + scene.path);
            return true;
        }

        [MenuItem("Tools/Game/Prototype/Front Coworker/Revert To Primitive (Active Scene)")]
        static void Revert()
        {
            var desk = FindFrontDesk(SceneManager.GetActiveScene());
            if (desk == null) return;
            var body = desk.Find("Coworker/Body");
            var head = body.Find("Head");
            var m = body.Find(ModelName);
            if (m != null) Undo.DestroyObjectImmediate(m.gameObject);
            foreach (var n in BodyParts) SetActive(body.Find(n), true);
            foreach (var n in HeadParts) SetActive(head.Find(n), true);
            SetActive(desk.Find("Keyboard"), true);
            Undo.RecordObject(head, "Revert Front Coworker");
            head.localPosition = new Vector3(0f, 1.3f, 0.07f);
            EditorSceneManager.MarkSceneDirty(desk.gameObject.scene);
        }

        static Transform FindFrontDesk(Scene scene)
        {
            Transform best = null; float bestD = 0.3f;
            if (!scene.IsValid() || !scene.isLoaded) return null;
            foreach (var t in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)))
            {
                if (t.Find("Coworker/Body/Head") == null) continue;
                float d = Vector2.Distance(new Vector2(t.position.x, t.position.z), new Vector2(FrontDeskPos.x, FrontDeskPos.z));
                if (d < bestD) { bestD = d; best = t; }
            }
            return best;
        }

        static void SetupImport()
        {
            var imp = AssetImporter.GetAtPath(Fbx) as ModelImporter;
            if (imp == null) { AssetDatabase.ImportAsset(Fbx); imp = AssetImporter.GetAtPath(Fbx) as ModelImporter; }
            if (imp == null) return;
            bool dirty = false;
            if (imp.animationType != ModelImporterAnimationType.Generic) { imp.animationType = ModelImporterAnimationType.Generic; dirty = true; }
            var clips = imp.clipAnimations.Length > 0 ? imp.clipAnimations : imp.defaultClipAnimations;
            foreach (var c in clips) if (!c.loopTime) { c.loopTime = true; dirty = true; }
            if (dirty) { imp.clipAnimations = clips; imp.SaveAndReimport(); }
        }

        static RuntimeAnimatorController Controller(AnimationClip clip)
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Ctrl);
            if (ac == null) ac = AnimatorController.CreateAnimatorControllerAtPathWithClip(Ctrl, clip);
            return ac;
        }

        // 손이 있는 쪽(앞)이 책상(+Z)을 보도록 돌린다
        static void FaceDesk(Transform model, Transform body)
        {
            var bones = model.GetComponentsInChildren<Transform>();
            var hips = bones.FirstOrDefault(t => t.name == "Hips");
            var hand = bones.FirstOrDefault(t => t.name == "LowerArm.L");
            if (hips == null || hand == null) return;
            var anim = model.GetComponent<Animator>();
            var clip = anim.runtimeAnimatorController.animationClips.FirstOrDefault();
            if (clip != null) clip.SampleAnimation(model.gameObject, 0f);
            var fwd = Vector3.ProjectOnPlane(hand.position - hips.position, Vector3.up);
            var want = Vector3.ProjectOnPlane(body.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-6f) return;
            float yaw = Vector3.SignedAngle(fwd, want, Vector3.up);
            model.Rotate(Vector3.up, Mathf.Round(yaw / 90f) * 90f, Space.World);
        }

        static void Materials(GameObject go)
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) return;
            // 사람: 원본 텍스처를 쓰는 URP Lit
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/NPC15_Albedo.png");
            var skin = Mat(Dir + "/NPC15_Body.mat", lit, Color.white, Color.black);
            if (tex != null) { skin.SetTexture("_BaseMap", tex); skin.SetFloat("_Smoothness", 0.15f); }
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Undo.RecordObject(r, "Swap Front Coworker");
                r.sharedMaterials = Enumerable.Repeat(skin, r.sharedMaterials.Length).ToArray();
            }
        }

        static Material Mat(string path, Shader shader, Color baseCol, Color emit)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", baseCol);
            m.SetFloat("_Smoothness", 0.35f);
            if (emit.maxColorComponent > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emit);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static void SetActive(Transform t, bool on)
        {
            if (t == null || t.gameObject.activeSelf == on) return;
            Undo.RecordObject(t.gameObject, "Swap Front Coworker");
            t.gameObject.SetActive(on);
        }
    }
}
