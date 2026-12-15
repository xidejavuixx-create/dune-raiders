using UnityEngine;

namespace DuneRaiders.Gameplay
{
    /// <summary>Prototype elite: fires a projectile at the player on an interval, or swings if close. Used to test parry and roll.</summary>
    [RequireComponent(typeof(Health))]
    public class EnemyShooter : MonoBehaviour
    {
        public Projectile projectilePrefab;
        public Transform muzzle;
        public float fireInterval = 2f;
        public float meleeRange = 1.6f;
        public float meleeDamage = 90f;
        public float aggroRange = 18f;
        public string lootTableId = "loot.elite.saudi.outpost";

        Transform _player;
        Staggerable _stagger;
        Health _health;
        float _timer;

        void Awake()
        {
            _stagger = GetComponent<Staggerable>();
            _health = GetComponent<Health>();
            _health.Died += _ => OnDied();
        }

        void Start()
        {
            var hero = FindFirstObjectByType<HeroMotor2D>();
            if (hero != null) _player = hero.transform;
        }

        void Update()
        {
            if (_player == null || !_health.IsAlive) return;
            if (_stagger != null && _stagger.IsStaggered) return;
            Vector2 to = _player.position - transform.position;
            if (to.magnitude > aggroRange) return;
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = fireInterval;

            if (to.magnitude <= meleeRange && _player.TryGetComponent(out Health h))
                h.ApplyDamage(new DamageInfo { Amount = meleeDamage, Kind = DamageKind.Melee, Point = _player.position, Source = gameObject });
            else if (projectilePrefab != null)
            {
                var p = Instantiate(projectilePrefab, muzzle ? muzzle.position : transform.position, Quaternion.identity);
                p.Launch(to, gameObject);
            }
        }

        void OnDied()
        {
            // Offline prototype rolls locally. Networked build: the instance server calls the Nakama "grant_loot" RPC instead.
            if (LootDirector.Instance != null) LootDirector.Instance.DropFor(lootTableId, name, transform.position);
            else Debug.Log($"{name} defeated. Loot table: {lootTableId}");
            Destroy(gameObject, 0.5f);
        }
    }
}
