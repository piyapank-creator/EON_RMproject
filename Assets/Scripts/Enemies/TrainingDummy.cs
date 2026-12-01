using System.Collections;
using UnityEngine;
using EON.Combat;
using EON.Player;

namespace EON.Enemies
{
    /// <summary>
    /// หุ่นซ้อม/ศัตรูทดสอบระบบต่อสู้ (WBS 2.2): มี HP รับดาเมจ+knockback กะพริบ ตัวเลขดาเมจ ตายแล้วเกิดใหม่
    /// ตัวเลือก "โจมตีผู้เล่น": เตือน (Telegraph) แล้วฟันรอบตัว ใช้ทดสอบ Guard / Dash i-frame
    /// เป็นของชั่วคราวสำหรับ Test Arena — ศัตรูจริงทำใน Phase ถัดไป (Enemy AI)
    /// </summary>
    [RequireComponent(typeof(Health), typeof(Rigidbody2D))]
    public class TrainingDummy : MonoBehaviour, IDamageable
    {
        [Header("Visual")]
        [SerializeField] private SpriteRenderer _sprite;
        [SerializeField] private Color _baseColor = new Color(0.75f, 0.55f, 0.35f);
        [SerializeField, Min(0f)] private float _flashDuration = 0.09f;

        [Header("Respawn")]
        [Tooltip("0 = ไม่เกิดใหม่")]
        [SerializeField, Min(0f)] private float _respawnDelay = 2.5f;

        [Header("โจมตีผู้เล่น (ทดสอบ)")]
        [SerializeField] private bool _attacksPlayer;
        [SerializeField, Min(0.1f)] private float _attackInterval = 2.2f;
        [SerializeField, Min(0.05f)] private float _telegraphTime = 0.65f;
        [SerializeField, Min(0.1f)] private float _attackRange = 1.5f;
        [SerializeField, Min(0.1f)] private float _detectRange = 4.5f;
        [SerializeField, Min(0f)] private float _attackDamage = 8f;
        [SerializeField, Min(0f)] private float _attackKnockback = 7f;

        private Health _health;
        private Rigidbody2D _rb;
        private Collider2D[] _colliders;
        private PlayerController _player;
        private Vector3 _spawnPos;
        private Vector3 _baseScale;
        private float _nextAttackTime;
        private bool _telegraphing;
        private bool _dead;
        private float _flashUntil;

        public Team Team => Team.Enemy;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _rb = GetComponent<Rigidbody2D>();
            _colliders = GetComponentsInChildren<Collider2D>(true);
            if (_sprite == null) _sprite = GetComponentInChildren<SpriteRenderer>();
            _spawnPos = transform.position;
            _baseScale = _sprite != null ? _sprite.transform.localScale : Vector3.one;
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.linearDamping = 10f;
        }

        private void OnEnable() => _health.Died += OnDied;
        private void OnDisable() => _health.Died -= OnDied;

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            _nextAttackTime = Time.time + _attackInterval;
            SetColor(_baseColor);
        }

        private void Update()
        {
            if (_dead) return;
            if (_sprite != null && !_telegraphing && Time.time > _flashUntil) SetColor(_baseColor);

            if (!_attacksPlayer || _telegraphing || _player == null || _player.IsDead) return;
            if (Time.time < _nextAttackTime) return;
            var dist = Vector2.Distance(transform.position, _player.transform.position);
            if (dist <= _detectRange) StartCoroutine(AttackRoutine());
        }

        private IEnumerator AttackRoutine()
        {
            _telegraphing = true;
            var t = 0f;
            while (t < _telegraphTime && !_dead)
            {
                t += Time.deltaTime;
                var k = t / _telegraphTime;
                SetColor(Color.Lerp(_baseColor, new Color(1f, 0.2f, 0.15f), k));
                if (_sprite != null) _sprite.transform.localScale = _baseScale * (1f + 0.18f * Mathf.Sin(k * Mathf.PI * 3f) * k);
                yield return null;
                if (!_telegraphing) yield break;     // ถูกตีสะดุด
            }
            if (_dead || !_telegraphing) yield break;

            if (_sprite != null) _sprite.transform.localScale = _baseScale;
            Strike();
            _telegraphing = false;
            _nextAttackTime = Time.time + _attackInterval;
            SetColor(_baseColor);
        }

        private void Strike()
        {
            var origin = (Vector2)transform.position + Vector2.up * 0.6f;
            var hits = Physics2D.OverlapCircleAll(origin, _attackRange);
            foreach (var col in hits)
            {
                var hb = col.GetComponent<Hurtbox>();
                if (hb == null || hb.Target == null || hb.Team != Team.Player) continue;
                var away = ((Vector2)col.bounds.center - origin);
                away = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.up;
                hb.Target.TakeDamage(new DamageInfo
                {
                    Amount = _attackDamage,
                    Origin = origin,
                    Knockback = away * _attackKnockback,
                    SourceTeam = Team.Enemy,
                    Source = gameObject
                });
                break;
            }
        }

        public HitResult TakeDamage(in DamageInfo info)
        {
            if (_dead || info.SourceTeam == Team.Enemy) return HitResult.Ignored;
            var dealt = _health.ApplyDamage(info.Amount);
            if (dealt <= 0f) return HitResult.Ignored;

            _telegraphing = false;                 // ถูกตี → สะดุด ยกเลิกการเตรียมโจมตี
            if (_sprite != null) _sprite.transform.localScale = _baseScale;
            _rb.linearVelocity = info.Knockback;
            _flashUntil = Time.time + _flashDuration;
            SetColor(info.IsCritical ? new Color(1f, 0.85f, 0.3f) : Color.white);

            var label = Mathf.Max(1, Mathf.RoundToInt(dealt)).ToString();
            DamagePopup.Spawn(transform.position + Vector3.up * 1.5f, info.IsCritical ? label + "!" : label,
                info.IsCritical ? new Color(1f, 0.8f, 0.2f) : Color.white, info.IsCritical ? 1.4f : 1f);
            return HitResult.Hit;
        }

        private void OnDied()
        {
            _dead = true;
            _telegraphing = false;
            StopAllCoroutines();
            foreach (var c in _colliders) c.enabled = false;
            StartCoroutine(DieRoutine());
        }

        private IEnumerator DieRoutine()
        {
            var t = 0f;
            while (t < 0.35f)
            {
                t += Time.deltaTime;
                var k = t / 0.35f;
                if (_sprite != null)
                {
                    var c = _baseColor; c.a = 1f - k;
                    _sprite.color = c;
                    _sprite.transform.localScale = _baseScale * (1f - 0.25f * k);
                }
                yield return null;
            }
            if (_sprite != null) _sprite.enabled = false;
            if (_respawnDelay <= 0f) { gameObject.SetActive(false); yield break; }

            yield return new WaitForSeconds(_respawnDelay);
            transform.position = _spawnPos;
            _rb.linearVelocity = Vector2.zero;
            _health.SetFull();
            foreach (var c in _colliders) c.enabled = true;
            if (_sprite != null) { _sprite.enabled = true; _sprite.transform.localScale = _baseScale; SetColor(_baseColor); }
            _dead = false;
            _nextAttackTime = Time.time + _attackInterval;
        }

        private void SetColor(Color c) { if (_sprite != null) _sprite.color = c; }

        private void OnDrawGizmosSelected()
        {
            if (!_attacksPlayer) return;
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.6f, _attackRange);
            Gizmos.color = new Color(1f, 1f, 0.3f, 0.25f);
            Gizmos.DrawWireSphere(transform.position, _detectRange);
        }
    }
}
