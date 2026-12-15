using System;
using DuneRaiders.Data;
using UnityEngine;

namespace DuneRaiders.Gameplay
{
    /// <summary>
    /// A physical Relic Cache. Bursts out of the enemy, settles, shows a rarity beam, and is collected on touch
    /// or fetched by a companion (Fal...con's Fetch passive calls <see cref="Collect"/>).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class LootCache : MonoBehaviour
    {
        public SpriteRenderer body;
        [Tooltip("Vertical beam shown for Rare and above")] public SpriteRenderer beam;
        public ParticleSystem burstFx;
        public AudioSource audioSource;
        [Tooltip("Pickup sound per rarity: Common..Mythic")] public AudioClip[] rarityStings = new AudioClip[5];
        public float pickupDelay = 0.5f;
        public float magnetRadius = 1.2f;
        public float magnetSpeed = 14f;

        public Rarity Rarity { get; private set; }
        public string Label { get; private set; }
        Action _onCollect;
        Rigidbody2D _rb;
        float _age;
        Transform _hero;
        bool _collected;

        void Awake() => _rb = GetComponent<Rigidbody2D>();

        public void Launch(Vector2 velocity, Rarity rarity, Color color, Action onCollect, string label, bool small)
        {
            Rarity = rarity; Label = label; _onCollect = onCollect;
            _rb.linearVelocity = velocity;
            if (body != null) { body.color = color; if (small) body.transform.localScale *= 0.6f; }
            if (beam != null) { beam.enabled = rarity >= Rarity.Rare; beam.color = new Color(color.r, color.g, color.b, 0.45f); }
            if (burstFx != null) { var m = burstFx.main; m.startColor = color; burstFx.Play(); }
            var hero = FindFirstObjectByType<HeroMotor2D>();
            if (hero != null) _hero = hero.transform;
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (body != null) body.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 3f + transform.position.x) * 12f);
            if (_hero == null || _age < pickupDelay) return;
            Vector2 to = _hero.position + Vector3.up - transform.position;
            if (to.magnitude < magnetRadius)
            {
                _rb.simulated = false;
                transform.position += (Vector3)(to.normalized * magnetSpeed * Time.deltaTime);
                if (to.magnitude < 0.3f) Collect();
            }
        }

        public void Collect()
        {
            if (_collected || _age < pickupDelay) return;
            _collected = true;
            _onCollect?.Invoke();
            var clip = rarityStings != null && rarityStings.Length >= (int)Rarity ? rarityStings[(int)Rarity - 1] : null;
            if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position);
            Destroy(gameObject);
        }
    }
}
