using UnityEngine;

namespace EON.Combat
{
    public enum AttackShape
    {
        /// <summary>วงรัศมี Range จำกัดมุม ArcDegrees ไปทางที่หัน (ฟันกวาด)</summary>
        Arc,
        /// <summary>สี่เหลี่ยมยาว Range กว้าง Width ไปทางที่หัน (แทง)</summary>
        Box
    }

    /// <summary>
    /// ข้อมูลท่าโจมตีหนึ่งท่า (ปรับบาลานซ์ได้โดยไม่แตะโค้ด) สร้างจากเมนู Assets > Create > EON > Combat > Attack Data
    /// ใช้ซ้ำกับ Class อื่นและศัตรูได้
    /// </summary>
    [CreateAssetMenu(menuName = "EON/Combat/Attack Data", fileName = "Attack_New")]
    public class AttackData : ScriptableObject
    {
        public string DisplayName = "Attack";

        [Header("ดาเมจ")]
        [Tooltip("คูณกับดาเมจพื้นฐานของผู้โจมตี")]
        [Min(0f)] public float DamageMultiplier = 1f;
        [Tooltip("โอกาสคริติคอล (0-1) ดาเมจ x CritMultiplier")]
        [Range(0f, 1f)] public float CritChance = 0.05f;
        [Min(1f)] public float CritMultiplier = 1.5f;

        [Header("พื้นที่โดน")]
        public AttackShape Shape = AttackShape.Arc;
        [Tooltip("Arc = รัศมี, Box = ความยาว (หน่วยโลก วัดจากกลางตัว)")]
        [Min(0.1f)] public float Range = 1.5f;
        [Tooltip("เฉพาะ Arc: มุมกวาดรวม (องศา)")]
        [Range(10f, 360f)] public float ArcDegrees = 110f;
        [Tooltip("เฉพาะ Box: ความกว้าง")]
        [Min(0.1f)] public float Width = 0.7f;

        [Header("จังหวะ (สัดส่วนของความยาวท่า 0-1)")]
        [Range(0f, 1f)] public float ActiveStart = 0.35f;
        [Range(0f, 1f)] public float ActiveEnd = 0.7f;

        [Header("Feedback")]
        [Min(0f)] public float Knockback = 6f;
        [Tooltip("หยุดเวลาเมื่อโดน (วินาที) เพิ่มความหนักมือ")]
        [Min(0f)] public float HitStop = 0.05f;
        [Min(0f)] public float CameraShake = 0.25f;
    }
}
