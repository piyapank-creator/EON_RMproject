# EON – ปุ่มควบคุม (WBS 2.1.1)

Input Actions อยู่ที่ `Assets/Settings/EON_Input.inputactions` (Action Map `Player`)

| Action | Keyboard / Mouse | Gamepad |
|---|---|---|
| Move | WASD / ลูกศร | Left Stick / D-Pad |
| Attack | J / คลิกซ้าย | X (West) |
| Dash | Space / Left Shift | A (South) |
| Skill 1 | 1 / K | Y (North) |
| Skill 2 | 2 / L | B (East) |
| Skill 3 | 3 / ; | RB |
| Use Item | Q | LB |
| Interact | E | RT |
| Pause | Esc | Start |

## ทดสอบใน Scn_TestArena
- สร้างฉากใหม่ได้ด้วยเมนู **EON > Phase 1 > Build Test Arena (2.1)**
- ปุ่มช่วยทดสอบ (เฉพาะฉากทดสอบ): `T` จำลองโดนตี, `Y` จำลองตาย, ปุ่ม Attack จำลองท่าโจมตี 0.3 วินาที
- ค่าความเร็ว/Dash ปรับที่ `Assets/Data/Classes/PlayerMovementData.asset`
