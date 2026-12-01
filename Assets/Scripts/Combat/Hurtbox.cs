using UnityEngine;

namespace EON.Combat
{
    /// <summary>
    /// พื้นที่ที่โดนตีได้ (WBS 2.2.2) ใส่คู่กับ Collider2D แบบ Trigger ขนาดเท่าตัว (แยกจาก collider ที่เท้าที่ใช้ชน)
    /// ส่งดาเมจต่อไปยัง <see cref="IDamageable"/> ที่อยู่บน root ของตัวละคร
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Hurtbox : MonoBehaviour
    {
        private IDamageable _target;

        public IDamageable Target => _target ??= GetComponentInParent<IDamageable>();
        public Team Team => Target != null ? Target.Team : Team.Neutral;
        public Collider2D Collider { get; private set; }

        private void Awake()
        {
            Collider = GetComponent<Collider2D>();
            Collider.isTrigger = true;
        }
    }
}
