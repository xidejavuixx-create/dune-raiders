using System.IO;
using DuneRaiders.Loading;
using UnityEngine;

namespace DuneRaiders.Gameplay
{
    /// <summary>Applies the Saudi Hunter's JSON content (Content/) to the hero's components at startup.</summary>
    public class SaudiHunterLoadout : MonoBehaviour
    {
        public string heroId = "hero.saudi_hunter";
        public string primaryWeaponId = "wpn.flintlock.rusty";

        void Awake()
        {
            string root = Path.Combine(Application.dataPath, "..", "Content");
            if (!Directory.Exists(root)) root = Path.Combine(Application.streamingAssetsPath, "Content");
            if (!Directory.Exists(root)) { Debug.LogWarning("Content folder not found; using inspector values."); return; }

            var db = ContentDatabase.LoadFrom(root);
            if (!db.Heroes.TryGetValue(heroId, out var hero)) { Debug.LogError($"Unknown hero {heroId}"); return; }

            if (TryGetComponent(out Health health)) health.Configure(hero.baseStats.maxHealth, hero.baseStats.maxShield);

            if (TryGetComponent(out HeroMotor2D motor) && db.Abilities.TryGetValue("ab.saudi.dune_roll", out var roll))
            {
                float iframes = roll.parameters != null && roll.parameters.TryGetValue("iframeSeconds", out var i) ? i : 0.3f;
                float glide = roll.parameters != null && roll.parameters.TryGetValue("glideSeconds", out var g) ? g : 1.2f;
                motor.Configure(hero.baseStats.moveSpeed, roll.cooldownSeconds, iframes, glide);
            }

            if (TryGetComponent(out FlintlockVolley gun))
            {
                if (db.Weapons.TryGetValue(primaryWeaponId, out var w)) gun.ApplyWeapon(w);
                if (db.Abilities.TryGetValue("ab.saudi.flintlock_volley", out var volley)) gun.Configure(volley);
            }

            if (TryGetComponent(out ScimitarRiposte sword) && db.Abilities.TryGetValue("ab.saudi.scimitar_riposte", out var sr))
                sword.Configure(sr);
        }
    }
}
