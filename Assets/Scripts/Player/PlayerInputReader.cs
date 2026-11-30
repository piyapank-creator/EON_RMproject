using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EON.Player
{
    /// <summary>
    /// อ่าน Input จาก EON_Input.inputactions (Keyboard + Gamepad) แล้วส่งต่อเป็น property/event (WBS 2.1.1)
    /// </summary>
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset _actions;
        [SerializeField] private string _mapName = "Player";

        private InputActionMap _map;
        private InputAction _move, _attack, _dash, _skill1, _skill2, _skill3, _useItem, _interact, _pause;

        public Vector2 Move => _move != null ? Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f) : Vector2.zero;
        public bool AttackHeld => _attack != null && _attack.IsPressed();

        public event Action AttackPressed;
        public event Action DashPressed;
        public event Action<int> SkillPressed; // 1..3
        public event Action UseItemPressed;
        public event Action InteractPressed;
        public event Action PausePressed;

        private void Awake()
        {
            _map = _actions.FindActionMap(_mapName, true);
            _move = _map.FindAction("Move", true);
            _attack = _map.FindAction("Attack", true);
            _dash = _map.FindAction("Dash", true);
            _skill1 = _map.FindAction("Skill1", true);
            _skill2 = _map.FindAction("Skill2", true);
            _skill3 = _map.FindAction("Skill3", true);
            _useItem = _map.FindAction("UseItem", true);
            _interact = _map.FindAction("Interact", true);
            _pause = _map.FindAction("Pause", true);
        }

        private void OnEnable()
        {
            _attack.performed += OnAttack;
            _dash.performed += OnDash;
            _skill1.performed += OnSkill1;
            _skill2.performed += OnSkill2;
            _skill3.performed += OnSkill3;
            _useItem.performed += OnUseItem;
            _interact.performed += OnInteract;
            _pause.performed += OnPause;
            _map.Enable();
        }

        private void OnDisable()
        {
            _map.Disable();
            _attack.performed -= OnAttack;
            _dash.performed -= OnDash;
            _skill1.performed -= OnSkill1;
            _skill2.performed -= OnSkill2;
            _skill3.performed -= OnSkill3;
            _useItem.performed -= OnUseItem;
            _interact.performed -= OnInteract;
            _pause.performed -= OnPause;
        }

        private void OnAttack(InputAction.CallbackContext _) => AttackPressed?.Invoke();
        private void OnDash(InputAction.CallbackContext _) => DashPressed?.Invoke();
        private void OnSkill1(InputAction.CallbackContext _) => SkillPressed?.Invoke(1);
        private void OnSkill2(InputAction.CallbackContext _) => SkillPressed?.Invoke(2);
        private void OnSkill3(InputAction.CallbackContext _) => SkillPressed?.Invoke(3);
        private void OnUseItem(InputAction.CallbackContext _) => UseItemPressed?.Invoke();
        private void OnInteract(InputAction.CallbackContext _) => InteractPressed?.Invoke();
        private void OnPause(InputAction.CallbackContext _) => PausePressed?.Invoke();
    }
}
