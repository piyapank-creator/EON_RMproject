using System;
using UnityEngine;

namespace EON.Player
{
    /// <summary>
    /// Dash / หลบ พร้อม i-frame และคูลดาวน์ (WBS 2.1.3)
    /// ตัวนี้จัดการแค่ตัวจับเวลา ส่วนการขยับตัวจริงทำใน PlayerController
    /// </summary>
    [RequireComponent(typeof(PlayerStats))]
    public class PlayerDash : MonoBehaviour
    {
        private PlayerStats _stats;
        private float _dashTimer;
        private float _invincibleTimer;
        private float _cooldownTimer;

        public bool IsDashing => _dashTimer > 0f;
        public bool IsInvincible => _invincibleTimer > 0f;
        public bool IsReady => !IsDashing && _cooldownTimer <= 0f;
        public float CooldownRemaining => Mathf.Max(0f, _cooldownTimer);
        public Vector2 Direction { get; private set; }
        public Vector2 Velocity => IsDashing ? Direction * _stats.Movement.DashSpeed : Vector2.zero;

        public event Action Started;
        public event Action Ended;

        private void Awake() => _stats = GetComponent<PlayerStats>();

        public bool TryBegin(Vector2 direction)
        {
            if (!IsReady || direction.sqrMagnitude < 0.0001f) return false;
            var data = _stats.Movement;
            Direction = direction.normalized;
            _dashTimer = data.DashDuration;
            _invincibleTimer = data.DashInvincibleDuration;
            _cooldownTimer = data.DashCooldown;
            Started?.Invoke();
            return true;
        }

        /// <summary>ยกเลิก Dash ทันที เช่น ตอนโดนตีหรือตาย</summary>
        public void Cancel()
        {
            if (!IsDashing) return;
            _dashTimer = 0f;
            Ended?.Invoke();
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            if (_invincibleTimer > 0f) _invincibleTimer -= dt;
            if (_cooldownTimer > 0f) _cooldownTimer -= dt;
            if (_dashTimer > 0f)
            {
                _dashTimer -= dt;
                if (_dashTimer <= 0f) Ended?.Invoke();
            }
        }
    }
}
