using UnityEngine;

namespace EON.Player
{
    /// <summary>แสดงสถานะผู้เล่นบนจอตอนทดสอบ (ปิด/ลบได้เมื่อมี HUD จริง ตอน WBS 2.4.3)</summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerDebugOverlay : MonoBehaviour
    {
        private PlayerController _controller;

        private void Awake() => _controller = GetComponent<PlayerController>();

        private void OnGUI()
        {
            var d = _controller.Dash;
            GUI.Label(new Rect(10, 10, 420, 20),
                $"State: {_controller.State.Current}   Invincible: {_controller.IsInvincible}");
            GUI.Label(new Rect(10, 30, 420, 20),
                $"Dash cooldown: {d.CooldownRemaining:0.00}s   Facing: {_controller.Facing}");
            GUI.Label(new Rect(10, 50, 520, 20),
                "Aim: Mouse/Right Stick | Move: WASD/Arrows/Stick | Dash: Space/Shift/A | Attack: J/Click/X | Guard (ค้าง): F/RMB/LT | T = test hit | Y = die");
        }
    }
}
