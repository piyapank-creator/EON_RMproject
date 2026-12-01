using UnityEngine;
using UnityEngine.InputSystem;
using EON.Combat;

namespace EON.Player
{
    /// <summary>
    /// ตัวช่วยทดสอบใน Test Arena: T = ทดสอบโดนตี (10 ดาเมจจากด้านหน้า), Y = ตาย, G = สลับค้างป้องกัน, K = ฆ่าศัตรูทั้งฉาก, R = เกิดใหม่
    /// เอาออกก่อน build จริง (ใช้แค่ใน Scn_TestArena)
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerInputReader))]
    public class PlayerTestHarness : MonoBehaviour
    {
        private PlayerController _controller;
        private PlayerInputReader _input;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _input = GetComponent<PlayerInputReader>();
        }

        private void OnEnable()
        {
            _controller.State.StateChanged += LogState;
            _controller.Blocked += LogBlocked;
        }

        private void OnDisable()
        {
            _controller.State.StateChanged -= LogState;
            _controller.Blocked -= LogBlocked;
        }

        private static void LogState(PlayerState from, PlayerState to) => Debug.Log($"[Player] {from} -> {to}");
        private static void LogBlocked(Vector2 kb) => Debug.Log($"[Player] BLOCKED knockback={kb}");

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.tKey.wasPressedThisFrame)
                GetComponent<IDamageable>().TakeDamage(new DamageInfo
                    { Amount = 10f, Knockback = -_controller.Facing * 8f, SourceTeam = Team.Enemy });
            if (kb.yKey.wasPressedThisFrame) GetComponent<Health>().ApplyDamage(float.MaxValue);
            if (kb.kKey.wasPressedThisFrame)   // ฆ่าศัตรูทุกตัวในฉาก (ทดสอบตาย/เกิดใหม่)
                foreach (var hb in FindObjectsByType<Hurtbox>(FindObjectsSortMode.None))
                    if (hb.Target != null && hb.Team == Team.Enemy)
                        hb.Target.TakeDamage(new DamageInfo { Amount = 99999f, SourceTeam = Team.Player });
            if (kb.gKey.wasPressedThisFrame) _input.DebugGuardLatch = !_input.DebugGuardLatch;
        }
    }
}
