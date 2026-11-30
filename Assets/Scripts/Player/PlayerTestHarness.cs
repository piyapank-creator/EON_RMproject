using UnityEngine;
using UnityEngine.InputSystem;

namespace EON.Player
{
    /// <summary>
    /// ตัวช่วยทดสอบใน Test Arena: T = ทดสอบโดนตี, Y = ตาย, U = ท่าโจมตีจำลอง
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

        private void OnEnable() => _input.AttackPressed += OnAttack;
        private void OnDisable() => _input.AttackPressed -= OnAttack;

        private void OnAttack() => _controller.BeginAttack(0.3f);

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.tKey.wasPressedThisFrame) _controller.TakeHit(-_controller.Facing * 8f);
            if (kb.yKey.wasPressedThisFrame) _controller.Die();
        }
    }
}
