using DuneRaiders.Data;
using UnityEngine;

namespace DuneRaiders.Gameplay
{
    public enum DamageKind { Ranged, Melee, Projectile, Area }

    public struct DamageInfo
    {
        public float Amount;
        public Element Element;
        public DamageKind Kind;
        public bool IsPrecision;
        public Vector2 Point;
        public GameObject Source;
    }

    public interface IDamageable
    {
        void ApplyDamage(DamageInfo info);
        bool IsAlive { get; }
    }

    /// <summary>Lets a component negate or alter incoming damage (parry, roll i-frames, shields).</summary>
    public interface IDamageInterceptor
    {
        /// <returns>true to cancel the hit entirely.</returns>
        bool Intercept(ref DamageInfo info);
    }
}
