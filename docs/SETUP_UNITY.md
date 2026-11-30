# ขั้นตอนสร้างโปรเจกต์ Unity และใส่เข้า repo (WBS 1.1.1, 1.1.2, 1.2.1)

คนที่ 1 (ปิยพันธ์) ทำ แล้วอีกคนทดลอง clone เพื่อยืนยัน

1. Unity Hub → New project → เทมเพลต **2D (URP)** ตั้งชื่อ `EON` ใส่ไว้ในโฟลเดอร์ชั่วคราว
2. คัดลอก `ProjectSettings/` และ `Packages/` จากโปรเจกต์ใหม่ มาไว้ใน repo นี้ (โฟลเดอร์ `Assets/` ของโปรเจกต์ใหม่ให้ใช้ของ repo นี้ เพราะมีโครงโฟลเดอร์ไว้แล้ว)
3. เปิดโปรเจกต์ใน Unity → Package Manager ติดตั้ง Input System, Cinemachine, 2D Tilemap Editor, 2D Animation (ตอนติดตั้ง Input System ให้กดยอมรับการ restart และเปลี่ยน Active Input Handling)
4. Edit → Project Settings → Editor ตั้ง Force Text / Visible Meta Files
5. รัน `git lfs install` แล้วสร้าง repo บน GitHub (private) แล้ว
   ```
   git remote add origin <url>
   git add . && git commit -m "chore: initial Unity project"
   git push -u origin main && git switch -c develop && git push -u origin develop
   ```
6. เพิ่มผู้ร่วมงานใน GitHub แล้วตั้ง branch protection ให้ `main` ต้องผ่าน PR
7. อีกคน clone มาเปิดด้วย Unity เวอร์ชันเดียวกัน ยืนยันว่า build ได้ (ปิดงาน 1.1.1/1.1.2/1.2.1)
