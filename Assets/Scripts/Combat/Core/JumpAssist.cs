namespace DuneRaiders.Combat
{
    /// <summary>
    /// Coyote time (jump shortly after walking off a ledge) and jump buffering (press slightly before landing).
    /// Standard platformer forgiveness so jumps feel responsive on hand-drawn, imprecise ledges.
    /// </summary>
    public sealed class JumpAssist
    {
        public float CoyoteSeconds { get; set; }
        public float BufferSeconds { get; set; }
        float _sinceGrounded = float.MaxValue;
        float _sincePressed = float.MaxValue;
        bool _consumed;

        public JumpAssist(float coyoteSeconds = 0.1f, float bufferSeconds = 0.12f)
        {
            CoyoteSeconds = coyoteSeconds;
            BufferSeconds = bufferSeconds;
        }

        public void Tick(float dt, bool grounded, bool jumpPressedThisFrame)
        {
            if (grounded) { _sinceGrounded = 0f; _consumed = false; }
            else if (_sinceGrounded < float.MaxValue) _sinceGrounded += dt;

            if (jumpPressedThisFrame) _sincePressed = 0f;
            else if (_sincePressed < float.MaxValue) _sincePressed += dt;
        }

        /// <summary>True once when a ground jump should happen this frame.</summary>
        public bool TryConsumeGroundJump()
        {
            bool canGround = !_consumed && _sinceGrounded <= CoyoteSeconds;
            bool wantJump = _sincePressed <= BufferSeconds;
            if (!canGround || !wantJump) return false;
            _consumed = true;
            _sincePressed = float.MaxValue;
            _sinceGrounded = float.MaxValue;
            return true;
        }

        /// <summary>Call when an air jump used the press, so it is not replayed on landing.</summary>
        public void ClearBuffer() => _sincePressed = float.MaxValue;

        public bool HasBufferedPress => _sincePressed <= BufferSeconds;
    }
}
