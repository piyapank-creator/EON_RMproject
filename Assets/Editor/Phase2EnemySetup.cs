#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using EON.Combat;
using EON.Enemies;

namespace EON.EditorTools
{
    /// <summary>เมนู "EON ▸ Phase 2 ▸ Setup Enemy (Reaver)": ตั้งค่า import สไปรต์ 96×128, สร้าง Prefab Enemy_Reaver, วางในฉาก Scn_TestArena</summary>
    public static class Phase2EnemySetup
    {
        private const string SpriteDir = "Assets/Art/Sprites/Enemies/Reaver";
        private const string PrefabPath = "Assets/Prefabs/Enemy_Reaver.prefab";
        private const string ScenePath = "Assets/Scenes/Scn_TestArena.unity";
        private static readonly Vector2 Pivot = new Vector2(0.5f, 10f / 128f);   // เท้าอยู่ y≈118 จาก 128

        private static readonly (string anim, EnemyAnim e, float fps, bool loop)[] Anims =
        {
            ("idle", EnemyAnim.Idle, 5f, true),
            ("walk", EnemyAnim.Walk, 9f, true),
            ("telegraph", EnemyAnim.Telegraph, 4f / 0.7f, false),
            ("attack", EnemyAnim.Attack, 12f, false),
            ("hurt", EnemyAnim.Hurt, 8f, false),
            ("death", EnemyAnim.Death, 9f, false),
        };

        [MenuItem("EON/Phase 2/Setup Enemy (Reaver)")]
        public static void Run()
        {
            ImportSprites();
            var prefab = BuildPrefab();
            SetupScene(prefab);
            AssetDatabase.SaveAssets();
            Debug.Log("[Phase2] Enemy_Reaver พร้อมใช้งาน — เปิด Scn_TestArena แล้วกด Play");
        }

        private static void ImportSprites()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 96f;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                var ts = new TextureImporterSettings();
                imp.ReadTextureSettings(ts);
                ts.spriteAlignment = (int)SpriteAlignment.Custom;
                ts.spritePivot = Pivot;
                imp.SetTextureSettings(ts);
                imp.SaveAndReimport();
            }
        }

        private static Sprite[] Frames(string view, string anim)
        {
            var list = new List<Sprite>();
            for (var i = 1; i < 20; i++)
            {
                var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteDir}/enemy_reaver_{view}_{anim}_{i:00}.png");
                if (s == null) break;
                list.Add(s);
            }
            return list.ToArray();
        }

        private static GameObject BuildPrefab()
        {
            Directory.CreateDirectory("Assets/Prefabs");
            var root = new GameObject("Enemy_Reaver");
            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f; rb.freezeRotation = true;

            var body = root.AddComponent<BoxCollider2D>();
            body.size = new Vector2(0.6f, 0.35f); body.offset = new Vector2(0f, 0.18f);

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(root.transform, false);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 9;
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteDir}/enemy_reaver_front_idle_01.png");

            var hurt = new GameObject("Hurtbox");
            hurt.transform.SetParent(root.transform, false);
            var hc = hurt.AddComponent<BoxCollider2D>();
            hc.isTrigger = true; hc.size = new Vector2(0.6f, 1.15f); hc.offset = new Vector2(0f, 0.65f);
            hurt.AddComponent<Hurtbox>();

            root.AddComponent<Health>();
            root.AddComponent<WorldHealthBar>();
            var anim = root.AddComponent<EnemySpriteAnimator>();
            root.AddComponent<EnemyMelee>();

            var so = new SerializedObject(anim);
            so.FindProperty("_renderer").objectReferenceValue = sr;
            var clips = so.FindProperty("_clips");
            var entries = new List<(EnemyView v, string vn, string an, EnemyAnim e, float fps, bool loop)>();
            foreach (var (an, e, fps, loop) in Anims)
            {
                entries.Add((EnemyView.Front, "front", an, e, fps, loop));
                entries.Add((EnemyView.Back, "back", an, e, fps, loop));
                entries.Add((EnemyView.Side, "side", an, e, fps, loop));
            }
            clips.arraySize = entries.Count;
            for (var i = 0; i < entries.Count; i++)
            {
                var c = clips.GetArrayElementAtIndex(i);
                var en = entries[i];
                c.FindPropertyRelative("View").enumValueIndex = (int)en.v;
                c.FindPropertyRelative("Anim").enumValueIndex = (int)en.e;
                c.FindPropertyRelative("Fps").floatValue = en.fps;
                c.FindPropertyRelative("Loop").boolValue = en.loop;
                var fr = Frames(en.vn, en.an);
                var arr = c.FindPropertyRelative("Frames");
                arr.arraySize = fr.Length;
                for (var k = 0; k < fr.Length; k++) arr.GetArrayElementAtIndex(k).objectReferenceValue = fr[k];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void SetupScene(GameObject prefab)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var go in scene.GetRootGameObjects())
                if (go.name.StartsWith("Reaver_") || go.name.StartsWith("Dummy_Melee_")) Object.DestroyImmediate(go);

            Spawn(prefab, "Reaver_A", new Vector2(0f, 5f));
            Spawn(prefab, "Reaver_B", new Vector2(7f, -3f));
            Spawn(prefab, "Reaver_C", new Vector2(-6f, -4f));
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
