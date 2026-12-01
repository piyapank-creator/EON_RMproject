using System;
using UnityEngine;

namespace EON.Combat
{
    /// <summary>
    /// HP ที่ใช้ซ้ำได้ทั้งผู้เล่นและศัตรู (WBS 2.2.1) ไม่รู้เรื่อง Animation/State: คนอื่นฟัง event ไปทำต่อเอง
    /// </summary>
    public class Health : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float _maxHealth = 100f;
        [SerializeField] private bool _fillOnAwake = true;

        private float _current;
        private bool _initialized;

        public float Max => _maxHealth;
        public float Current { get { Init(); return _current; } }
        public float Ratio => _maxHealth <= 0f ? 0f : Current / _maxHealth;
        public bool IsDead => Current <= 0f;

        /// <summary>(HP ปัจจุบัน, HP สูงสุด)</summary>
        public event Action<float, float> Changed;
        /// <summary>ดาเมจที่เสียจริง</summary>
        public event Action<float> Damaged;
        public event Action<float> Healed;
        public event Action Died;

        private void Awake() => Init();

        private void Init()
        {
            if (_initialized) return;
            _initialized = true;
            _current = _fillOnAwake ? _maxHealth : _current;
        }

        /// <summary>ตั้ง HP สูงสุด (เช่นตอนเลเวลอัป) keepRatio = true คงสัดส่วน HP เดิม ไม่งั้นบวกส่วนต่างให้</summary>
        public void SetMax(float max, bool keepRatio = false)
        {
            Init();
            max = Mathf.Max(1f, max);
            var ratio = _maxHealth > 0f ? _current / _maxHealth : 1f;
            var diff = max - _maxHealth;
            _maxHealth = max;
            _current = keepRatio ? max * ratio : Mathf.Clamp(_current + Mathf.Max(0f, diff), 0f, max);
            Changed?.Invoke(_current, _maxHealth);
        }

        public void SetFull()
        {
            Init();
            _current = _maxHealth;
            Changed?.Invoke(_current, _maxHealth);
        }

        /// <summary>ลด HP คืนค่าดาเมจที่เสียจริง (0 ถ้าตายแล้วหรือดาเมจ ≤ 0)</summary>
        public float ApplyDamage(float amount)
        {
            Init();
            if (_current <= 0f || amount <= 0f) return 0f;
            var dealt = Mathf.Min(_current, amount);
            _current -= dealt;
            Damaged?.Invoke(dealt);
            Changed?.Invoke(_current, _maxHealth);
            if (_current <= 0f) Died?.Invoke();
            return dealt;
        }

        public float Heal(float amount)
        {
            Init();
            if (_current <= 0f || amount <= 0f) return 0f;
            var gained = Mathf.Min(_maxHealth - _current, amount);
            if (gained <= 0f) return 0f;
            _current += gained;
            Healed?.Invoke(gained);
            Changed?.Invoke(_current, _maxHealth);
            return gained;
        }
    }
}
