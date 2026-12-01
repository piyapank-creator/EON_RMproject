# ระบบต่อสู้ (WBS 2.2)

## ภาพรวม
```
ผู้โจมตี ──DamageInfo──▶ Hurtbox ──▶ IDamageable ──▶ Health
 (PlayerMeleeAttack /          (Trigger ขนาดตัว)   (PlayerDamageable / TrainingDummy)
  TrainingDummy)
```
| ไฟล์ (`Assets/Scripts/Combat/`) | หน้าที่ |
|---|---|
| `Health` | HP ใช้ซ้ำได้ทั้งผู้เล่น/ศัตรู มี event `Changed/Damaged/Healed/Died` |
| `DamageInfo` + `IDamageable` | ข้อมูลการโจมตี (ดาเมจ, knockback, ทีม) และอินเทอร์เฟซของสิ่งที่รับดาเมจ |
| `Hurtbox` | Trigger คลุมตัว ส่งดาเมจต่อไปยัง `IDamageable` บน root |
| `AttackData` (ScriptableObject) | ค่าของแต่ละท่า: ตัวคูณดาเมจ, รูปทรง Arc/Box, ระยะ, มุม, ช่วงที่ตีโดน, knockback, hit-stop, shake |
| `PlayerMeleeAttack` | ผูกคอมโบ 3 ท่ากับพื้นที่โดนจริง ตีเป้าหมายเดียวกันได้ครั้งเดียวต่อท่า |
| `PlayerDamageable` | ผู้เล่นรับดาเมจ: เช็กอมตะ (Dash i-frame) → Guard → ลดดาเมจ → ลด HP → ตาย |
| `HitStop`, `DamagePopup`, `WorldHealthBar`, `PlayerHud` | Feedback: หยุดเวลาสั้นๆ, ตัวเลขดาเมจ, แถบ HP ศัตรู, HUD ผู้เล่น |
| `Enemies/TrainingDummy` | หุ่นซ้อม/ศัตรูทดสอบ (ชั่วคราว) ตัวแดงโจมตีกลับได้ |

## ค่าดาเมจ (ร่าง ปรับได้)
- ดาเมจผู้เล่น = `BaseAttackDamage (10)` × `(1 + 4% × Strength)` × ตัวคูณท่า × คริติคอล  (Knight: Strength 8 → 13.2 ต่อท่าแรก)
- HP ผู้เล่น = `BaseMaxHealth (140)` + `8 × BonusStamina` (BonusStamina = แต้มที่ได้จากเลเวลอัป)
- Guard: ลดดาเมจเหลือ `GuardDamageMultiplier` (0.4 = ลด 60% ตาม GDD) เฉพาะตอนโดนจากด้านหน้า · ถ้าโดนจากด้านหลังถือว่าโดนปกติ (ปรับได้ที่ `PlayerMovementData`)
- Dash i-frame และช่วงอมตะหลังโดนตีกันดาเมจทั้งหมด

| ท่า | รูปทรง | ตัวคูณ | ระยะ | ช่วงที่ตีโดน | Knockback |
|---|---|---|---|---|---|
| 1 ฟันลง | Arc 110° | ×1.0 | 0.95 | 40–70% | 6 |
| 2 ก้มฟันแนวนอน | Arc 170° | ×1.15 | 1.05 | 40–75% | 6.5 |
| 3 แทงพุ่ง | Box ยาว 1.2 กว้าง 0.6 | ×1.7 | 1.2 | 40–65% | 10 |

ระยะวัดจากกลางตัวถึงขอบ Hurtbox ของเป้าหมาย ตั้งให้พอดีกับความยาวดาบในรูป (ตัวละครต้องเข้าไปชิดเป้าหมายถึงจะตีโดน)

แก้ค่าได้ที่ `Assets/Data/Combat/Knight_Attack1-3.asset` (ไม่ต้องแก้โค้ด) เปิด Gizmos ในหน้า Game เพื่อเห็นเส้นเหลืองของพื้นที่โดน

## ตั้งค่า / ทดสอบ
1. เมนู **EON ▸ Phase 1 ▸ Setup Combat (2.2)** (รันซ้ำได้ ไม่ทับค่าที่แก้ใน AttackData)
2. เปิด `Scn_TestArena` กด Play: ฟันหุ่นสีส้ม (ไม่สู้กลับ), ศัตรูสีแดงเตือนแล้วฟันรอบตัว (ใช้ทดสอบ Guard / Dash หลบ)
3. ปุ่มทดสอบ: `T` โดนตี 10 · `Y` ตาย · `G` ค้าง Guard · `K` ฆ่าศัตรูทั้งฉาก · `R` เกิดใหม่
4. `PlayerTestHarness` และ `TrainingDummy` เป็นของชั่วคราว ลบ/แทนที่ด้วย Enemy AI ใน Phase ถัดไป

ศัตรูจริง (Enemy AI): ดู [ENEMIES.md](ENEMIES.md)
