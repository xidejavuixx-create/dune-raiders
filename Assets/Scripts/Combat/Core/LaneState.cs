using System;

namespace DuneRaiders.Combat
{
    /// <summary>
    /// 2.5D depth lanes. The gameplay plane is 2D, but heroes can hop between a few depth lanes
    /// (e.g. foreground street and background rooftops). Hopping is only allowed while grounded.
    /// </summary>
    public sealed class LaneState
    {
        public int LaneCount { get; }
        public int Current { get; private set; }
        public int Target { get; private set; }
        public float HopSeconds { get; set; }
        public float Progress { get; private set; } = 1f; // 0..1 while hopping
        public bool IsHopping => Current != Target;

        public LaneState(int laneCount, int startLane, float hopSeconds = 0.25f)
        {
            if (laneCount < 1) throw new ArgumentOutOfRangeException(nameof(laneCount));
            LaneCount = laneCount;
            Current = Target = Math.Clamp(startLane, 0, laneCount - 1);
            HopSeconds = hopSeconds;
        }

        /// <param name="direction">+1 = deeper (background), -1 = nearer (foreground).</param>
        public bool TryHop(int direction, bool grounded, Func<int, bool> laneIsOpen = null)
        {
            if (IsHopping || !grounded || direction == 0) return false;
            int next = Current + Math.Sign(direction);
            if (next < 0 || next >= LaneCount) return false;
            if (laneIsOpen != null && !laneIsOpen(next)) return false;
            Target = next;
            Progress = 0f;
            return true;
        }

        public void Tick(float dt)
        {
            if (!IsHopping) return;
            Progress = HopSeconds <= 0f ? 1f : Math.Min(1f, Progress + dt / HopSeconds);
            if (Progress >= 1f) Current = Target;
        }

        /// <summary>Interpolated lane position (e.g. 0.5 = halfway between lane 0 and 1), eased.</summary>
        public float VisualLane
        {
            get
            {
                if (!IsHopping) return Current;
                float t = Progress * Progress * (3f - 2f * Progress); // smoothstep
                return Current + (Target - Current) * t;
            }
        }

        /// <summary>Height arc (0..1..0) for the hop animation.</summary>
        public float HopArc => IsHopping ? (float)Math.Sin(Progress * Math.PI) : 0f;
    }
}
