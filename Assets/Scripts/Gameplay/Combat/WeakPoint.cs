using UnityEngine;

namespace DuneRaiders.Gameplay
{
    /// <summary>Put on a child collider (e.g. a Spine BoneFollower) to mark a precision hit zone.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class WeakPoint : MonoBehaviour
    {
        [SerializeField] bool hiddenUntilRevealed;
        public bool Revealed { get; set; }
        public bool Active => !hiddenUntilRevealed || Revealed;
        public IDamageable Owner { get; private set; }

        void Awake() => Owner = GetComponentInParent<IDamageable>();
    }

    public static class HitResolver
    {
        /// <summary>Resolves a collider to its damageable owner and whether it was a precision hit.</summary>
        public static bool TryResolve(Collider2D col, out IDamageable target, out bool precision)
        {
            precision = false;
            target = null;
            if (col == null) return false;
            if (col.TryGetComponent(out WeakPoint wp) && wp.Active && wp.Owner != null)
            {
                target = wp.Owner;
                precision = true;
                return true;
            }
            target = col.GetComponentInParent<IDamageable>();
            return target != null;
        }
    }
}
