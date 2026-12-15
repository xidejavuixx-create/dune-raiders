namespace DuneRaiders.Combat
{
    public struct HitContext
    {
        public float BaseDamage;
        public bool IsPrecision;            // weak point hit
        public float PrecisionMultiplier;   // e.g. 1.6
        public bool IsFinalRound;
        public float FinalRoundWeakPointBonus; // e.g. 0.25 => +25% on final-round precision hits
        public bool TargetMarked;
        public float MarkedDamageTakenBonus;  // e.g. 0.25
        public float FlatMultiplier;          // perks, buffs (1 = none)
    }

    public static class DamageCalculator
    {
        public static float Compute(in HitContext h)
        {
            float dmg = h.BaseDamage;
            if (h.IsPrecision)
            {
                dmg *= h.PrecisionMultiplier <= 0f ? 1f : h.PrecisionMultiplier;
                if (h.IsFinalRound) dmg *= 1f + h.FinalRoundWeakPointBonus;
            }
            if (h.TargetMarked) dmg *= 1f + h.MarkedDamageTakenBonus;
            dmg *= h.FlatMultiplier <= 0f ? 1f : h.FlatMultiplier;
            return dmg;
        }
    }
}
