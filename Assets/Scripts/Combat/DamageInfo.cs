using UnityEngine;

namespace EON.Combat
{
    public enum Team { Neutral = 0, Player = 1, Enemy = 2 }

    /// <summary>ผลของการโจมตีต่อเป้าหมาย</summary>
    public enum HitResult { Ignored = 0, Blocked = 1, Hit = 2 }

    /// <summary>ข้อมูลการโจมตีหนึ่งครั้ง ส่งจากผู้โจมตีไปยัง <see cref="IDamageable"/> (Damage pipeline WBS 2.2.2)</summary>
    public struct DamageInfo
    {
        /// <summary>ดาเมจก่อนหักลดจากเป้าหมาย (รวมโบนัส Strength / ตัวคูณท่าแล้ว)</summary>
        public float Amount;
        /// <summary>จุดที่ใช้คำนวณทิศ (ตำแหน่งผู้โจมตี)</summary>
        public Vector2 Origin;
        /// <summary>ความเร็ว knockback ที่ผลักเป้าหมาย (ทิศ x ความแรง)</summary>
        public Vector2 Knockback;
        public Team SourceTeam;
        public bool IsCritical;
        public GameObject Source;
    }

    /// <summary>สิ่งที่รับดาเมจได้ (ผู้เล่น, ศัตรู, หีบ ฯลฯ) ตัว <see cref="Hurtbox"/> จะเรียกผ่าน interface นี้</summary>
    public interface IDamageable
    {
        Team Team { get; }
        HitResult TakeDamage(in DamageInfo info);
    }
}
