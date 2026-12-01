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

        [Header("Guard")]
        [Tooltip("ตัวคูณความเร็วเดินขณะป้องกัน")]
        [Range(0f, 1f)] public float GuardMoveMultiplier = 0.35f;
        [Tooltip("ตัวคูณดาเมจที่รับเมื่อป้องกันสำเร็จ (0 = กันได้หมด) ระบบ Damage 2.2.2 ให้คูณด้วย PlayerController.DamageMultiplier")]
        [Range(0f, 1f)] public float GuardDamageMultiplier = 0.4f;
        [Tooltip("ตัวคูณ knockback เมื่อกันสำเร็จ")]
        [Range(0f, 1f)] public float GuardKnockbackMultiplier = 0.3f;
        [Tooltip("ช่วงอมตะสั้นๆ หลังกันสำเร็จ กันโดนหลายฮิตซ้อน")]
        [Min(0f)] public float GuardHitInvincibleDuration = 0.15f;
        [Tooltip("กันได้เฉพาะการโจมตีจากด้านหน้า: ค่า Dot ขั้นต่ำระหว่างทิศหันกับทิศผู้โจมตี")]
        [Range(-1f, 1f)] public float GuardMinFrontDot = 0.2f;

        [Header("Hurt")]
        [Min(0f)] public float HurtStunDuration = 0.25f;
        [Min(0f)] public float HurtInvincibleDuration = 0.6f;
        [Tooltip("ความเร็วที่ knockback ลดลงต่อวินาที")]
        [Min(0f)] public float KnockbackDecay = 30f;
    }
}
