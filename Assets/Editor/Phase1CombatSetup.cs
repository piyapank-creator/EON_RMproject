#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using EON.Combat;
using EON.Enemies;
using EON.Player;

namespace EON.EditorTools
{
    /// <summary>
    /// ตั้งค่าระบบต่อสู้ (WBS 2.2) ด้วยคลิกเดียว: เมนู EON > Phase 1 > Setup Combat (2.2)
    /// สร้าง AttackData 3 ท่า, prefab หุ่นซ้อม 2 แบบ, ใส่ Health/Hurtbox/Attack ให้ Player prefab,
    /// วางหุ่นและ HUD ใน Scn_TestArena รันซ้ำได้ (ไม่ทับค่าที่ปรับใน AttackData)
    /// </summary>
    public static class Phase1CombatSetup
    {
        private const string DataDir = "Assets/Data/Combat";
        private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
        private const string DummyPath = "Assets/Prefabs/Enemy_TrainingDummy.prefab";
        private const string MeleePath = "Assets/Prefabs/Enemy_TrainingMelee.prefab";
        private const string SpritePath = "Assets/Art/Sprites/Placeholder_Square.png";
        private const string ScenePath = "Assets/Scenes/Scn_TestArena.unity";

        [MenuItem("EON/Phase 1/Setup Combat (2.2)")]
        public static void Setup()
        {
            EnsureFolder(DataDir);
            var steps = new[]
            {
                EnsureAttack("Knight_Attack1", a => { a.DisplayName = "ฟันลง"; a.Shape = AttackShape.Arc; a.DamageMultiplier = 1.0f; a.Range = 0.95f; a.ArcDegrees = 110f; a.ActiveStart = 0.40f; a.ActiveEnd = 0.70f; a.Knockback = 6f; a.HitStop = 0.05f; a.CameraShake = 0.2f; }),
                EnsureAttack("Knight_Attack2", a => { a.DisplayName = "ก้มฟันแนวนอน"; a.Shape = AttackShape.Arc; a.DamageMultiplier = 1.15f; a.Range = 1.05f; a.ArcDegrees = 170f; a.ActiveStart = 0.40f; a.ActiveEnd = 0.75f; a.Knockback = 6.5f; a.HitStop = 0.06f; a.CameraShake = 0.25f; }),
                EnsureAttack("Knight_Attack3", a => { a.DisplayName = "แทงพุ่ง"; a.Shape = AttackShape.Box; a.DamageMultiplier = 1.7f; a.Range = 1.2f; a.Width = 0.6f; a.ActiveStart = 0.40f; a.ActiveEnd = 0.65f; a.Knockback = 10f; a.HitStop = 0.09f; a.CameraShake = 0.45f; a.CritChance = 0.15f; }),
            };

            SetupPlayerPrefab(steps);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            var dummy = BuildDummy(DummyPath, "Enemy_TrainingDummy", sprite, false, new Color(0.75f, 0.58f, 0.36f));
            var melee = BuildDummy(MeleePath, "Enemy_TrainingMelee", sprite, true, new Color(0.62f, 0.32f, 0.38f));
            SetupScene(dummy, melee);
            AssetDatabase.SaveAssets();
            Debug.Log("[EON] ตั้งค่าระบบต่อสู้ 2.2 เสร็จแล้ว: ฟันหุ่นด้วย LMB/J, ศัตรูสีแดงโจมตีกลับ ทดสอบกัน/Dash ได้ (ตายแล้วกด R)");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static AttackData EnsureAttack(string name, System.Action<AttackData> init)
        {
            var path = $"{DataDir}/{name}.asset";
            var a = AssetDatabase.LoadAssetAtPath<AttackData>(path);
            if (a != null) return a;             // ไม่ทับค่าที่ทีมปรับแล้ว
            a = ScriptableObject.CreateInstance<AttackData>();
            init(a);
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        private static void SetupPlayerPrefab(AttackData[] steps)
        {
            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            if (root.GetComponent<Health>() == null) root.AddComponent<Health>();
            if (root.GetComponent<PlayerDamageable>() == null) root.AddComponent<PlayerDamageable>();
            var melee = root.GetComponent<PlayerMeleeAttack>();
            if (melee == null) melee = root.AddComponent<PlayerMeleeAttack>();
            var so = new SerializedObject(melee);
            var arr = so.FindProperty("_steps");
            arr.arraySize = steps.Length;
            for (var i = 0; i < steps.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = steps[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            var hb = root.transform.Find("Hurtbox");
            if (hb == null)
            {
                var go = new GameObject("Hurtbox");
                go.transform.SetParent(root.transform, false);
                hb = go.transform;
            }
            if (!hb.TryGetComponent(out BoxCollider2D col)) col = hb.gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.5f, 1.0f);
            col.offset = new Vector2(0f, 0.6f);
            if (hb.GetComponent<Hurtbox>() == null) hb.gameObject.AddComponent<Hurtbox>();

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static GameObject BuildDummy(string path, string name, Sprite sprite, bool attacks, Color color)
        {
            var root = new GameObject(name);
            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f; rb.freezeRotation = true; rb.linearDamping = 10f;

            var body = root.AddComponent<BoxCollider2D>();      // collider ที่เท้า ใช้ชน/กันทะลุ
            body.size = new Vector2(0.7f, 0.35f);
            body.offset = new Vector2(0f, 0.18f);

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            visual.transform.localScale = new Vector3(0.8f, 1.2f, 1f);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = sprite; sr.sortingOrder = 9; sr.color = color;

            var hurt = new GameObject("Hurtbox");
            hurt.transform.SetParent(root.transform, false);
            var hc = hurt.AddComponent<BoxCollider2D>();
            hc.isTrigger = true; hc.size = new Vector2(0.8f, 1.2f); hc.offset = new Vector2(0f, 0.6f);
            hurt.AddComponent<Hurtbox>();

            var health = root.AddComponent<Health>();
            var hso = new SerializedObject(health);
            hso.FindProperty("_maxHealth").floatValue = attacks ? 80f : 120f;
            hso.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<WorldHealthBar>();
            var dummy = root.AddComponent<TrainingDummy>();
            var dso = new SerializedObject(dummy);
            dso.FindProperty("_sprite").objectReferenceValue = sr;
            dso.FindProperty("_baseColor").colorValue = color;
            dso.FindProperty("_attacksPlayer").boolValue = attacks;
            dso.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void SetupScene(GameObject dummy, GameObject melee)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var go in scene.GetRootGameObjects())
                if (go.name.StartsWith("Dummy_") || go.name == "HUD") Object.DestroyImmediate(go);

            Spawn(dummy, "Dummy_A", new Vector2(4f, 1f));
            Spawn(dummy, "Dummy_B", new Vector2(-4f, 2f));
            Spawn(melee, "Dummy_Melee_A", new Vector2(0f, 5f));
            Spawn(melee, "Dummy_Melee_B", new Vector2(7f, -3f));

            var hud = new GameObject("HUD");
            hud.AddComponent<PlayerHud>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void Spawn(GameObject prefab, string name, Vector2 pos)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.position = pos;
        }
    }
}
#endif
