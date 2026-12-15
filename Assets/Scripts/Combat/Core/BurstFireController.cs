using System;

namespace DuneRaiders.Combat
{
    public readonly struct ShotEvent
    {
        public readonly int RoundInBurst;   // 0-based
        public readonly bool IsFinalRound;
        public readonly float Spread;       // degrees, half-angle
        public ShotEvent(int roundInBurst, bool isFinalRound, float spread)
        { RoundInBurst = roundInBurst; IsFinalRound = isFinalRound; Spread = spread; }
    }

    public sealed class BurstFireSettings
    {
        public int BurstCount = 3;
        public float RoundSpacingSeconds = 0.07f;   // gap between rounds inside a burst
        public float BurstIntervalSeconds = 0.55f;  // start-to-start time between bursts
        public int Magazine = 18;
        public float ReloadSeconds = 1.4f;
        public float MaxSpreadDegrees = 4f;
        public float MinSpreadDegrees = 0.5f;
        public float SteadySeconds = 1.0f;          // hold time to reach minimum spread
    }

    /// <summary>
    /// Engine-independent burst rifle state machine. Call Tick every frame; shots are reported via OnShot.
    /// Holding the trigger steadies aim (spread shrinks). Empty magazine auto-reloads.
    /// </summary>
    public sealed class BurstFireController
    {
        public event Action<ShotEvent> OnShot;
        public event Action OnReloadStarted;
        public event Action OnReloadFinished;

        public BurstFireSettings Settings { get; }
        public int Ammo { get; private set; }
        public bool IsReloading { get; private set; }
        public float HeldSeconds { get; private set; }
        public bool InfiniteAmmo { get; set; }

        int _roundsLeftInBurst;
        int _roundIndex;
        float _roundTimer;
        float _burstTimer;
        float _reloadTimer;

        public BurstFireController(BurstFireSettings settings)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Ammo = settings.Magazine;
        }

        public bool IsFiringBurst => _roundsLeftInBurst > 0;

        public float CurrentSpread
        {
            get
            {
                var s = Settings;
                float t = s.SteadySeconds <= 0f ? 1f : Math.Min(1f, HeldSeconds / s.SteadySeconds);
                return s.MaxSpreadDegrees + (s.MinSpreadDegrees - s.MaxSpreadDegrees) * t;
            }
        }

        public void RequestReload()
        {
            if (IsReloading || IsFiringBurst || Ammo >= Settings.Magazine) return;
            BeginReload();
        }

        public void Tick(float dt, bool triggerHeld)
        {
            HeldSeconds = triggerHeld ? HeldSeconds + dt : 0f;
            if (_burstTimer > 0f) _burstTimer -= dt;

            if (IsReloading)
            {
                _reloadTimer -= dt;
                if (_reloadTimer <= 0f)
                {
                    IsReloading = false;
                    Ammo = Settings.Magazine;
                    OnReloadFinished?.Invoke();
                }
                return;
            }

            if (IsFiringBurst)
            {
                _roundTimer -= dt;
                while (_roundsLeftInBurst > 0 && _roundTimer <= 0f)
                {
                    FireRound();
                    _roundTimer += Settings.RoundSpacingSeconds;
                }
                return;
            }

            if (triggerHeld && _burstTimer <= 0f)
            {
                if (Ammo <= 0 && !InfiniteAmmo) { BeginReload(); return; }
                int available = InfiniteAmmo ? Settings.BurstCount : Math.Min(Settings.BurstCount, Ammo);
                _roundsLeftInBurst = available;
                _roundIndex = 0;
                _burstTimer = Settings.BurstIntervalSeconds;
                _roundTimer = 0f;
                FireRound();
                _roundTimer = Settings.RoundSpacingSeconds;
            }
        }

        void FireRound()
        {
            if (!InfiniteAmmo) Ammo--;
            _roundsLeftInBurst--;
            bool final = _roundsLeftInBurst == 0 && _roundIndex == Settings.BurstCount - 1;
            OnShot?.Invoke(new ShotEvent(_roundIndex, final, CurrentSpread));
            _roundIndex++;
            if (_roundsLeftInBurst == 0 && Ammo <= 0 && !InfiniteAmmo) BeginReload();
        }

        void BeginReload()
        {
            _roundsLeftInBurst = 0;
            IsReloading = true;
            _reloadTimer = Settings.ReloadSeconds;
            OnReloadStarted?.Invoke();
        }
    }
}
