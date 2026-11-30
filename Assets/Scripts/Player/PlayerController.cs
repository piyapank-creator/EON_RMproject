using System;
using UnityEngine;

namespace EON.Player
{
    /// <summary>
    /// ควบคุมผู้เล่น: เดิน (WBS 2.1.2), Dash (2.1.3) และ State Machine (2.1.5)
    /// ระบบต่อสู้ (Phase 1 งาน 2.2) เรียกใช้ผ่าน BeginAttack / EndAttack / TakeHit / Die
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerStats), typeof(PlayerInputReader))]
    [RequireComponent(typeof(PlayerDash))]
    public class PlayerController : MonoBehaviour
    {
        private Rigidbody2D _rb;
        private PlayerStats _stats;
        private PlayerInputReader _input;
        private PlayerDash _dash;

        private float _hurtTimer;
        private float _hurtInvincibleTimer;
        private float _attackTimer;
        private Vector2 _knockbackVelocity;

        public PlayerStateMachine State { get; } = new PlayerStateMachine();
        public Vector2 MoveInput { get; private set; }
        public Vector2 Facing { get; private set; } = Vector2.down;
        public PlayerDash Dash => _dash;

        /// <summary>true = ไม่รับดาเมจ (ช่วง i-frame ของ Dash หรือหลังโดนตี) ให้ Damage pipeline (2.2.2) เช็กค่านี้</summary>
        public bool IsInvincible => _dash.IsInvincible || _hurtInvincibleTimer > 0f;
        public bool IsDead => State.Current == PlayerState.Dead;

        /// <summary>ส่งทิศ knockback ตอนโดนตี</summary>
        public event Action<Vector2> Hurt;
        public event Action Died;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _stats = GetComponent<PlayerStats>();
            _input = GetComponent<PlayerInputReader>();
            _dash = GetComponent<PlayerDash>();

            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        private void OnEnable() => _input.DashPressed += OnDashPressed;
        private void OnDisable() => _input.DashPressed -= OnDashPressed;

        private void OnDashPressed()
        {
            var s = State.Current;
            if (s == PlayerState.Dead || s == PlayerState.Hurt || s == PlayerState.Dash) return;

            var dir = MoveInput.sqrMagnitude > 0.01f ? MoveInput : Facing;
            if (_dash.TryBegin(dir))
            {
                _attackTimer = 0f;
                Facing = _dash.Direction;
                State.TrySet(PlayerState.Dash);
            }
        }

        private void Update()
        {
            if (IsDead) return;

            MoveInput = _input.Move;
            if (MoveInput.sqrMagnitude > 0.01f && State.Current != PlayerState.Dash)
                Facing = MoveInput.normalized;

            var dt = Time.deltaTime;
            if (_hurtInvincibleTimer > 0f) _hurtInvincibleTimer -= dt;

            switch (State.Current)
            {
                case PlayerState.Hurt:
                    _hurtTimer -= dt;
                    if (_hurtTimer <= 0f) State.TrySet(PlayerState.Idle);
                    break;
                case PlayerState.Dash:
                    if (!_dash.IsDashing) State.TrySet(PlayerState.Idle);
                    break;
                case PlayerState.Attack:
                    _attackTimer -= dt;
                    if (_attackTimer <= 0f) State.TrySet(PlayerState.Idle);
                    break;
            }

            // Idle <-> Move ตาม Input
            if (State.Current == PlayerState.Idle || State.Current == PlayerState.Move)
                State.TrySet(MoveInput.sqrMagnitude > 0.01f ? PlayerState.Move : PlayerState.Idle);
        }

        private void FixedUpdate()
        {
            switch (State.Current)
            {
                case PlayerState.Move:
                    _rb.linearVelocity = MoveInput * _stats.MoveSpeed;
                    break;
                case PlayerState.Dash:
                    _rb.linearVelocity = _dash.Velocity;
                    break;
                case PlayerState.Attack:
                    _rb.linearVelocity = MoveInput * (_stats.MoveSpeed * _stats.Movement.AttackMoveMultiplier);
                    break;
                case PlayerState.Hurt:
                    _rb.linearVelocity = _knockbackVelocity;
                    _knockbackVelocity = Vector2.MoveTowards(
                        _knockbackVelocity, Vector2.zero, _stats.Movement.KnockbackDecay * Time.fixedDeltaTime);
                    break;
                default: // Idle, Dead
                    _rb.linearVelocity = Vector2.zero;
                    break;
            }
        }

        /// <summary>เริ่มท่าโจมตี ล็อกสถานะเป็น Attack จนครบ duration (ระบบคอมโบ 2.2.3 เป็นคนเรียก)</summary>
        public bool BeginAttack(float duration)
        {
            var s = State.Current;
            if (s == PlayerState.Dead || s == PlayerState.Hurt || s == PlayerState.Dash) return false;
            _attackTimer = duration;
            State.TrySet(PlayerState.Attack);
            return true;
        }

        public void EndAttack()
        {
            if (State.Current == PlayerState.Attack) State.TrySet(PlayerState.Idle);
        }

        /// <summary>โดนตี: คืน false ถ้าอยู่ในช่วงอมตะหรือตายแล้ว</summary>
        public bool TakeHit(Vector2 knockbackVelocity)
        {
            if (IsDead || IsInvincible) return false;
            var data = _stats.Movement;
            _dash.Cancel();
            _attackTimer = 0f;
            _knockbackVelocity = knockbackVelocity;
            _hurtTimer = data.HurtStunDuration;
            _hurtInvincibleTimer = data.HurtInvincibleDuration;
            State.TrySet(PlayerState.Hurt);
            Hurt?.Invoke(knockbackVelocity);
            return true;
        }

        public void Die()
        {
            if (IsDead) return;
            _dash.Cancel();
            State.TrySet(PlayerState.Dead);
            _rb.linearVelocity = Vector2.zero;
            Died?.Invoke();
        }
    }
}
