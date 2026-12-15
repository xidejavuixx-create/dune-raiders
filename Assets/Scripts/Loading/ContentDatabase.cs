using System.Collections.Generic;
using System.IO;
using DuneRaiders.Data;
using Newtonsoft.Json;
using UnityEngine;

namespace DuneRaiders.Loading
{
    /// <summary>
    /// Loads designer-authored JSON from the repository's Content folder (copied to StreamingAssets/Content at build time).
    /// The same JSON is read by the Nakama server module for authoritative loot rolls.
    /// </summary>
    public class ContentDatabase
    {
        public readonly Dictionary<string, HeroDefinition> Heroes = new();
        public readonly Dictionary<string, AbilityDefinition> Abilities = new();
        public readonly Dictionary<string, WeaponDefinition> Weapons = new();
        public readonly Dictionary<string, PerkDefinition> Perks = new();
        public readonly Dictionary<string, ArmorDefinition> Armor = new();
        public readonly Dictionary<string, LootTable> LootTables = new();

        public Rarity? RarityOf(string id)
        {
            if (Weapons.TryGetValue(id, out var w)) return w.rarity;
            if (Armor.TryGetValue(id, out var a)) return a.rarity;
            return null;
        }

        public static ContentDatabase LoadFrom(string root)
        {
            var db = new ContentDatabase();
            Load(Path.Combine(root, "heroes"), db.Heroes, h => h.id);
            LoadArrays(Path.Combine(root, "abilities"), db.Abilities, a => a.id);
            LoadArrays(Path.Combine(root, "weapons"), db.Weapons, w => w.id);
            LoadArrays(Path.Combine(root, "perks"), db.Perks, p => p.id);
            LoadArrays(Path.Combine(root, "armor"), db.Armor, a => a.id);
            Load(Path.Combine(root, "loot"), db.LootTables, l => l.id);
            Debug.Log($"Content loaded: {db.Heroes.Count} heroes, {db.Abilities.Count} abilities, {db.Weapons.Count} weapons, {db.Perks.Count} perks, {db.Armor.Count} armor, {db.LootTables.Count} loot tables");
            return db;
        }

        static void Load<T>(string dir, Dictionary<string, T> into, System.Func<T, string> key)
        {
            if (!Directory.Exists(dir)) return;
            foreach (var file in Directory.GetFiles(dir, "*.json"))
            {
                var item = JsonConvert.DeserializeObject<T>(File.ReadAllText(file));
                into[key(item)] = item;
            }
        }

        static void LoadArrays<T>(string dir, Dictionary<string, T> into, System.Func<T, string> key)
        {
            if (!Directory.Exists(dir)) return;
            foreach (var file in Directory.GetFiles(dir, "*.json"))
                foreach (var item in JsonConvert.DeserializeObject<T[]>(File.ReadAllText(file)))
                    into[key(item)] = item;
        }
    }
}
