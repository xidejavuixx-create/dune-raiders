using System;

namespace DuneRaiders.Combat
{
    /// <summary>Side-scroller camera follow: look-ahead in the facing direction, a vertical dead zone, and damping.</summary>
    public sealed class CameraFollow
    {
        public float LookAhead = 3f;
        public float LookAheadSpeed = 4f;
        public float HorizontalDamping = 6f;
        public float VerticalDeadZone = 1.5f;
        public float VerticalDamping = 3f;
        public float MinX = float.NegativeInfinity, MaxX = float.PositiveInfinity;

        public float X { get; private set; }
        public float Y { get; private set; }
        float _ahead;

        public void Snap(float x, float y) { X = Clamp(x); Y = y; _ahead = 0f; }

        public void Tick(float dt, float targetX, float targetY, int facing, bool grounded)
        {
            _ahead = Lerp(_ahead, facing * LookAhead, 1f - (float)Math.Exp(-LookAheadSpeed * dt));
            float desiredX = Clamp(targetX + _ahead);
            X = Lerp(X, desiredX, 1f - (float)Math.Exp(-HorizontalDamping * dt));

            float dy = targetY - Y;
            // Only follow vertically when outside the dead zone, or settle when grounded.
            if (Math.Abs(dy) > VerticalDeadZone || grounded)
            {
                float desiredY = Math.Abs(dy) > VerticalDeadZone ? targetY - Math.Sign(dy) * VerticalDeadZone : targetY;
                if (grounded) desiredY = targetY;
                Y = Lerp(Y, desiredY, 1f - (float)Math.Exp(-VerticalDamping * dt));
            }
        }

        float Clamp(float x) => Math.Max(MinX, Math.Min(MaxX, x));
        static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }

    /// <summary>Trauma-based screen shake (shake = trauma squared), used for hits and boss introductions.</summary>
    public sealed class ScreenShake
    {
        public float Trauma { get; private set; }
        public float DecayPerSecond = 1.6f;
        public float MaxOffset = 0.6f;
        public float MaxRollDegrees = 3f;

        public void Add(float amount) => Trauma = Math.Min(1f, Trauma + Math.Max(0f, amount));
        public void Tick(float dt) => Trauma = Math.Max(0f, Trauma - DecayPerSecond * dt);
        public float Intensity => Trauma * Trauma;

        /// <summary>Offsets from smooth noise inputs in -1..1 (pass Perlin samples from the engine).</summary>
        public (float x, float y, float roll) Offset(float nx, float ny, float nr)
            => (MaxOffset * Intensity * nx, MaxOffset * Intensity * ny, MaxRollDegrees * Intensity * nr);
    }
}
