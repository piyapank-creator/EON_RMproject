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

        [SerializeField] private Animator _animator;
        [SerializeField] private SpriteRenderer _sprite;
        [SerializeField] private bool _tintByState = true;

        private PlayerController _controller;
        private bool _animatorReady;

        private static readonly Color[] StateColors =
        {
            new Color(0.35f, 0.75f, 1f),   // Idle
            new Color(0.35f, 0.95f, 0.75f),// Move
            new Color(1f, 1f, 1f),         // Dash
            new Color(1f, 0.8f, 0.3f),     // Attack
            new Color(1f, 0.35f, 0.35f),   // Hurt
            new Color(0.3f, 0.3f, 0.3f)    // Dead
        };

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _animatorReady = _animator != null && _animator.runtimeAnimatorController != null;
        }

        private void OnEnable() => _controller.State.StateChanged += OnStateChanged;
        private void OnDisable() => _controller.State.StateChanged -= OnStateChanged;

        private void Start() => Apply(_controller.State.Current);

        private void OnStateChanged(PlayerState previous, PlayerState next) => Apply(next);

        private void Update()
        {
            if (!_animatorReady) return;
            _animator.SetFloat(FaceXHash, _controller.Facing.x);
            _animator.SetFloat(FaceYHash, _controller.Facing.y);
        }

        private void Apply(PlayerState state)
        {
            if (_animatorReady) _animator.SetInteger(StateHash, (int)state);
            if (_tintByState && _sprite != null) _sprite.color = StateColors[(int)state];
        }
    }
}
