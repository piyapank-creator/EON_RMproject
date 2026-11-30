#if UNITY_EDITOR
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using EON.Core;
using EON.Player;

namespace EON.EditorTools
{
    /// <summary>
    /// สร้าง Player prefab + Test Arena (WBS 2.1.x) ด้วยคลิกเดียว: เมนู EON > Phase 1 > Build Test Arena (2.1)
    /// รันซ้ำได้ ไฟล์ที่มีอยู่แล้วจะถูกใช้ต่อ ยกเว้นฉากกับ prefab ที่จะสร้างใหม่
    /// </summary>
    public static class Phase1SceneBuilder
    {
        private const string SpritePath = "Assets/Art/Sprites/Placeholder_Square.png";
        private const string MovementPath = "Assets/Data/Classes/PlayerMovementData.asset";
        private const string AnimatorPath = "Assets/Animations/Player_Animator.controller";
        private const string InputPath = "Assets/Settings/EON_Input.inputactions";
        private const string PrefabPath = "Assets/Prefabs/Player.prefab";
        private const string ScenePath = "Assets/Scenes/Scn_TestArena.unity";

        private const float ArenaW = 24f;
        private const float ArenaH = 16f;

        [MenuItem("EON/Phase 1/Build Test Arena (2.1)")]
        public static void Build()
        {
            EnsureFolder("Assets/Art/Sprites");
            EnsureFolder("Assets/Data/Classes");
            EnsureFolder("Assets/Animations");
            EnsureFolder("Assets/Prefabs");
            EnsureFolder("Assets/Scenes");

            var sprite = EnsurePlaceholderSprite();
            var movement = EnsureMovementData();
            var controller = EnsureAnimatorController();
            var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (input == null)
            {
                Debug.LogError($"[EON] ไม่พบ {InputPath}");
                return;
            }

            var playerPrefab = BuildPlayerPrefab(sprite, movement, controller, input);
            BuildScene(sprite, playerPrefab);
            Debug.Log("[EON] สร้าง Scn_TestArena เสร็จแล้ว กด Play เพื่อทดสอบ");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            var name = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static Sprite EnsurePlaceholderSprite()
        {
            if (!File.Exists(SpritePath))
            {
                var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                var px = new Color32[32 * 32];
                for (var i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(px);
                tex.Apply();
                File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(SpritePath);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 32;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        }

        private static PlayerMovementData EnsureMovementData()
        {
            var data = AssetDatabase.LoadAssetAtPath<PlayerMovementData>(MovementPath);
            if (data != null) return data;
            data = ScriptableObject.CreateInstance<PlayerMovementData>();
            AssetDatabase.CreateAsset(data, MovementPath);
            return data;
        }

        private static AnimatorController EnsureAnimatorController()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimatorPath);
            if (existing != null) return existing;

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(AnimatorPath);
            ctrl.AddParameter("State", AnimatorControllerParameterType.Int);
            ctrl.AddParameter("FaceX", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("FaceY", AnimatorControllerParameterType.Float);

            var sm = ctrl.layers[0].stateMachine;
            var names = new[] { "Idle", "Move", "Dash", "Attack", "Hurt", "Dead" };
            for (var i = 0; i < names.Length; i++)
            {
                var state = sm.AddState(names[i], new Vector3(250, 60 + i * 50, 0));
                if (i == 0) sm.defaultState = state;
                var t = sm.AddAnyStateTransition(state);
                t.hasExitTime = false;
                t.duration = 0f;
                t.canTransitionToSelf = false;
                t.AddCondition(AnimatorConditionMode.Equals, i, "State");
            }
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static GameObject BuildPlayerPrefab(
            Sprite sprite, PlayerMovementData movement, AnimatorController controller, InputActionAsset input)
        {
            var go = new GameObject("Player");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 10;
            go.transform.localScale = new Vector3(0.8f, 0.8f, 1f);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = Vector2.one;

            var animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            var stats = go.AddComponent<PlayerStats>();
            SetField(stats, "_movement", movement);

            var reader = go.AddComponent<PlayerInputReader>();
            SetField(reader, "_actions", input);

            go.AddComponent<PlayerDash>();
            go.AddComponent<PlayerController>();

            var driver = go.AddComponent<PlayerAnimatorDriver>();
            SetField(driver, "_animator", animator);
            SetField(driver, "_sprite", sr);

            go.AddComponent<PlayerDebugOverlay>();
            go.AddComponent<PlayerTestHarness>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void SetField(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildScene(Sprite sprite, GameObject playerPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // แสง Global สำหรับ 2D Renderer
            var lightGo = new GameObject("Global Light 2D");
            var light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;

            // พื้น + กำแพง + สิ่งกีดขวาง
            var arena = new GameObject("Arena");
            MakeBlock(arena.transform, "Floor", sprite, new Color(0.16f, 0.17f, 0.2f), Vector2.zero,
                new Vector2(ArenaW, ArenaH), -10, false);
            var wallColor = new Color(0.45f, 0.45f, 0.5f);
            const float t = 1f;
            MakeBlock(arena.transform, "Wall_N", sprite, wallColor, new Vector2(0, ArenaH / 2 + t / 2), new Vector2(ArenaW + 2 * t, t), 0, true);
            MakeBlock(arena.transform, "Wall_S", sprite, wallColor, new Vector2(0, -ArenaH / 2 - t / 2), new Vector2(ArenaW + 2 * t, t), 0, true);
            MakeBlock(arena.transform, "Wall_W", sprite, wallColor, new Vector2(-ArenaW / 2 - t / 2, 0), new Vector2(t, ArenaH), 0, true);
            MakeBlock(arena.transform, "Wall_E", sprite, wallColor, new Vector2(ArenaW / 2 + t / 2, 0), new Vector2(t, ArenaH), 0, true);
            MakeBlock(arena.transform, "Obstacle_1", sprite, wallColor, new Vector2(-5, 3), new Vector2(2, 2), 0, true);
            MakeBlock(arena.transform, "Obstacle_2", sprite, wallColor, new Vector2(5, -2), new Vector2(3, 1), 0, true);
            MakeBlock(arena.transform, "Obstacle_3", sprite, wallColor, new Vector2(0, -5), new Vector2(1, 3), 0, true);

            // ขอบเขตกล้อง
            var bounds = new GameObject("CameraBounds");
            var poly = bounds.AddComponent<PolygonCollider2D>();
            poly.isTrigger = true;
            poly.points = new[]
            {
                new Vector2(-ArenaW / 2, -ArenaH / 2), new Vector2(-ArenaW / 2, ArenaH / 2),
                new Vector2(ArenaW / 2, ArenaH / 2), new Vector2(ArenaW / 2, -ArenaH / 2)
            };

            // ผู้เล่น
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.position = new Vector3(0, 0, 0);

            // กล้องหลัก + Cinemachine
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0, 0, -10);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();

            var cmGo = new GameObject("CM_Player");
            cmGo.transform.position = new Vector3(0, 0, -10);
            var cm = cmGo.AddComponent<CinemachineCamera>();
            cm.Follow = player.transform;
            cm.Lens.OrthographicSize = 5f;

            var composer = cmGo.AddComponent<CinemachinePositionComposer>();
            composer.Damping = new Vector3(0.5f, 0.5f, 0f);

            var confiner = cmGo.AddComponent<CinemachineConfiner2D>();
            confiner.BoundingShape2D = poly;
            confiner.InvalidateBoundingShapeCache();

            cmGo.AddComponent<CinemachineImpulseListener>();
            cmGo.AddComponent<CinemachineImpulseSource>();
            var shake = cmGo.AddComponent<CameraShake>();
            SetField(shake, "_shakeOnPlayerHurt", player.GetComponent<PlayerController>());

            EditorSceneManager.SaveScene(scene, ScenePath);

            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == ScenePath))
            {
                list.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = list.ToArray();
            }
        }

        private static void MakeBlock(Transform parent, string name, Sprite sprite, Color color,
            Vector2 pos, Vector2 size, int order, bool solid)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            // สไปรต์ 32px = 1 หน่วย จึงใช้ scale เป็นขนาดจริง
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            if (solid) go.AddComponent<BoxCollider2D>();
        }
    }
}
#endif
