using System;
using System.Collections.Generic;
using DuneRaiders.Combat;
using DuneRaiders.Data;
using UnityEngine;

namespace DuneRaiders.Gameplay
{
    /// <summary>
    /// Saudi Hunter melee. Pressing melee performs a two-hit slash and opens a parry window.
    /// An incoming melee or projectile hit inside the window is negated and answered with a staggering draw-cut.
    /// </summary>
    [RequireComponent(typeof(HeroInput))]
    public class ScimitarRiposte : MonoBehaviour, IDamageInterceptor
    {
        public float slashDamage = 55f;
        public int slashHits = 2;
        public float slashInterval = 0.12f;
        public float reach = 2.2f;
        public float counterDamage = 220f;
        public float staggerSeconds = 1.5f;
        public float parryWindowSeconds = 0.25f;
        public float parryCooldown = 6f;
        public float slashCooldown = 0.45f;
        public LayerMask enemyMask;

        public ParryWindow Parry { get; private set; }
        public event Action Parried;
        public event Action<int> Slashed; // hit index

        HeroInput _in;
        HeroMotor2D _motor;
        Cooldown _slashCd;
        float _nextHitAt = -1f;
        int _hitsLeft;
        readonly List<Collider2D> _buffer = new();
        readonly HashSet<IDamageable> _struck = new();

        void Awake()
        {
            _in = GetComponent<HeroInput>();
            _motor = GetComponent<HeroMotor2D>();
            Parry = new ParryWindow(parryWindowSeconds, parryCooldown);
            _slashCd = new Cooldown(slashCooldown);
            GetComponent<Health>()?.AddInterceptor(this);
        }

        public void Configure(AbilityDefinition ab)
        {
            slashDamage = ab.baseDamage;
            reach = ab.range;
            parryCooldown = ab.cooldownSeconds;
            var p = ab.parameters;
            if (p != null)
            {
                if (p.TryGetValue("hits", out var h)) slashHits = (int)h;
                if (p.TryGetValue("parryWindowSeconds", out var w)) parryWindowSeconds = w;
                if (p.TryGetValue("counterDamage", out var c)) counterDamage = c;
                if (p.TryGetValue("staggerSeconds", out var s)) staggerSeconds = s;
            }
            Parry = new ParryWindow(parryWindowSeconds, parryCooldown);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Parry.Tick(dt);
            _slashCd.Tick(dt);

            if (_in.MeleePressed && _slashCd.TryConsume())
            {
                Parry.Open();
                _hitsLeft = slashHits;
                _nextHitAt = Time.time;
                _struck.Clear();
            }

            if (_hitsLeft > 0 && Time.time >= _nextHitAt)
            {
                int index = slashHits - _hitsLeft;
                Strike(slashDamage, false);
                Slashed?.Invoke(index);
                _hitsLeft--;
                _nextHitAt = Time.time + slashInterval;
                _struck.Clear();
            }
        }

        public bool Intercept(ref DamageInfo info)
        {
            if (info.Kind != DamageKind.Melee && info.Kind != DamageKind.Projectile) return false;
            if (!Parry.TryParry()) return false;
            _hitsLeft = 0;
            Strike(counterDamage, true);
            if (info.Kind == DamageKind.Projectile && info.Source != null && info.Source.TryGetComponent(out Projectile proj))
                proj.Deflect(gameObject);
            Parried?.Invoke();
            return true;
        }

        void Strike(float damage, bool stagger)
        {
            int facing = _motor != null ? _motor.Facing : 1;
            Vector2 center = (Vector2)transform.position + new Vector2(facing * reach * 0.5f, 0.6f);
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = enemyMask, useTriggers = true };
            _buffer.Clear();
            Physics2D.OverlapCircle(center, reach * 0.6f, filter, _buffer);
            foreach (var col in _buffer)
            {
                if (!HitResolver.TryResolve(col, out var target, out _)) continue;
                if (!_struck.Add(target)) continue; // one hit per target per strike
                bool marked = Marked.Query(target as Component, out float bonus);
                float dmg = damage * (marked ? 1f + bonus : 1f);
                target.ApplyDamage(new DamageInfo { Amount = dmg, Element = Element.Physical, Kind = DamageKind.Melee, Point = col.transform.position, Source = gameObject });
                if (stagger && target is Component c && c.TryGetComponent(out Staggerable s)) s.Stagger(staggerSeconds);
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position + new Vector3(reach * 0.5f, 0.6f), reach * 0.6f);
        }
    }
}
