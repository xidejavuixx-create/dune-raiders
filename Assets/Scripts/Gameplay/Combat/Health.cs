using System;
using System.Collections.Generic;
using UnityEngine;

namespace DuneRaiders.Gameplay
{
    public class Health : MonoBehaviour, IDamageable
    {
        [SerializeField] float maxHealth = 1000f;
        [SerializeField] float maxShield = 0f;
        [SerializeField] float shieldRegenDelay = 4f;
        [SerializeField] float shieldRegenPerSecond = 120f;

        public float Current { get; private set; }
        public float Shield { get; private set; }
        public float Max => maxHealth;
        public bool IsAlive => Current > 0f;

        public event Action<DamageInfo> Damaged;
        public event Action<DamageInfo> Died;

        readonly List<IDamageInterceptor> _interceptors = new();
        float _sinceHit;

        public void Configure(float health, float shield)
        {
            maxHealth = health;
            maxShield = shield;
            Current = maxHealth;
            Shield = maxShield;
        }

        void Awake()
        {
            Current = maxHealth;
            Shield = maxShield;
            GetComponents(_interceptors);
        }

        public void AddInterceptor(IDamageInterceptor i) { if (!_interceptors.Contains(i)) _interceptors.Add(i); }

        public void ApplyDamage(DamageInfo info)
        {
            if (!IsAlive || info.Amount <= 0f) return;
            for (int i = 0; i < _interceptors.Count; i++)
                if (_interceptors[i].Intercept(ref info)) return;

            _sinceHit = 0f;
            float remaining = info.Amount;
            float absorbed = Mathf.Min(Shield, remaining);
            Shield -= absorbed;
            remaining -= absorbed;
            Current = Mathf.Max(0f, Current - remaining);
            Damaged?.Invoke(info);
            if (Current <= 0f) Died?.Invoke(info);
        }

        public void Heal(float amount) { if (IsAlive) Current = Mathf.Min(maxHealth, Current + amount); }

        void Update()
        {
            _sinceHit += Time.deltaTime;
            if (_sinceHit >= shieldRegenDelay && Shield < maxShield)
                Shield = Mathf.Min(maxShield, Shield + shieldRegenPerSecond * Time.deltaTime);
        }
    }
}
