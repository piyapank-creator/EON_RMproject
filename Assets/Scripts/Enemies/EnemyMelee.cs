using System.Collections;
using UnityEngine;
using EON.Combat;
using EON.Player;

namespace EON.Enemies
{
    /// <summary>
    /// ศัตรูระยะประชิด (GDD §6: Idle → Chase → Telegraph → Attack): เห็นผู้เล่นแล้วไล่ → หยุดเตรียมฟัน (วงเตือนสีแดงที่พื้น)
    /// → ฟันครั้งเดียวแรงๆ → พักตัว → วนซ้ำ  โดนตีระหว่างเตรียมฟันจะสะดุด (เว้นแต่เปิด Super Armor)
    /// ใช้ Health/Hurtbox ชุดเดียวกับผู้เล่น  ค่าสเกลตาม Area/ความยากตั้งผ่าน ApplyScale()
    /// </summary>
    [RequireComponent(typeof(Health), typeof(Rigidbody2D), typeof(EnemySpriteAnimator))]
    public class EnemyMelee : MonoBehaviour, IDamageable
    {
        public enum State { Idle, Chase, Telegraph, Attack, Recover, Hurt, Dodge, Dead }

        [Header("ค่าฐาน (GDD: Melee HP 30 / ดาเมจ 8)")]
        [SerializeField, Min(1f)] private float _baseHealth = 30f;
        [SerializeField, Min(0f)] private float _baseDamage = 8f;
        [SerializeField, Min(0f)] private float _exp = 10f;

        [Header("การรับรู้")]
        [SerializeField, Min(0.5f)] private float _aggroRange = 6.5f;
        [SerializeField, Min(0.5f)] private float _loseRange = 10f;

        [Header("การเคลื่อนที่")]
        [SerializeField, Min(0.1f)] private float _moveSpeed = 3.0f;
        [SerializeField, Min(1f)] private float _acceleration = 22f;

        [Header("การโจมตี")]
        [SerializeField, Min(0.2f)] private float _attackTriggerRange = 1.35f;
        [SerializeField, Min(0.2f)] private float _strikeRange = 1.6f;
        [SerializeField, Range(30f, 360f)] private float _strikeArc = 140f;
        [SerializeField, Min(0.1f)] private float _telegraphTime = 0.42f;
        [SerializeField, Min(0.1f)] private float _attackDuration = 0.28f;
        [SerializeField, Min(0.02f)] private float _strikeActiveTime = 0.12f;
        [SerializeField, Min(0.1f)] private float _recoverTime = 0.5f;
        [SerializeField, Min(0f)] private float _strikeKnockback = 8f;
        [SerializeField] private bool _superArmor;

        [Header("Dash หลบ (หลบการโจมตีของผู้เล่น)")]
        [SerializeField] private bool _canDodge = true;
        [SerializeField, Range(0f, 1f)] private float _dodgeChance = 0.65f;
        [SerializeField, Min(0.5f)] private float _dodgeTriggerRange = 2.3f;
        [SerializeField, Min(1f)] private float _dodgeSpeed = 11f;
        [SerializeField, Min(0.05f)] private float _dodgeTime = 0.2f;
        [SerializeField, Min(0.1f)] private float _dodgeCooldown = 2.2f;

        [Header("ตอบสนองเมื่อโดนตี")]
        [SerializeField, Min(0f)] private float _hurtStun = 0.25f;
        [SerializeField, Min(0f)] private float _despawnDelay = 3f;

        private Health _health;
        private Rigidbody2D _rb;
        private EnemySpriteAnimator _anim;
        private Collider2D[] _colliders;
        private PlayerController _player;
        private Vector2 _facing = Vector2.down;
        private float _stateTimer;
        private float _damageScale = 1f;
        private bool _struck;
        private int _seenAttackSerial;
        private float _lastMissPopup;
        private float _nextGhostTime;
        private float _nextDodgeTime;
        private Vector2 _dodgeDir;
        private float _flashUntil;
        private GameObject _telegraphViz;
        private SpriteRenderer _telegraphSr;

        public State Current { get; private set; } = State.Idle;
        public Team Team => Team.Enemy;
        public float Exp => _exp;
        public float Damage => _baseDamage * _damageScale;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _rb = GetComponent<Rigidbody2D>();
            _anim = GetComponent<EnemySpriteAnimator>();
            _colliders = GetComponentsInChildren<Collider2D>(true);
            _rb.gravityScale = 0f; _rb.freezeRotation = true; _rb.linearDamping = 0f;
            _health.SetMax(_baseHealth, false);
            _health.SetFull();
            _anim.FitDuration(EnemyAnim.Telegraph, _telegraphTime);
            _anim.FitDuration(EnemyAnim.Attack, _attackDuration);
        }

        private void OnEnable() => _health.Died += OnDied;
        private void OnDisable() => _health.Died -= OnDied;

        private void Start() => _player = FindAnyObjectByType<PlayerController>();

        /// <summary>สเกลค่าตาม GDD: ค่า × (1 + 0.1 × Area ที่ผ่าน) × ตัวคูณความยาก</summary>
        public void ApplyScale(float hpMultiplier, float damageMultiplier)
        {
            _health.SetMax(_baseHealth * hpMultiplier, false);
            _health.SetFull();
            _damageScale = damageMultiplier;
        }

        private void Update()
        {
            if (Current == State.Dead) return;
            if (_player == null) _player = FindAnyObjectByType<PlayerController>();
            if (Time.time > _flashUntil && Current != State.Telegraph && Current != State.Dodge) _anim.SetTint(Color.white);

            var hasTarget = _player != null && !_player.IsDead;
            var toPlayer = hasTarget ? (Vector2)_player.transform.position - (Vector2)transform.position : Vector2.zero;
            var dist = toPlayer.magnitude;
            _stateTimer += Time.deltaTime;

            TryDodge(hasTarget, toPlayer, dist);

            switch (Current)
            {
                case State.Idle:
                    if (hasTarget && dist <= _aggroRange) Enter(State.Chase);
                    break;

                case State.Chase:
                    if (!hasTarget || dist > _loseRange) { Enter(State.Idle); break; }
                    if (dist <= _attackTriggerRange) { Enter(State.Telegraph); break; }
                    break;

                case State.Telegraph:
                    UpdateTelegraph();
                    if (_stateTimer >= _telegraphTime) Enter(State.Attack);
                    break;

                case State.Attack:
                    var clip = Mathf.Max(_strikeActiveTime, _anim.ClipLength(EnemyAnim.Attack));
                    if (!_struck && _stateTimer >= clip * 0.4f) { Strike(); _struck = true; }   // จังหวะ impact = เฟรมที่ 3 ของ 5
                    if (_stateTimer >= clip) Enter(State.Recover);
                    break;

                case State.Recover:
                    if (_stateTimer >= _recoverTime) Enter(hasTarget && dist <= _aggroRange ? State.Chase : State.Idle);
                    break;

                case State.Dodge:
                    if (Time.time >= _nextGhostTime)
                    {
                        _nextGhostTime = Time.time + 0.04f;
                        DashEffect.Ghost(_anim.Renderer, new Color(0.55f, 0.85f, 1f, 0.55f));
                    }
                    if (_stateTimer >= _dodgeTime) Enter(hasTarget && dist <= _aggroRange ? State.Chase : State.Idle);
                    break;

                case State.Hurt:
                    if (_stateTimer >= _hurtStun) Enter(hasTarget && dist <= _aggroRange ? State.Chase : State.Idle);
                    break;
            }

            // หันหน้าหาผู้เล่นระหว่างไล่/เตรียมฟัน (ล็อกทิศตอนฟันเพื่อให้หลบได้)
            if ((Current == State.Chase || Current == State.Telegraph || Current == State.Idle || Current == State.Dodge || Current == State.Recover) && hasTarget && dist > 0.01f && dist <= _aggroRange)
                _facing = toPlayer.normalized;
            _anim.Face(_facing);
        }

        private void FixedUpdate()
        {
            if (Current == State.Dead) return;
            Vector2 target = Vector2.zero;
            if (Current == State.Chase && _player != null && !_player.IsDead)
                target = ((Vector2)_player.transform.position - (Vector2)transform.position).normalized * _moveSpeed;

            if (Current == State.Dodge) { _rb.linearVelocity = _dodgeDir * _dodgeSpeed; return; }
            if (Current == State.Hurt) return;                 // ปล่อยให้ knockback ไหลเอง
            var v = _rb.linearVelocity;
            _rb.linearVelocity = Vector2.MoveTowards(v, target, _acceleration * Time.fixedDeltaTime);
        }

        private void Enter(State s)
        {
            Current = s; _stateTimer = 0f;
            switch (s)
            {
                case State.Idle: _anim.Play(EnemyAnim.Idle); break;
                case State.Chase: _anim.Play(EnemyAnim.Walk); break;
                case State.Telegraph:
                    _anim.Play(EnemyAnim.Telegraph, true);
                    ShowTelegraph(true);
                    break;
                case State.Attack:
                    _struck = false;
                    ShowTelegraph(false);
                    _anim.SetTint(Color.white);
                    _anim.Play(EnemyAnim.Attack, true);
                    break;
                case State.Recover:
                    _anim.Play(EnemyAnim.Idle);
                    break;
                case State.Hurt:
                    ShowTelegraph(false);
                    _anim.Play(EnemyAnim.Hurt, true);
                    break;
                case State.Dodge:
                    ShowTelegraph(false);
                    _anim.Play(EnemyAnim.Walk, true);
                    _anim.SetTint(new Color(1f, 1f, 1f, 0.45f));
                    _nextDodgeTime = Time.time + _dodgeCooldown;
                    _nextGhostTime = 0f;
                    DashEffect.Dust((Vector2)transform.position + Vector2.up * 0.08f, _dodgeDir);
                    break;
            }
            if (s == State.Telegraph || s == State.Attack || s == State.Recover) _rb.linearVelocity = Vector2.zero;
        }

        // ---------------------------------------------------------------- หลบ
        // เห็นผู้เล่นเริ่มฟัน (AttackSerial เพิ่ม) ขณะอยู่ในระยะ → มีโอกาส Dash เฉียงถอยหลบ (มี i-frame ตลอดช่วง Dash)
        private void TryDodge(bool hasTarget, Vector2 toPlayer, float dist)
        {
            if (!hasTarget) return;
            var serial = _player.AttackSerial;
            var newSwing = serial != _seenAttackSerial;
            _seenAttackSerial = serial;
            if (!_canDodge || !newSwing || !_player.IsAttacking) return;
            if (Current == State.Attack || Current == State.Dodge || Current == State.Dead || Current == State.Hurt) return;
            if (Time.time < _nextDodgeTime || dist > _dodgeTriggerRange) return;
            if (Random.value > _dodgeChance) return;

            var back = dist > 0.01f ? -toPlayer.normalized : Vector2.down;
            var side = new Vector2(-back.y, back.x) * (Random.value < 0.5f ? -1f : 1f);
            _dodgeDir = (back * 0.55f + side * 0.85f).normalized;
            Enter(State.Dodge);
#if UNITY_EDITOR
            Debug.Log($"[{name}] Dodge");
#endif
        }

        // ---------------------------------------------------------------- โจมตี
        private Vector2 Origin => (Vector2)transform.position + Vector2.up * 0.6f;

        private void Strike()
        {
            var hits = Physics2D.OverlapCircleAll(Origin, _strikeRange);
            foreach (var col in hits)
            {
                if (!col.TryGetComponent(out Hurtbox hb) || hb.Target == null || hb.Team != Team.Player) continue;
                var to = (Vector2)col.ClosestPoint(Origin) - Origin;
                if (to.sqrMagnitude > 0.0001f && Vector2.Angle(_facing, to) > _strikeArc * 0.5f) continue;
                var away = to.sqrMagnitude > 0.0001f ? to.normalized : _facing;
                hb.Target.TakeDamage(new DamageInfo
                {
                    Amount = Damage,
                    Origin = Origin,
                    Knockback = away * _strikeKnockback,
                    SourceTeam = Team.Enemy,
                    Source = gameObject
                });
                break;
            }
        }

        // วงเตือนบนพื้น: กรวยสีแดงด้านหน้า โตตามเวลา (Telegraph ต้องอ่านออกได้ — ART_GUIDE)
        private void ShowTelegraph(bool on)
        {
            if (_telegraphViz == null)
            {
                if (!on) return;
                _telegraphViz = new GameObject("TelegraphZone");
                _telegraphViz.transform.SetParent(transform, false);
                _telegraphSr = _telegraphViz.AddComponent<SpriteRenderer>();
                _telegraphSr.sprite = ConeSprite();
                _telegraphSr.sortingOrder = 2;
            }
            _telegraphViz.SetActive(on);
            if (on) UpdateTelegraph();
        }

        private void UpdateTelegraph()
        {
            if (_telegraphViz == null) return;
            var k = Mathf.Clamp01(_stateTimer / _telegraphTime);
            var ang = Mathf.Atan2(_facing.y, _facing.x) * Mathf.Rad2Deg;
            _telegraphViz.transform.position = (Vector3)Origin;
            _telegraphViz.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            _telegraphViz.transform.localScale = Vector3.one * _strikeRange * 2f;
            _telegraphSr.color = new Color(0.9f, 0.25f, 0.15f, Mathf.Lerp(0.12f, 0.5f, k));
            _anim.SetTint(Color.Lerp(Color.white, new Color(1f, 0.55f, 0.5f), k));
        }

        private static Sprite _cone;
        private static Sprite ConeSprite()
        {
            if (_cone != null) return _cone;
            const int N = 64;                                  // พื้นที่ฟัน: ครึ่งวงกลมด้านหน้าตามมุม _strikeArc (วาดเป็นพัด 140°)
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            const float half = 70f * Mathf.Deg2Rad;
            for (var y = 0; y < N; y++)
                for (var x = 0; x < N; x++)
                {
                    var px = (x + 0.5f) / N * 2f - 1f; var py = (y + 0.5f) / N * 2f - 1f;
                    var r = Mathf.Sqrt(px * px + py * py);
                    var a = Mathf.Abs(Mathf.Atan2(py, px));
                    var inside = r <= 1f && a <= half;
                    var edge = r > 0.93f ? 1f : 0.65f;
                    tex.SetPixel(x, y, inside ? new Color(1f, 1f, 1f, edge) : Color.clear);
                }
            tex.Apply();
            _cone = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            return _cone;
        }

        // ---------------------------------------------------------------- รับดาเมจ
        public HitResult TakeDamage(in DamageInfo info)
        {
            if (Current == State.Dead || info.SourceTeam == Team.Enemy) return HitResult.Ignored;
            if (Current == State.Dodge)
            {
                if (Time.time > _lastMissPopup + 0.2f)
                {
                    _lastMissPopup = Time.time;
                    DamagePopup.Spawn(transform.position + Vector3.up * 1.7f, "MISS", new Color(0.6f, 0.85f, 1f), 0.9f);
                }
                return HitResult.Ignored;                       // i-frame ระหว่าง Dash หลบ
            }
            var dealt = _health.ApplyDamage(info.Amount);
            if (dealt <= 0f) return HitResult.Ignored;

            _flashUntil = Time.time + 0.09f;
            _anim.SetTint(info.IsCritical ? new Color(1f, 0.85f, 0.3f) : new Color(2f, 2f, 2f));
            var label = Mathf.Max(1, Mathf.RoundToInt(dealt)).ToString();
            DamagePopup.Spawn(transform.position + Vector3.up * 1.7f, info.IsCritical ? label + "!" : label,
                info.IsCritical ? new Color(1f, 0.8f, 0.2f) : Color.white, info.IsCritical ? 1.4f : 1f);

            if (!_health.IsDead)
            {
                var interrupt = !(_superArmor && (Current == State.Telegraph || Current == State.Attack)) && Current != State.Attack;
                if (interrupt) { Enter(State.Hurt); _rb.linearVelocity = info.Knockback; }
                else _rb.linearVelocity += info.Knockback * 0.25f;
            }
            return HitResult.Hit;
        }

        private void OnDied()
        {
            Current = State.Dead;
            ShowTelegraph(false);
            foreach (var c in _colliders) c.enabled = false;
            _rb.linearVelocity = Vector2.zero;
            _anim.SetTint(Color.white);
            _anim.Play(EnemyAnim.Death, true);
            StartCoroutine(DeathRoutine());
        }

        // ท่าตาย: โครงกระดูกทรุดเป็นกองกระดูก (8 เฟรม) → ฝุ่นฟุ้งตอนกระดูกกระแทกพื้น → นอนค้างสักพัก → จางหาย
        private IEnumerator DeathRoutine()
        {
            var clip = Mathf.Max(0.3f, _anim.ClipLength(EnemyAnim.Death));
            yield return new WaitForSeconds(clip * 0.55f);                  // จังหวะกะโหลก/ลำตัวกระแทกพื้น
            DashEffect.Dust((Vector2)transform.position + Vector2.up * 0.1f, Vector2.zero, 9);
            yield return new WaitForSeconds(Mathf.Max(0f, _despawnDelay - clip * 0.55f));
            var t = 0f;
            while (t < 0.8f)
            {
                t += Time.deltaTime;
                _anim.SetTint(new Color(1f, 1f, 1f, 1f - t / 0.8f));
                yield return null;
            }
            Destroy(gameObject);
        }

        private void OnDrawGizmosSelected()
        {
            var o = (Vector3)Origin;
            Gizmos.color = new Color(1f, 1f, 0.3f, 0.25f); Gizmos.DrawWireSphere(transform.position, _aggroRange);
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.8f); Gizmos.DrawWireSphere(o, _strikeRange);
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.6f); Gizmos.DrawWireSphere(transform.position, _attackTriggerRange);
        }
    }
}
