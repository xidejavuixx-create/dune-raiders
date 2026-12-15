namespace DuneRaiders.Combat
{
    /// <summary>Dodge roll with leading invulnerability frames and a cooldown.</summary>
    public sealed class DodgeRoll
    {
        public float DurationSeconds { get; set; }
        public float InvulnerableSeconds { get; set; }
        public Cooldown Cooldown { get; }
        float _elapsed = float.MaxValue;

        public DodgeRoll(float durationSeconds, float invulnerableSeconds, float cooldownSeconds)
        {
            DurationSeconds = durationSeconds;
            InvulnerableSeconds = invulnerableSeconds;
            Cooldown = new Cooldown(cooldownSeconds);
        }

        public bool IsRolling => _elapsed < DurationSeconds;
        public bool IsInvulnerable => _elapsed < InvulnerableSeconds;

        public bool TryStart()
        {
            if (IsRolling || !Cooldown.TryConsume()) return false;
            _elapsed = 0f;
            return true;
        }

        public void Tick(float dt)
        {
            if (_elapsed < float.MaxValue) _elapsed += dt;
            Cooldown.Tick(dt);
        }
    }
}
