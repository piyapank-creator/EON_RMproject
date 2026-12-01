using UnityEngine;

namespace EON.Player
{
    /// <summary>
    /// ส่งสถานะผู้เล่นเข้า Animator (WBS 2.1.5) พารามิเตอร์: State(int), FaceX, FaceY(float)
    /// ถ้ายังไม่มี Animator/Clip จริง จะเปลี่ยนสีสไปรต์ตามสถานะเพื่อใช้ดูตอนทดสอบ
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerAnimatorDriver : MonoBehaviour
    {
        private static readonly int StateHash = Animator.StringToHash("State");
        private static readonly int FaceXHash = Animator.StringToHash("FaceX");
        private static readonly int FaceYHash = Animator.StringToHash("FaceY");
        private static readonly int ComboHash = Animator.StringToHash("Combo");

        [SerializeField] private Animator _animator;
        [SerializeField] private SpriteRenderer _sprite;
        [SerializeField] private bool _tintByState = true;

        private PlayerController _controller;
        private bool _animatorReady;
        private float _blockFlash;
        private bool _flipX;
        private enum View { Front, Back, Side, DiagFront, DiagBack }
        private View _view = View.Front;
        private int _sector = -2;          // 8 ทิศ: 0=ขวา 1=ขวาบน 2=บน 3=ซ้ายบน 4/-4=ซ้าย -3=ซ้ายล่าง -2=ล่าง -1=ขวาล่าง

        [Header("มุมมอง: หน้า (เล็งลง) / หลัง (เล็งขึ้น) / ข้าง (เล็งซ้าย-ขวา)")]
        [Tooltip("สไปรต์มุมหน้า และมุมหลัง/ข้างที่คู่กัน (index ตรงกัน) ตั้งค่าอัตโนมัติด้วยเมนู EON > Phase 1 > Apply Ashen Knight")]
        [SerializeField] private Sprite[] _frontSprites;
        [SerializeField] private Sprite[] _backSprites;
        [SerializeField] private Sprite[] _sideSprites;
        [SerializeField] private Sprite[] _diagFrontSprites;   // เฉียงล่าง (3/4 หน้า)
        [SerializeField] private Sprite[] _diagBackSprites;    // เฉียงบน (3/4 หลัง)
        private readonly System.Collections.Generic.Dictionary<Sprite, Sprite> _backMap =
            new System.Collections.Generic.Dictionary<Sprite, Sprite>();
        private readonly System.Collections.Generic.Dictionary<Sprite, Sprite> _sideMap =
            new System.Collections.Generic.Dictionary<Sprite, Sprite>();
        private readonly System.Collections.Generic.Dictionary<Sprite, Sprite> _diagFrontMap =
            new System.Collections.Generic.Dictionary<Sprite, Sprite>();
        private readonly System.Collections.Generic.Dictionary<Sprite, Sprite> _diagBackMap =
            new System.Collections.Generic.Dictionary<Sprite, Sprite>();

        private static readonly Color[] StateColors =
        {
            Color.white,                        // Idle
            Color.white,                        // Move
            new Color(1f, 1f, 1f, 0.55f),       // Dash (i-frame)
            Color.white,                        // Attack
            new Color(1f, 0.45f, 0.45f),        // Hurt
            new Color(0.35f, 0.35f, 0.35f),     // Dead
            Color.white                         // Guard
        };

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _animatorReady = _animator != null && _animator.runtimeAnimatorController != null;
            BuildMap(_frontSprites, _backSprites, _backMap);
            BuildMap(_frontSprites, _sideSprites, _sideMap);
            BuildMap(_frontSprites, _diagFrontSprites, _diagFrontMap);
            BuildMap(_frontSprites, _diagBackSprites, _diagBackMap);
        }

        private static void BuildMap(Sprite[] fronts, Sprite[] others, System.Collections.Generic.Dictionary<Sprite, Sprite> map)
        {
            if (fronts == null || others == null) return;
            for (var i = 0; i < Mathf.Min(fronts.Length, others.Length); i++)
                if (fronts[i] != null && others[i] != null) map[fronts[i]] = others[i];
        }

        private void OnEnable()
        {
            _controller.State.StateChanged += OnStateChanged;
            _controller.Blocked += OnBlocked;
        }

        private void OnDisable()
        {
            _controller.State.StateChanged -= OnStateChanged;
            _controller.Blocked -= OnBlocked;
        }

        private void OnBlocked(Vector2 _) => _blockFlash = 0.12f;

        private void Start() => Apply(_controller.State.Current);

        private void OnStateChanged(PlayerState previous, PlayerState next) => Apply(next);

        private void Update()
        {
            // เลือกมุมมอง 8 ทิศตามทิศเล็ง (hysteresis กันสลับรัว) ขณะโจมตี/dash Facing ถูกล็อกอยู่แล้ว มุมจึงไม่เปลี่ยนกลางท่า
            var fx = _controller.Facing.x;
            var fy = _controller.Facing.y;
            UpdateView(fx, fy);
            if (_sprite != null) _sprite.flipX = _flipX;

            if (_blockFlash > 0f)
            {
                _blockFlash -= Time.deltaTime;
                if (_sprite != null) _sprite.color = _blockFlash > 0f
                    ? new Color(0.65f, 0.85f, 1f) : StateColors[(int)_controller.State.Current];
            }

            if (!_animatorReady) return;
            _animator.SetFloat(FaceXHash, _controller.Facing.x);
            _animator.SetFloat(FaceYHash, _controller.Facing.y);
            _animator.SetInteger(ComboHash, _controller.ComboStep);
        }

        private void UpdateView(float fx, float fy)
        {
            if (fx * fx + fy * fy < 0.01f) return;
            var deg = Mathf.Atan2(fy, fx) * Mathf.Rad2Deg;            // -180..180 (0 = ขวา, 90 = บน)
            var raw = deg / 45f;
            // อยู่ในเซกเตอร์เดิมต่อไปจนกว่าจะเลยขอบไป ~7° (22.5° + 7°)
            var center = _sector * 45f;
            var diff = Mathf.DeltaAngle(center, deg);
            if (Mathf.Abs(diff) > 29.5f) _sector = Mathf.RoundToInt(raw);
            if (_sector == 4) _sector = 4;                            // 180° ใช้ได้ทั้ง 4 และ -4
            var k = ((_sector % 8) + 8) % 8;                          // 0..7 ทวนเข็มจากทิศขวา
            switch (k)
            {
                case 0: _view = View.Side; _flipX = false; break;
                case 1: _view = View.DiagBack; _flipX = false; break;
                case 2: _view = View.Back; _flipX = false; break;
                case 3: _view = View.DiagBack; _flipX = true; break;
                case 4: _view = View.Side; _flipX = true; break;
                case 5: _view = View.DiagFront; _flipX = true; break;
                case 6: _view = View.Front; _flipX = false; break;
                default: _view = View.DiagFront; _flipX = false; break;
            }
        }

        private void LateUpdate()
        {
            // Animator เขียนสไปรต์มุมหน้าทุกเฟรม → สลับเป็นมุมหลัง/ข้าง/เฉียงที่คู่กันตามทิศเล็ง
            if (_sprite == null || _sprite.sprite == null) return;
            var map = _view switch
            {
                View.Back => _backMap,
                View.Side => _sideMap,
                View.DiagFront => _diagFrontMap,
                View.DiagBack => _diagBackMap,
                _ => null
            };
            if (map != null && map.TryGetValue(_sprite.sprite, out var swapped)) _sprite.sprite = swapped;
        }

        private void Apply(PlayerState state)
        {
            if (_animatorReady)
            {
                _animator.SetInteger(ComboHash, _controller.ComboStep);
                _animator.SetInteger(StateHash, (int)state);
            }
            if (_tintByState && _sprite != null) _sprite.color = StateColors[(int)state];
        }
    }
}
