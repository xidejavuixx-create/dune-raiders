namespace DuneRaiders.Combat
{
    /// <summary>
    /// Parry timing. Pressing melee opens a short window; an incoming attack inside the window is parried.
    /// A successful parry starts the parry cooldown; a missed window does not.
    /// </summary>
    public sealed class ParryWindow
    {
        public float WindowSeconds { get; set; }
        public Cooldown ParryCooldown { get; }
        float _windowRemaining;

        public ParryWindow(float windowSeconds, float cooldownSeconds)
        {
            WindowSeconds = windowSeconds;
            ParryCooldown = new Cooldown(cooldownSeconds);
        }

        public bool IsOpen => _windowRemaining > 0f;

        /// <summary>Returns true if a window was opened (parry is off cooldown).</summary>
        public bool Open()
        {
            if (!ParryCooldown.IsReady) return false;
            _windowRemaining = WindowSeconds;
            return true;
        }

        public void Tick(float dt)
        {
            if (_windowRemaining > 0f) _windowRemaining -= dt;
            ParryCooldown.Tick(dt);
        }

        /// <summary>Call when an attack would land. True = parried (caller negates the hit and counters).</summary>
        public bool TryParry()
        {
            if (!IsOpen) return false;
            _windowRemaining = 0f;
            ParryCooldown.TryConsume();
            return true;
        }
    }
}
