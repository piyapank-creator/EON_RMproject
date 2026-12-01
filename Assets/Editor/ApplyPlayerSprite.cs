using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using EON.Player;

namespace EON.EditorTools
{
    /// <summary>
    /// นำเข้าเฟรมอัศวิน (Ashen Knight) ตั้งค่า import สร้าง AnimationClip + Animator state แล้วใส่เข้า Player prefab
    /// เฟรมอยู่ที่ Assets/Art/Sprites/Player/knight_{idle,walk,attack,dash,guard,hurt}_NN.png (canvas 176x176, PPU 96)
    /// รันซ้ำได้ (idempotent)
    /// </summary>
    public static class ApplyPlayerSprite
    {
        private const string SpriteDir = "Assets/Art/Sprites/Player";
        private const string AnimDir = "Assets/Animations/Player";
        private const string ControllerPath = "Assets/Animations/Player_Animator.controller";
        private const string PrefabPath = "Assets/Prefabs/Player.prefab";

        // canvas 176x176 = ภาพเดิม 96x128 เลื่อน (40,40) → จุดหมุนอยู่ที่ตรงกลางเท้า
        private static readonly Vector2 Pivot = new Vector2(0.5165f, 0.089f);

        private struct Clip
        {
            public string Name; public string Prefix; public int Frames; public float FrameTime; public bool Loop; public float Length;
            public Clip(string name, string prefix, int frames, float frameTime, bool loop, float length = 0f)
            { Name = name; Prefix = prefix; Frames = frames; FrameTime = frameTime; Loop = loop; Length = length > 0f ? length : frames * frameTime; }
        }

        private static readonly Clip[] Clips =
        {
            new Clip("Idle",   "knight_idle",   4, 0.30f, true),
            new Clip("Move",   "knight_walk",   6, 0.09f, true),
            new Clip("Attack",  "knight_attack",  9, 0.30f / 9f, false, 0.30f),   // คอมโบท่า 1: ฟันลง
            new Clip("Attack2", "knight_attack2", 9, 0.30f / 9f, false, 0.30f),   // ท่า 2: กวาดขึ้น
            new Clip("Attack3", "knight_attack3", 9, 0.35f / 9f, false, 0.35f),   // ท่า 3: แทงพุ่ง
            new Clip("Dash",   "knight_dash",   3, 0.06f, false, 0.18f),
            new Clip("Guard",  "knight_guard",  2, 0.35f, true),
            new Clip("Hurt",   "knight_hurt",   1, 0.25f, false),
            new Clip("Dead",   "knight_hurt",   1, 1.00f, false),
        };

        [MenuItem("EON/Phase 1/Apply Ashen Knight (Sprites + Animations)")]
        public static void Apply()
        {
            AssetDatabase.Refresh();
            ImportAll();
            if (!System.IO.Directory.Exists(AnimDir)) System.IO.Directory.CreateDirectory(AnimDir);

            var clips = new Dictionary<string, AnimationClip>();
            foreach (var c in Clips) clips[c.Name] = BuildClip(c);

            var ctrl = SetupController(clips);
            SetupPrefab(ctrl);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[EON] ใส่ Ashen Knight + animation (Idle/Move/Attack/Dash/Guard/Hurt/Dead) เข้า Player prefab แล้ว");
        }

        private static void ImportAll()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                if (imp == null) continue;
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 96f;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                var s = new TextureImporterSettings();
                imp.ReadTextureSettings(s);
                s.spriteAlignment = (int)SpriteAlignment.Custom;
                s.spriteMeshType = SpriteMeshType.FullRect;
                imp.SetTextureSettings(s);
                imp.spritePivot = Pivot;
                imp.SaveAndReimport();
            }
        }

        private static Sprite LoadSprite(string prefix, int index) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteDir}/{prefix}_{index:00}.png");

        private static AnimationClip BuildClip(Clip c)
        {
            var path = $"{AnimDir}/Knight_{c.Name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
            clip.frameRate = 60f;

            var keys = new List<ObjectReferenceKeyframe>();
            for (var i = 0; i < c.Frames; i++)
                keys.Add(new ObjectReferenceKeyframe { time = i * c.FrameTime, value = LoadSprite(c.Prefix, i + 1) });
            // keyframe สุดท้ายซ้ำเพื่อกำหนดความยาวของ clip
            keys.Add(new ObjectReferenceKeyframe { time = c.Length, value = LoadSprite(c.Prefix, c.Loop ? 1 : c.Frames) });

            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = c.Loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimatorController SetupController(Dictionary<string, AnimationClip> clips)
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var has = new HashSet<string>();
            foreach (var p in ctrl.parameters) has.Add(p.name);
            if (!has.Contains("State")) ctrl.AddParameter("State", AnimatorControllerParameterType.Int);
            if (!has.Contains("FaceX")) ctrl.AddParameter("FaceX", AnimatorControllerParameterType.Float);
            if (!has.Contains("FaceY")) ctrl.AddParameter("FaceY", AnimatorControllerParameterType.Float);
            if (!has.Contains("Combo")) ctrl.AddParameter("Combo", AnimatorControllerParameterType.Int);

            var sm = ctrl.layers[0].stateMachine;
            // (ชื่อ state, ค่า State enum PlayerState, ท่าคอมโบ หรือ -1 ถ้าไม่เกี่ยว)
            // enum: Idle=0, Move=1, Dash=2, Attack=3, Hurt=4, Dead=5, Guard=6
            var defs = new (string name, int state, int combo)[]
            {
                ("Idle", 0, -1), ("Move", 1, -1), ("Dash", 2, -1),
                ("Attack", 3, 0), ("Attack2", 3, 1), ("Attack3", 3, 2),
                ("Hurt", 4, -1), ("Dead", 5, -1), ("Guard", 6, -1),
            };

            // ล้าง transition จาก Any State เดิม แล้วสร้างใหม่ให้ตรงกับ defs (รันซ้ำได้)
            foreach (var old in sm.anyStateTransitions) sm.RemoveAnyStateTransition(old);

            for (var i = 0; i < defs.Length; i++)
            {
                var d = defs[i];
                AnimatorState state = null;
                foreach (var cs in sm.states) if (cs.state.name == d.name) state = cs.state;
                if (state == null) state = sm.AddState(d.name, new Vector3(250, 60 + i * 50, 0));
                if (i == 0) sm.defaultState = state;
                state.motion = clips[d.name];

                var t = sm.AddAnyStateTransition(state);
                t.hasExitTime = false; t.duration = 0f; t.canTransitionToSelf = false;
                t.AddCondition(AnimatorConditionMode.Equals, d.state, "State");
                if (d.combo >= 0) t.AddCondition(AnimatorConditionMode.Equals, d.combo, "Combo");
            }
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        // จับคู่ knight_xxx_NN (มุมหน้า) กับ knight_back_xxx_NN (มุมหลัง) ให้ PlayerAnimatorDriver สลับตามทิศเล็ง
        private static void AssignBackSprites(GameObject root)
        {
            var driver = root.GetComponent<PlayerAnimatorDriver>();
            if (driver == null) return;
            var fronts = new List<Sprite>(); var backs = new List<Sprite>(); var sides = new List<Sprite>(); var diagFronts = new List<Sprite>(); var diagBacks = new List<Sprite>();
            foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { SpriteDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (name.StartsWith("knight_back_") || name.StartsWith("knight_side_") || name.StartsWith("knight_diag_") || name.StartsWith("knight_diagback_")) continue;
                var backPath = $"{SpriteDir}/knight_back_{name.Substring("knight_".Length)}.png";
                var front = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                var sidePath = $"{SpriteDir}/knight_side_{name.Substring("knight_".Length)}.png";
                var diagPath = $"{SpriteDir}/knight_diag_{name.Substring("knight_".Length)}.png";
                var diagBackPath = $"{SpriteDir}/knight_diagback_{name.Substring("knight_".Length)}.png";
                var diagF = AssetDatabase.LoadAssetAtPath<Sprite>(diagPath);
                var diagB = AssetDatabase.LoadAssetAtPath<Sprite>(diagBackPath);
                var back = AssetDatabase.LoadAssetAtPath<Sprite>(backPath);
                var sideSprite = AssetDatabase.LoadAssetAtPath<Sprite>(sidePath);
                if (front != null && back != null && sideSprite != null && diagF != null && diagB != null)
                { fronts.Add(front); backs.Add(back); sides.Add(sideSprite); diagFronts.Add(diagF); diagBacks.Add(diagB); }
            }
            var so = new SerializedObject(driver);
            FillArray(so.FindProperty("_frontSprites"), fronts);
            FillArray(so.FindProperty("_backSprites"), backs);
            FillArray(so.FindProperty("_sideSprites"), sides);
            FillArray(so.FindProperty("_diagFrontSprites"), diagFronts);
            FillArray(so.FindProperty("_diagBackSprites"), diagBacks);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void FillArray(SerializedProperty prop, List<Sprite> items)
        {
            prop.arraySize = items.Count;
            for (var i = 0; i < items.Count; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        private static void SetupPrefab(AnimatorController ctrl)
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var sr = root.GetComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("knight_idle", 1);
            sr.color = Color.white;
            root.transform.localScale = Vector3.one;
            if (root.GetComponent<PlayerMeleeCombo>() == null) root.AddComponent<PlayerMeleeCombo>();
            AssignBackSprites(root);
            var animator = root.GetComponent<Animator>();
            if (animator != null) animator.runtimeAnimatorController = ctrl;
            var col = root.GetComponent<BoxCollider2D>();
            col.size = new Vector2(0.5f, 0.35f);   // collider เฉพาะบริเวณเท้า (มุมมอง top-down)
            col.offset = new Vector2(0f, 0.18f);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
