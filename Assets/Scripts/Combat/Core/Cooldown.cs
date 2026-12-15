using System;

namespace DuneRaiders.Combat
{
    /// <summary>Charge-based cooldown. Charges recharge one at a time.</summary>
    public sealed class Cooldown
    {
        public float CooldownSeconds { get; set; }
        public int MaxCharges { get; private set; }
        public int Charges { get; private set; }
        /// <summary>Seconds of progress toward the next charge.</summary>
        public float Progress { get; private set; }

        public Cooldown(float cooldownSeconds, int maxCharges = 1)
        {
            if (maxCharges < 1) throw new ArgumentOutOfRangeException(nameof(maxCharges));
            CooldownSeconds = Math.Max(0f, cooldownSeconds);
            MaxCharges = maxCharges;
            Charges = maxCharges;
        }

        public bool IsReady => Charges > 0;

        /// <summary>0..1 progress of the recharging charge (1 when full).</summary>
        public float Fill => Charges >= MaxCharges || CooldownSeconds <= 0f ? 1f : Progress / CooldownSeconds;

        public void SetMaxCharges(int maxCharges)
        {
            if (maxCharges < 1) throw new ArgumentOutOfRangeException(nameof(maxCharges));
            MaxCharges = maxCharges;
            if (Charges > MaxCharges) Charges = MaxCharges;
        }

        public bool TryConsume()
        {
            if (Charges <= 0) return false;
            Charges--;
            return true;
        }

        public void Tick(float dt)
        {
            if (Charges >= MaxCharges) { Progress = 0f; return; }
            if (CooldownSeconds <= 0f) { Charges = MaxCharges; Progress = 0f; return; }
            Progress += dt;
            while (Progress >= CooldownSeconds && Charges < MaxCharges)
            {
                Progress -= CooldownSeconds;
                Charges++;
            }
            if (Charges >= MaxCharges) Progress = 0f;
        }

        /// <summary>Refund a fraction of the full cooldown (e.g. 0.10 = 10%).</summary>
        public void Refund(float fraction) => Tick(CooldownSeconds * Math.Max(0f, fraction));

        public void Reset() { Charges = MaxCharges; Progress = 0f; }
    }
}
