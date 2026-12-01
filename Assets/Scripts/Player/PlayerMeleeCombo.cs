using UnityEngine;

namespace EON.Player
{
    /// <summary>
    /// คอมโบฟัน 3 ท่าต่อเนื่อง (ฟันลง → กวาดขึ้น → แทงพุ่ง) พร้อม input buffer
    /// กดรัวแล้วท่าต่อกันลื่น ไม่ค้าง: กดระหว่างท่าจะถูกจำไว้ แล้วต่อท่าถัดไปเมื่อผ่านช่วง Chain
    /// เวอร์ชันเบาของงาน 2.2.3 (ยังไม่มี Hitbox/ดาเมจ) ให้ระบบ Hitbox มาผูกกับ <see cref="PlayerController.ComboStep"/> ภายหลัง
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerInputReader))]
    public class PlayerMeleeCombo : MonoBehaviour
    {
        [Tooltip("ระยะเวลาแต่ละท่า (วินาที) ต้องตรงกับความยาว clip Attack / Attack2 / Attack3")]
        [SerializeField] private float[] _stepDurations = { 0.30f, 0.30f, 0.35f };
        [Tooltip("ช่วงของท่าที่เริ่มต่อท่าถัดไปได้ (0-1 ของความยาวท่า)")]
        [Range(0f, 1f)] [SerializeField] private float _chainStart = 0.55f;
        [Tooltip("หลังจบท่า ถ้ากดภายในเวลานี้จะต่อคอมโบ ไม่งั้นเริ่มท่าแรกใหม่")]
        [SerializeField] private float _comboWindow = 0.35f;
        [Tooltip("จำปุ่มโจมตีที่กดไว้ล่วงหน้านานเท่านี้")]
        [SerializeField] private float _bufferTime = 0.3f;

        private PlayerController _controller;
        private PlayerInputReader _input;
        private int _nextStep;
        private float _bufferedUntil = -1f;
        private float _comboExpireTime;

        /// <summary>ท่าที่กำลังเล่น/เพิ่งเล่น (0-2)</summary>
        public int NextStep => _nextStep;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _input = GetComponent<PlayerInputReader>();
        }

        private void OnEnable()
        {
            _input.AttackPressed += OnAttackPressed;
            _controller.Hurt += OnHurt;
        }

        private void OnDisable()
        {
            _input.AttackPressed -= OnAttackPressed;
            _controller.Hurt -= OnHurt;
        }

        private void OnHurt(Vector2 _)
        {
            _nextStep = 0;
            _bufferedUntil = -1f;
        }

        private void OnAttackPressed()
        {
            _bufferedUntil = Time.time + _bufferTime;
            TryConsume();
        }

        private void Update()
        {
            TryConsume();
            if (!_controller.IsAttacking && Time.time > _comboExpireTime) _nextStep = 0;
        }

        private void TryConsume()
        {
            if (Time.time > _bufferedUntil || _controller.IsDead) return;

            // กำลังโจมตีอยู่: รอจนผ่านช่วง Chain ก่อนต่อท่าถัดไป
            if (_controller.IsAttacking)
            {
                var duration = Mathf.Max(0.01f, _controller.AttackDuration);
                var progress = 1f - _controller.AttackTimeRemaining / duration;
                if (progress < _chainStart) return;
            }

            var step = Mathf.Clamp(_nextStep, 0, _stepDurations.Length - 1);
            var length = _stepDurations[step];
            if (!_controller.BeginAttack(length, step)) return; // Dash/Hurt ฯลฯ: เก็บ buffer ไว้ลองใหม่

            _bufferedUntil = -1f;
            _nextStep = (step + 1) % _stepDurations.Length;
            _comboExpireTime = Time.time + length + _comboWindow;
        }
    }
}
