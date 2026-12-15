namespace DuneRaiders.Combat
{
    /// <summary>Tracks double-jump and the shemagh glide (limited glide time per airtime).</summary>
    public sealed class AirMovement
    {
        public int MaxAirJumps { get; set; }
        public float MaxGlideSeconds { get; set; }
        public int AirJumpsLeft { get; private set; }
        public float GlideLeft { get; private set; }
        public bool IsGliding { get; private set; }

        public AirMovement(int maxAirJumps, float maxGlideSeconds)
        {
            MaxAirJumps = maxAirJumps;
            MaxGlideSeconds = maxGlideSeconds;
            Land();
        }

        public void Land()
        {
            AirJumpsLeft = MaxAirJumps;
            GlideLeft = MaxGlideSeconds;
            IsGliding = false;
        }

        public bool TryAirJump()
        {
            if (AirJumpsLeft <= 0) return false;
            AirJumpsLeft--;
            return true;
        }

        /// <summary>Glide is available only after the air jump is spent, while falling and holding jump.</summary>
        public void TickGlide(float dt, bool jumpHeld, bool falling)
        {
            IsGliding = jumpHeld && falling && AirJumpsLeft == 0 && GlideLeft > 0f;
            if (IsGliding) GlideLeft -= dt;
        }
    }
}
