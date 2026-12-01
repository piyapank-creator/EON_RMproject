# EON – ปุ่มควบคุม (WBS 2.1.1)

Input Actions อยู่ที่ `Assets/Settings/EON_Input.inputactions` (Action Map `Player`)

| Action | Keyboard / Mouse | Gamepad |
|---|---|---|
| Move | WASD / ลูกศร | Left Stick / D-Pad |
| Aim (ทิศที่หัน/โจมตี) | เลื่อนเมาส์ | Right Stick |
| Attack | J / คลิกซ้าย | X (West) |
| Dash | Space / Left Shift | A (South) |
| Guard (ค้างปุ่ม) | F / คลิกขวา | LT |
| Skill 1 | 1 / K | Y (North) |
| Skill 2 | 2 / L | B (East) |
| Skill 3 | 3 / ; | RB |
| Use Item | Q | LB |
| Interact | E | RT |
| Pause | Esc | Start |

## ทดสอบใน Scn_TestArena
- สร้างฉากใหม่ได้ด้วยเมนู **EON > Phase 1 > Build Test Arena (2.1)**
- ปุ่มช่วยทดสอบ (เฉพาะฉากทดสอบ): `T` จำลองโดนตี, `Y` จำลองตาย, `G` สลับค้าง Guard, ปุ่ม Attack เล่นคอมโบฟัน 3 ท่า
- ค่าความเร็ว/Dash ปรับที่ `Assets/Data/Classes/PlayerMovementData.asset`

## Guard (ป้องกัน)
- ค้างปุ่มเพื่อป้องกัน ปล่อยแล้วกลับ Idle/Move เดินได้ช้าลง (`GuardMoveMultiplier` 0.35) และ Dash ออกจาก Guard ได้
- กันได้เฉพาะการโจมตีจาก **ด้านหน้า** (`GuardMinFrontDot`); กันสำเร็จ → ไม่เข้า Hurt, knockback เหลือ 30%, อมตะสั้นๆ 0.15 วินาที
- ระบบดาเมจ (2.2.2) ต้องคูณดาเมจด้วย `PlayerController.DamageMultiplier` (ระหว่าง Guard = `GuardDamageMultiplier` 0.4 = ลด 60%)

## Animation ผู้เล่น (Ashen Knight)
- เฟรมอยู่ที่ `Assets/Art/Sprites/Player/knight_{idle,walk,attack,dash,guard,hurt}_NN.png` (canvas 176×176, PPU 96)
- สร้าง clip/Animator ใหม่ได้ด้วยเมนู **EON > Phase 1 > Apply Ashen Knight (Sprites + Animations)**
- ตัวละคร **หันและโจมตีไปทางเมาส์** (Gamepad: Right Stick, ถ้าไม่เล็งจะหันตามทิศเดิน) · ทิศถูกล็อกระหว่าง Dash และท่าโจมตี · Guard กันตามทิศที่เล็ง
- มุมภาพ: เล็งขึ้น = มุมหลัง (`knight_back_*`) · เล็งซ้าย/ขวา = มุมข้าง (`knight_side_*`, ซ้ายใช้ `flipX`) · เล็งลง = มุมหน้า (มี hysteresis กันสลับรัว)
- `PlayerAnimatorDriver` สลับสไปรท์มุมหลัง/ข้างใน LateUpdate จากคู่ที่ตั้งไว้อัตโนมัติด้วยเมนู Apply Ashen Knight

## คอมโบฟัน 3 ท่า (`PlayerMeleeCombo`)
| ท่า | ลักษณะ | ความยาว |
|---|---|---|
| 1 | ฟันลงจากเหนือหัว | 0.30 s |
| 2 | ก้มตัวไปข้างหน้าเล็กน้อย แล้วฟันแนวนอน (แกน X) ซ้าย→ขวา | 0.30 s |
| 3 | แทงพุ่งไปข้างหน้า | 0.35 s |

- กดรัวได้: ปุ่มที่กดระหว่างท่าถูกจำไว้ (buffer 0.3 s) และต่อท่าถัดไปเมื่อท่าปัจจุบันเล่นเกิน 55%
- หลังจบท่า ต้องกดภายใน 0.35 s จึงต่อคอมโบ ไม่งั้นเริ่มท่า 1 ใหม่ · โดนตีแล้วคอมโบรีเซ็ต
- ระบบ Hitbox (2.2.3) ให้อ่านท่าจาก `PlayerController.ComboStep` (0-2) และปรับความยาวท่าที่ Inspector ของ `PlayerMeleeCombo`

## ระบบต่อสู้
รายละเอียดดาเมจ/Hitbox/Guard/ปุ่มทดสอบ ดู [COMBAT.md](COMBAT.md)
