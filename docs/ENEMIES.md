# EON – Enemy AI (Phase 2)

## Reaver (Melee) — `Assets/Scripts/Enemies/EnemyMelee.cs`
FSM ตาม GDD §6: **Idle → Chase → Telegraph → Attack → Recover** (+ Hurt, Dead)

| พารามิเตอร์ | ค่าเริ่มต้น | หมายเหตุ |
|---|---|---|
| HP / ดาเมจฐาน | 30 / 8 | GDD §6 — สเกลด้วย `ApplyScale(hpMult, dmgMult)` = ค่า × (1+0.1×Area) × ความยาก |
| Aggro / Lose range | 6.5 / 10 | เห็นผู้เล่นแล้วไล่ ถ้าห่างเกิน 10 กลับ Idle |
| Move speed | 3.0 | ผู้เล่น Knight เดิน 4.0 → ยังหนีทัน |
| Telegraph | 0.42 วิ | วงเตือนสีแดงรูปพัด 140° ที่พื้น ทึบขึ้นเรื่อยๆ ตัวศัตรูเรืองแดง |
| Strike | range 1.6 · arc 140° | ล็อกทิศตอนเริ่มฟัน หลบได้ด้วย Dash / ถอยออกนอกพัด / Guard |
| Recover | 0.5 วิ | ช่วงเปิดโอกาสสวนกลับ |
| Hurt stun | 0.25 วิ | โดนตีระหว่าง Telegraph = สะดุดยกเลิกท่า (เปิด `Super Armor` เพื่อไม่ให้สะดุด) |
| ท่าฟัน (Attack) | 0.28 วิ | impact ที่ ~40% ของท่า |
| **Dash หลบ** | โอกาส 65% · คูลดาวน์ 2.2 วิ | เห็นผู้เล่นเริ่มฟันในระยะ 2.3 → Dash เฉียงถอย 0.2 วิ (ตัวโปร่งแสง, i-frame, ขึ้น "MISS", มีเงาตกค้างสีฟ้า + ฝุ่นฟุ้ง จาก `DashEffect`) → จังหวะนี้เป็นโอกาสให้ศัตรูสวน |

ใช้ `Health` / `Hurtbox` / `IDamageable` / `DamagePopup` / `WorldHealthBar` ชุดเดียวกับผู้เล่น (ดู `docs/COMBAT.md`)

## สไปรต์ (96×128, PPU 96, pivot เท้า)
`Assets/Art/Sprites/Enemies/Reaver/enemy_reaver_<front|back|side>_<anim>_<nn>.png` — 84 เฟรม
idle 4 · walk 6 · telegraph 4 · attack 5 · hurt 1 · death 8 ต่อมุมมอง (ซ้ายใช้ side + flipX)
เล่นด้วย `EnemySpriteAnimator` (ไม่ใช้ Animator) เลือกมุมมองจากทิศที่หัน

## วิธีติดตั้ง/ทดสอบ
1. เมนู **EON ▸ Phase 2 ▸ Setup Enemy (Reaver)** → ตั้งค่า import, สร้าง `Assets/Prefabs/Enemy_Reaver.prefab`, วาง Reaver_A/B/C ใน `Scn_TestArena`
2. กด Play: ยืนนิ่งให้ถูกไล่ → ทดสอบ Dash/Guard/ฟันสวน · `K` ฆ่าศัตรูทั้งฉาก

## ท่าตาย (Death) — กระดูกแตกกระจาย
เฟรม 1–2: แสงวาบที่อก (แรงกระแทก) → เฟรม 3–5: ชิ้นส่วนทุกชิ้น (กะโหลก, อก, สะโพก, ขา 2, แขน 2, ไหล่เกราะ 2, ดาบ และเศษกระดูกเล็กๆ) ลอยกระเด็นออกจากกันเป็นวิถีโค้ง
เฟรม 6–8: ตกถึงพื้นเด้งเล็กน้อยแล้วนิ่งเป็นกองกระดูกกระจัดกระจาย (แสงตาดับ) · ฝุ่นฟุ้งตอนกระแทกพื้น (~55% ของท่า)
ศพนอนค้าง `Despawn Delay` (3 วิ) → จางหายใน 0.8 วิ แล้วลบทิ้ง
(สคริปต์สร้างภาพ: `enemy_anim.py` ในชุดงานศิลป์ — ปรับตำแหน่งตกของแต่ละชิ้นได้ที่ `death_fb` / `death_side`)
