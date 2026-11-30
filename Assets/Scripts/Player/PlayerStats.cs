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

        public PlayerMovementData Movement => _movement;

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
