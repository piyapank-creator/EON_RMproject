using System;
using UnityEngine;

namespace EON.Enemies
{
    public enum EnemyView { Front, Back, Side }
    public enum EnemyAnim { Idle, Walk, Telegraph, Attack, Hurt, Death }

    /// <summary>
    /// เล่นสไปรต์ศัตรูทีละเฟรม (ไม่ใช้ Animator): เลือกมุมมองจากทิศที่หัน (หน้า/หลัง/ข้าง + flipX) แล้วเล่น clip ตามสถานะ
    /// สไปรต์ถูกผูกโดยเมนู "EON ▸ Phase 2 ▸ Setup Enemy (Reaver)"
    /// </summary>
    public class EnemySpriteAnimator : MonoBehaviour
    {
        [Serializable]
        public class Clip
        {
            public EnemyView View;
            public EnemyAnim Anim;
            public Sprite[] Frames;
            public float Fps = 8f;
            public bool Loop = true;
        }

        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Clip[] _clips;

        private EnemyView _view = EnemyView.Front;
        private bool _flip;
        private EnemyAnim _anim = EnemyAnim.Idle;
        private float _time;
        private Clip _current;
        private Color _tint = Color.white;

        public SpriteRenderer Renderer => _renderer;
        public bool Finished { get; private set; }
        public EnemyAnim Current => _anim;

        /// <summary>เวลาเล่นต่อ clip ปัจจุบัน (วินาที) — ใช้ให้ AI ซิงก์ช่วงโจมตีกับภาพ</summary>
        public float ClipLength(EnemyAnim a)
        {
            foreach (var c in _clips)
                if (c.Anim == a && c.Frames != null && c.Frames.Length > 0) return c.Frames.Length / Mathf.Max(0.01f, c.Fps);
            return 0f;
        }

        /// <summary>ปรับความเร็ว clip ให้เล่นจบพอดีใน seconds วินาที (ซิงก์ภาพกับเวลาของ AI)</summary>
        public void FitDuration(EnemyAnim a, float seconds)
        {
            if (_clips == null || seconds <= 0f) return;
            foreach (var c in _clips)
                if (c.Anim == a && c.Frames != null && c.Frames.Length > 0) c.Fps = c.Frames.Length / seconds;
        }

        private void Awake()
        {
            if (_renderer == null) _renderer = GetComponentInChildren<SpriteRenderer>();
            Resolve();
        }

        public void SetTint(Color c) { _tint = c; if (_renderer != null) _renderer.color = c; }

        /// <summary>ตั้งทิศที่หัน (เวกเตอร์ในโลก) — เลือกมุมมองแบบ 4 ทิศ</summary>
        public void Face(Vector2 dir)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            var ax = Mathf.Abs(dir.x); var ay = Mathf.Abs(dir.y);
            EnemyView v; bool flip = _flip;
            if (ax >= ay * 0.85f) { v = EnemyView.Side; flip = dir.x < 0f; }
            else v = dir.y < 0f ? EnemyView.Front : EnemyView.Back;
            // hysteresis: ไม่สลับมุมมองถี่ๆ ตอนอยู่ใกล้เส้นแบ่ง
            if (v != _view)
            {
                if (_view == EnemyView.Side && ax > ay * 0.65f) v = _view;
                else if (_view != EnemyView.Side && ax < ay * 1.05f) v = _view;
            }
            if (v == _view && flip == _flip) return;
            _view = v; _flip = flip;
            Resolve();
        }

        public void Play(EnemyAnim a, bool restart = false)
        {
            if (_anim == a && !restart) return;
            _anim = a; _time = 0f; Finished = false;
            Resolve();
        }

        private void Resolve()
        {
            _current = null;
            if (_clips == null) return;
            foreach (var c in _clips) if (c.View == _view && c.Anim == _anim) { _current = c; break; }
            Apply();
        }

        private void Update()
        {
            if (_current == null || _current.Frames == null || _current.Frames.Length == 0) return;
            _time += Time.deltaTime;
            Apply();
        }

        private void Apply()
        {
            if (_renderer == null || _current == null || _current.Frames == null || _current.Frames.Length == 0) return;
            var n = _current.Frames.Length;
            var f = Mathf.FloorToInt(_time * _current.Fps);
            if (_current.Loop) f %= n;
            else if (f >= n) { f = n - 1; Finished = true; }
            _renderer.sprite = _current.Frames[f];
            _renderer.flipX = _flip;
            _renderer.color = _tint;
        }
    }
}
