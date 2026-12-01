using System;
using UnityEngine;
using EON.Combat;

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
        [Header("Aim")]
        [Tooltip("ความสูงจากเท้าถึงกลางตัว ใช้เป็นจุดเริ่มทิศเล็งไปยังเมาส์ (หน่วยโลก)")]
        [SerializeField] private float _aimOriginHeight = 0.6f;

        private Rigidbody2D _rb;
        private Camera _camera;
        private PlayerStats _stats;
        private PlayerInputReader _input;
        private PlayerDash _dash;

        private float _hurtTimer;
        private float _hurtInvincibleTimer;
        private float _attackTimer;
        private float _attackDuration;
        private Vector2 _knockbackVelocity;

        public PlayerStateMachine State { get; } = new PlayerStateMachine();
        public Vector2 MoveInput { get; private set; }
        /// <summary>ทิศที่ตัวละครหัน/โจมตี: ชี้ไปทางเมาส์ (หรือ Right Stick) ล็อกระหว่าง Dash และ Attack</summary>
        public Vector2 Facing { get; private set; } = Vector2.down;
        /// <summary>ทิศเล็งล่าสุดที่อ่านได้ (อัปเดตทุกเฟรม แม้ Facing ถูกล็อก)</summary>
        public Vector2 AimDirection { get; private set; } = Vector2.down;
        public PlayerDash Dash => _dash;

        /// <summary>true = ไม่รับดาเมจ (ช่วง i-frame ของ Dash หรือหลังโดนตี) ให้ Damage pipeline (2.2.2) เช็กค่านี้</summary>
        public bool IsInvincible => _dash.IsInvincible || _hurtInvincibleTimer > 0f;
        public bool IsDead => State.Current == PlayerState.Dead;
        public bool IsGuarding => State.Current == PlayerState.Guard;
        public bool IsAttacking => State.Current == PlayerState.Attack;

        /// <summary>ท่าคอมโบปัจจุบัน (0-2) ใช้เลือก clip Attack / Attack2 / Attack3 และให้ Hitbox 2.2 อ้างอิง</summary>
        public int ComboStep { get; private set; }
        public float AttackDuration => _attackDuration;
        /// <summary>เพิ่มทุกครั้งที่เริ่มท่าใหม่ (รวมการต่อคอมโบ) ให้ Hitbox รู้ว่าเริ่ม swing ใหม่ ล้างรายการเป้าหมายที่ตีไปแล้ว</summary>
        public int AttackSerial { get; private set; }
        /// <summary>จุดกลางตัวที่ใช้เป็นต้นทางของการโจมตี/เล็ง</summary>
        public Vector2 AimOrigin => (Vector2)transform.position + Vector2.up * _aimOriginHeight;
        public float GuardDamageMultiplier => _stats.Movement.GuardDamageMultiplier;
        public float AttackTimeRemaining => Mathf.Max(0f, _attackTimer);

        /// <summary>ตัวคูณดาเมจขาเข้า: ระหว่าง Guard = GuardDamageMultiplier, ปกติ = 1 (Damage pipeline 2.2.2 ต้องคูณค่านี้)</summary>
        public float DamageMultiplier => IsGuarding ? _stats.Movement.GuardDamageMultiplier : 1f;

        /// <summary>ส่งทิศ knockback ตอนโดนตี</summary>
        public event Action<Vector2> Hurt;
        public event Action Died;
        public event Action Revived;
        /// <summary>กันสำเร็จ ส่งทิศ knockback ที่ลดแล้ว</summary>
        public event Action<Vector2> Blocked;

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
            UpdateAim();
            // Dash/Attack ล็อกทิศไว้ เพื่อไม่ให้ท่ากลับด้านกลางคัน
            if (State.Current != PlayerState.Dash && State.Current != PlayerState.Attack)
                Facing = AimDirection;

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

            // Guard: ค้างปุ่มเพื่อป้องกัน ปล่อยแล้วกลับ Idle/Move
            var guardHeld = _input.GuardHeld;
            if (State.Current == PlayerState.Guard && !guardHeld)
                State.TrySet(PlayerState.Idle);

            // Idle <-> Move <-> Guard ตาม Input
            if (State.Current == PlayerState.Idle || State.Current == PlayerState.Move)
            {
                if (guardHeld) State.TrySet(PlayerState.Guard);
                else State.TrySet(MoveInput.sqrMagnitude > 0.01f ? PlayerState.Move : PlayerState.Idle);
            }
        }

        private void UpdateAim()
        {
            var stick = _input.AimStick;
            if (stick.sqrMagnitude > 0.25f)
            {
                AimDirection = stick.normalized;
                return;
            }

            if (_input.PointerIsAimSource)
            {
                if (_camera == null) _camera = Camera.main;
                if (_camera == null) return;
                var p = _input.PointerPosition;
                var depth = Mathf.Abs(_camera.transform.position.z);
                var world = (Vector2)_camera.ScreenToWorldPoint(new Vector3(p.x, p.y, depth));
                var origin = (Vector2)transform.position + Vector2.up * _aimOriginHeight;
                var delta = world - origin;
                if (delta.sqrMagnitude > 0.04f) AimDirection = delta.normalized;
            }
            else if (MoveInput.sqrMagnitude > 0.01f)
            {
                AimDirection = MoveInput.normalized; // Gamepad ไม่ได้เล็ง → หันตามทิศเดิน
            }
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
                case PlayerState.Guard:
                    _rb.linearVelocity = MoveInput * (_stats.MoveSpeed * _stats.Movement.GuardMoveMultiplier)
                                         + _knockbackVelocity;
                    _knockbackVelocity = Vector2.MoveTowards(
                        _knockbackVelocity, Vector2.zero, _stats.Movement.KnockbackDecay * Time.fixedDeltaTime);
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
        public bool BeginAttack(float duration, int comboStep = 0)
        {
            var s = State.Current;
            if (s == PlayerState.Dead || s == PlayerState.Hurt || s == PlayerState.Dash) return false;
            Facing = AimDirection;        // ล็อกทิศตามเมาส์ ณ ตอนเริ่มท่า
            _attackTimer = duration;
            _attackDuration = duration;
            ComboStep = comboStep;        // ตั้งก่อนเปลี่ยนสถานะ เพื่อให้ Animator เลือก clip ถูกท่า
            AttackSerial++;
            State.TrySet(PlayerState.Attack);
            return true;
        }

        public void EndAttack()
        {
            if (State.Current == PlayerState.Attack) State.TrySet(PlayerState.Idle);
        }

        /// <summary>โดนตี: Ignored = อมตะ/ตายแล้ว, Blocked = กันสำเร็จ, Hit = เข้า Hurt (ลด HP ทำที่ PlayerDamageable)</summary>
        public HitResult TakeHit(Vector2 knockbackVelocity)
        {
            if (IsDead || IsInvincible) return HitResult.Ignored;
            var data = _stats.Movement;

            // ป้องกันสำเร็จ: ผู้โจมตีต้องอยู่ด้านหน้า (knockback ชี้ออกจากผู้โจมตี)
            if (IsGuarding && knockbackVelocity.sqrMagnitude > 0.0001f &&
                Vector2.Dot(Facing, -knockbackVelocity.normalized) >= data.GuardMinFrontDot)
            {
                _knockbackVelocity = knockbackVelocity * data.GuardKnockbackMultiplier;
                _hurtInvincibleTimer = data.GuardHitInvincibleDuration;
                Blocked?.Invoke(_knockbackVelocity);
                return HitResult.Blocked;
            }
            _dash.Cancel();
            _attackTimer = 0f;
            _knockbackVelocity = knockbackVelocity;
            _hurtTimer = data.HurtStunDuration;
            _hurtInvincibleTimer = data.HurtInvincibleDuration;
            State.TrySet(PlayerState.Hurt);
            Hurt?.Invoke(knockbackVelocity);
            return HitResult.Hit;
        }

        /// <summary>เกิดใหม่ที่เดิมด้วย HP เต็ม (ตอนนี้ใช้ทดสอบ: กด R) อมตะสั้นๆ กันโดนซ้ำทันที</summary>
        public void Revive()
        {
            if (!IsDead) return;
            _knockbackVelocity = Vector2.zero;
            _hurtInvincibleTimer = 1.2f;
            State.ForceSet(PlayerState.Idle);
            Revived?.Invoke();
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
