using UnityEngine;

namespace EON.Player
{
    /// <summary>
    /// Stat ของผู้เล่นที่เกี่ยวกับการเคลื่อนที่ (ตอนนี้มีแค่ Agility; Phase 2 จะดึงค่าเริ่มต้นจาก ClassData)
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        [SerializeField] private PlayerMovementData _movement;
        [SerializeField, Min(0)] private int _agility;

        [Header("Combat (ค่าร่างตาม GDD ข้อ 4-5 ปรับใน Inspector ได้)")]
        [Tooltip("HP พื้นฐานของ Class (Knight = 140)")]
        [SerializeField, Min(1f)] private float _baseMaxHealth = 140f;
        [Tooltip("ดาเมจพื้นฐานต่อท่าโจมตีก่อนคูณตัวคูณท่า")]
        [SerializeField, Min(0f)] private float _baseAttackDamage = 10f;
        [Tooltip("แต้ม Strength ปัจจุบัน (Knight เริ่มที่ 8) ดาเมจกายภาพ +4% ต่อแต้ม")]
        [SerializeField, Min(0)] private int _strength = 8;
        [Tooltip("แต้ม Stamina ที่ได้เพิ่มจากการอัปเลเวล (ไม่นับค่าเริ่มต้นของ Class) HP สูงสุด +8 ต่อแต้ม")]
        [SerializeField, Min(0)] private int _bonusStamina;

        public PlayerMovementData Movement => _movement;

        public int Strength { get => _strength; set => _strength = Mathf.Max(0, value); }
        public int BonusStamina { get => _bonusStamina; set => _bonusStamina = Mathf.Max(0, value); }
        public float MaxHealth => _baseMaxHealth + 8f * _bonusStamina;
        /// <summary>ดาเมจพื้นฐานของผู้เล่น = ฐาน x (1 + 4% x Strength)</summary>
        public float AttackDamage => _baseAttackDamage * (1f + 0.04f * _strength);

        public int Agility
        {
            get => _agility;
            set => _agility = Mathf.Max(0, value);
        }

        /// <summary>ความเร็วเดิน = ฐาน x (1 + 2% x Agility)</summary>
        public float MoveSpeed =>
            _movement.BaseMoveSpeed * (1f + _movement.AgilitySpeedBonusPerPoint * _agility);
    }
}
