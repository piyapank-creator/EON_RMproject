using System;

namespace EON.Player
{
    public enum PlayerState
    {
        Idle = 0,
        Move = 1,
        Dash = 2,
        Attack = 3,
        Hurt = 4,
        Dead = 5,
        Guard = 6
    }

    /// <summary>
    /// State Machine ผู้เล่นแบบเบา (WBS 2.1.5) Dead เป็นสถานะสุดท้าย ออกไม่ได้
    /// </summary>
    public class PlayerStateMachine
    {
        public PlayerState Current { get; private set; } = PlayerState.Idle;

        /// <summary>(สถานะเดิม, สถานะใหม่)</summary>
        public event Action<PlayerState, PlayerState> StateChanged;

        /// <summary>บังคับเปลี่ยนสถานะแม้อยู่ใน Dead (ใช้ตอนเกิดใหม่)</summary>
        public void ForceSet(PlayerState next)
        {
            if (next == Current) return;
            var previous = Current;
            Current = next;
            StateChanged?.Invoke(previous, next);
        }

        public bool TrySet(PlayerState next)
        {
            if (Current == PlayerState.Dead || next == Current) return false;
            var previous = Current;
            Current = next;
            StateChanged?.Invoke(previous, next);
            return true;
        }
    }
}
