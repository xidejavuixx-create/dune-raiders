using DuneRaiders.Data;
using UnityEngine;

namespace DuneRaiders.Gameplay
{
    /// <summary>Simple enemy projectile. Can be deflected back by a parry.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class Projectile : MonoBehaviour
    {
        public float damage = 80f;
        public float speed = 9f;
        public float lifetime = 4f;
        public GameObject owner;
        bool _deflected;
        Rigidbody2D _rb;

        void Awake() { _rb = GetComponent<Rigidbody2D>(); _rb.gravityScale = 0f; }
        public void Launch(Vector2 dir, GameObject from) { owner = from; _rb.linearVelocity = dir.normalized * speed; Destroy(gameObject, lifetime); }

        public void Deflect(GameObject by)
        {
            _deflected = true;
            owner = by;
            _rb.linearVelocity = -_rb.linearVelocity * 1.5f;
            damage *= 2f;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (owner != null && other.transform.IsChildOf(owner.transform)) return;
            if (!HitResolver.TryResolve(other, out var target, out bool precision)) return;
            if (!_deflected && (target as Component)?.GetComponent<EnemyShooter>() != null) return; // no friendly fire
            target.ApplyDamage(new DamageInfo { Amount = damage, Element = Element.Physical, Kind = DamageKind.Projectile, IsPrecision = precision, Point = transform.position, Source = gameObject });
            Destroy(gameObject);
        }
    }
}
