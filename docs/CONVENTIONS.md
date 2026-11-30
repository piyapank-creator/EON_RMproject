# EON – Conventions (WBS 1.1.3, 1.2.2)

## Git branch
- `main`: รุ่นที่เล่นได้เสมอ (merge ผ่าน PR เท่านั้น)
- `develop`: รวมงานของ Phase ปัจจุบัน
- `feature/<wbs>-<ชื่อสั้น>` เช่น `feature/2.1.2-player-controller`
- `fix/<ชื่อสั้น>` สำหรับแก้บั๊ก

## กติกา Pull Request
1. แตก branch จาก `develop` → ทำงาน → เปิด PR เข้า `develop`
2. ต้องมีอีกคนในทีม review อย่างน้อย 1 คนก่อน merge
3. ห้าม push ตรงเข้า `main` / `develop`
4. จบแต่ละ Phase: merge `develop` → `main` และติด tag เช่น `phase-1`
5. commit message สั้น ชัด เช่น `feat: add dash cooldown (2.1.3)`

## ลดปัญหา merge ใน Unity
- ตั้ง Project Settings → Editor → Asset Serialization = **Force Text**, Version Control = **Visible Meta Files**
- คนละคนทำคนละซีน/Prefab ถ้าเลี่ยงไม่ได้ให้แจ้งในกลุ่มก่อนแก้
- ตั้ง UnityYAMLMerge เป็น merge tool ของ Git

## ตั้งชื่อ
| ชนิด | รูปแบบ | ตัวอย่าง |
|---|---|---|
| Class / Script | PascalCase | `PlayerController` |
| ตัวแปร private | `_camelCase` | `_moveSpeed` |
| ตัวแปร public/property | PascalCase | `MaxHealth` |
| Prefab / ScriptableObject | PascalCase มี prefix | `Enemy_Melee`, `Weapon_Sword` |
| Sprite | `ชนิด_ชื่อ_สถานะ_เฟรม` | `knight_idle_01` |
| Scene | `Scn_` | `Scn_MainMenu` |

## โครงสร้าง Assets
`Scripts/` (Core, Player, Enemies, Combat, Items, Progression, UI, Save) · `Data/` (ScriptableObject) · `Prefabs/` · `Art/` · `Audio/` · `Scenes/` · `Animations/`

## หลักโค้ด
- ค่าที่ปรับบาลานซ์ได้ (HP, ดาเมจ, EXP, ราคา) อยู่ใน ScriptableObject ไม่ hard-code
- แยก component เล็ก ๆ ใช้ซ้ำ เช่น `Health` ใช้ทั้งผู้เล่นและศัตรู
- ติดต่อข้ามระบบด้วย event/interface ไม่ผูก reference แน่น
