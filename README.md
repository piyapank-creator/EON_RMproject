# EON

เกม 2D Roguelite Action RPG มุมมอง Top-down ที่มีระบบ Class และความก้าวหน้าถาวร
พัฒนาด้วย Unity (2D) + C# · โครงงานของ ปิยพันธ์ แก้วเก็บคำ และ พัทธดนย์ คำนัน

## เริ่มใช้งาน (ครั้งแรก)
1. ติดตั้ง Git และ **Git LFS** แล้วรัน `git lfs install`
2. เลือก Unity **เวอร์ชันเดียวกันทั้งทีม** (ดูไฟล์ `ProjectSettings/ProjectVersion.txt` หลังสร้างโปรเจกต์) ติดตั้งผ่าน Unity Hub
3. clone repo แล้วเปิดโฟลเดอร์นี้ด้วย Unity Hub
4. ตั้งค่า Project Settings → Editor: Asset Serialization = Force Text, Version Control = Visible Meta Files
5. ติดตั้ง Package: Input System, Cinemachine, 2D Tilemap Editor, 2D Animation

> หมายเหตุ: repo นี้ยังไม่มีไฟล์ `ProjectSettings/` และ `Packages/` เพราะต้องให้ Unity Editor สร้างตอนสร้างโปรเจกต์ครั้งแรก (WBS 1.1.1) ดูขั้นตอนใน `docs/SETUP_UNITY.md`

## เอกสาร
- `docs/GDD.md` – Game Design Document ฉบับย่อ
- `docs/CONVENTIONS.md` – กติกา Git, การตั้งชื่อ, โครงสร้างโฟลเดอร์
- `docs/ART_GUIDE.md` / `docs/AUDIO_GUIDE.md` – แนวทางภาพและเสียง
- `docs/SETUP_UNITY.md` – ขั้นตอนสร้างโปรเจกต์ Unity และใส่เข้า repo

## แผนงาน
27 พ.ย. 69 – 31 มี.ค. 70 · Phase 0 → 4 → ส่งมอบ (ดู WBS ในไฟล์ Sheets ของทีม)
