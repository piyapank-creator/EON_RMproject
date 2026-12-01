using UnityEngine;
using EON.Player;

namespace EON.Combat
{
    /// <summary>
    /// ตัวรับดาเมจของผู้เล่น (WBS 2.2.2): ต่อ Hurtbox → PlayerController (state/knockback/i-frame/Guard) → Health
    /// ลำดับ: เช็กอมตะ (Dash i-frame / หลังโดนตี) → เช็ก Guard จากด้านหน้า → ลดดาเมจ → ลด HP → ตายเมื่อ HP หมด
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerStats), typeof(Health))]
    public class PlayerDamageable : MonoBehaviour, IDamageable
    {
        [SerializeField] private Color _hitColor = new Color(1f, 0.35f, 0.3f);
        [SerializeField] private Color _blockColor = new Color(0.55f, 0.8f, 1f);
        [SerializeField] private float _hitStop = 0.04f;
        [SerializeField] private float _hitShake = 0.5f;

        private PlayerController _controller;
        private PlayerStats _stats;
        private Health _health;

        public Team Team => Team.Player;
        public Health Health => _health;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _stats = GetComponent<PlayerStats>();
            _health = GetComponent<Health>();
            _health.SetMax(_stats.MaxHealth, false);
            _health.SetFull();
        }

        private void OnEnable()
        {
            _health.Died += OnDied;
            _controller.Revived += OnRevived;
        }

        private void OnDisable()
        {
            _health.Died -= OnDied;
            _controller.Revived -= OnRevived;
        }

        private void OnDied() => _controller.Die();
        private void OnRevived() => _health.SetFull();

        public HitResult TakeDamage(in DamageInfo info)
        {
            if (info.SourceTeam == Team.Player || _controller.IsDead) return HitResult.Ignored;

            var result = _controller.TakeHit(info.Knockback);
            if (result == HitResult.Ignored) return HitResult.Ignored;

            var blocked = result == HitResult.Blocked;
            var amount = blocked ? info.Amount * _controller.GuardDamageMultiplier : info.Amount;
            var dealt = _health.ApplyDamage(amount);

            var pos = transform.position + Vector3.up * 1.4f;
            if (blocked) DamagePopup.Spawn(pos, dealt > 0.5f ? $"BLOCK -{Mathf.Max(1, Mathf.RoundToInt(dealt))}" : "BLOCK", _blockColor, 0.85f);
            else DamagePopup.Spawn(pos, $"-{Mathf.Max(1, Mathf.RoundToInt(dealt))}", _hitColor, 1.1f);

            if (!blocked)
            {
                HitStop.Do(_hitStop);
                EON.Core.CameraShake.Shake(_hitShake);
            }
            return result;
        }
    }
}
