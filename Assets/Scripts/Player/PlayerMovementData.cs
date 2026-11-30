using UnityEngine;

namespace EON.Player
{
    /// <summary>
    /// ค่าบาลานซ์การเคลื่อนที่ของผู้เล่น (WBS 2.1.2 / 2.1.3) ปรับได้ใน Inspector โดยไม่แก้โค้ด
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerMovementData", menuName = "EON/Player Movement Data")]
    public class PlayerMovementData : ScriptableObject
    {
        [Header("Move")]
        [Min(0f)] public float BaseMoveSpeed = 5f;
        [Tooltip("GDD: Agility +2% ความเร็วเคลื่อนที่ต่อแต้ม")]
        [Min(0f)] public float AgilitySpeedBonusPerPoint = 0.02f;

        [Header("Dash")]
        [Min(0f)] public float DashSpeed = 14f;
        [Min(0.01f)] public float DashDuration = 0.18f;
        [Min(0f)] public float DashCooldown = 0.8f;
        [Tooltip("ช่วงอมตะ (i-frame) นับจากเริ่ม Dash")]
        [Min(0f)] public float DashInvincibleDuration = 0.22f;

        [Header("Attack")]
        [Tooltip("ตัวคูณความเร็วเดินขณะโจมตี (0 = หยุดนิ่ง)")]
        [Range(0f, 1f)] public float AttackMoveMultiplier = 0.3f;

        [Header("Hurt")]
        [Min(0f)] public float HurtStunDuration = 0.25f;
        [Min(0f)] public float HurtInvincibleDuration = 0.6f;
        [Tooltip("ความเร็วที่ knockback ลดลงต่อวินาที")]
        [Min(0f)] public float KnockbackDecay = 30f;
    }
}
