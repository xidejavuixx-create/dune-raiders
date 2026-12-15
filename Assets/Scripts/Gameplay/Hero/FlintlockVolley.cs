using System;
using DuneRaiders.Combat;
using DuneRaiders.Data;
using UnityEngine;

namespace DuneRaiders.Gameplay
{
    /// <summary>Saudi Hunter primary: 3-round burst hitscan rifle with weak-point final-round bonus.</summary>
    [RequireComponent(typeof(HeroInput))]
    public class FlintlockVolley : MonoBehaviour
    {
        public Transform muzzle;
        public LayerMask hitMask;
        public float range = 28f;
        public float damagePerRound = 42f;
        public float precisionMultiplier = 1.6f;
        public float finalRoundWeakPointBonus = 0.25f;
        public float damageMultiplier = 1f;
        public BurstFireSettings settings = new BurstFireSettings();
        [Tooltip("Optional tracer for prototyping")]
        public LineRenderer tracerPrefab;

        public BurstFireController Gun { get; private set; }

        /// <summary>Fired when the final round of a full burst lands on a weak point (refunds companion cooldown).</summary>
        public event Action<IDamageable> FinalRoundWeakPointHit;
        public event Action<ShotEvent> Fired;

        HeroInput _in;
        HeroMotor2D _motor;

        void Awake()
        {
            _in = GetComponent<HeroInput>();
            _motor = GetComponent<HeroMotor2D>();
            Build();
        }

        public void Configure(AbilityDefinition ab)
        {
            damagePerRound = ab.baseDamage;
            range = ab.range;
            if (ab.parameters != null)
            {
                if (ab.parameters.TryGetValue("burstCount", out var bc)) settings.BurstCount = (int)bc;
                if (ab.parameters.TryGetValue("burstIntervalSeconds", out var bi)) settings.BurstIntervalSeconds = bi;
                if (ab.parameters.TryGetValue("precisionMultiplier", out var pm)) precisionMultiplier = pm;
                if (ab.parameters.TryGetValue("finalRoundWeakPointBonus", out var fb)) finalRoundWeakPointBonus = fb;
            }
            Build();
        }

        public void ApplyWeapon(WeaponDefinition w)
        {
            settings.Magazine = w.baseStats.magazine;
            settings.ReloadSeconds = w.baseStats.reloadSeconds;
            settings.BurstCount = Mathf.Max(1, w.baseStats.burstCount);
            damagePerRound = w.baseStats.damage;
            range = w.baseStats.range;
            precisionMultiplier = w.baseStats.critMultiplier;
            Build();
        }

        void Build()
        {
            if (Gun != null) Gun.OnShot -= HandleShot;
            Gun = new BurstFireController(settings);
            Gun.OnShot += HandleShot;
        }

        void Update()
        {
            if (_motor != null && _motor.Roll.IsRolling) { Gun.Tick(Time.deltaTime, false); return; }
            if (_in.ReloadPressed) Gun.RequestReload();
            Gun.Tick(Time.deltaTime, _in.FireHeld);
        }

        void HandleShot(ShotEvent shot)
        {
            Vector2 origin = muzzle != null ? (Vector2)muzzle.position : (Vector2)transform.position;
            float angle = UnityEngine.Random.Range(-shot.Spread, shot.Spread);
            Vector2 dir = Quaternion.Euler(0, 0, angle) * _in.AimDirection;

            var hit = Physics2D.Raycast(origin, dir, range, hitMask);
            Vector2 end = hit.collider ? hit.point : origin + dir * range;
            Fired?.Invoke(shot);
            DrawTracer(origin, end);

            if (!HitResolver.TryResolve(hit.collider, out var target, out bool precision)) return;
            bool marked = Marked.Query(target as Component, out float markBonus);
            float dmg = DamageCalculator.Compute(new HitContext
            {
                BaseDamage = damagePerRound,
                IsPrecision = precision,
                PrecisionMultiplier = precisionMultiplier,
                IsFinalRound = shot.IsFinalRound,
                FinalRoundWeakPointBonus = finalRoundWeakPointBonus,
                TargetMarked = marked,
                MarkedDamageTakenBonus = markBonus,
                FlatMultiplier = damageMultiplier
            });
            target.ApplyDamage(new DamageInfo { Amount = dmg, Element = Element.Physical, Kind = DamageKind.Ranged, IsPrecision = precision, Point = hit.point, Source = gameObject });
            if (precision && shot.IsFinalRound) FinalRoundWeakPointHit?.Invoke(target);
        }

        void DrawTracer(Vector2 a, Vector2 b)
        {
            if (tracerPrefab == null) return;
            var lr = Instantiate(tracerPrefab);
            lr.positionCount = 2;
            lr.SetPosition(0, a);
            lr.SetPosition(1, b);
            Destroy(lr.gameObject, 0.05f);
        }
    }
}
