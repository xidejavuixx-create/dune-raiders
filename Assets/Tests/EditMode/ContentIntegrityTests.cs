using System.Collections.Generic;
using System.IO;
using System.Linq;
using DuneRaiders.Data;
using DuneRaiders.Loot;
using Newtonsoft.Json;
using NUnit.Framework;

namespace DuneRaiders.Tests
{
    /// <summary>Loads the real Content/ JSON and checks every reference resolves, so a typo in content fails CI, not a raid.</summary>
    public class ContentIntegrityTests
    {
        static string ContentRoot()
        {
            var env = System.Environment.GetEnvironmentVariable("DUNE_CONTENT_ROOT"); // for CI runs outside Unity
            if (!string.IsNullOrEmpty(env)) return env;
            var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Content"))) dir = dir.Parent;
            Assert.IsNotNull(dir, "Content folder not found above " + Directory.GetCurrentDirectory());
            return Path.Combine(dir.FullName, "Content");
        }

        static IEnumerable<T> Many<T>(string sub) => Directory.GetFiles(Path.Combine(ContentRoot(), sub), "*.json")
            .SelectMany(f => JsonConvert.DeserializeObject<T[]>(File.ReadAllText(f)));
        static IEnumerable<T> One<T>(string sub) => Directory.GetFiles(Path.Combine(ContentRoot(), sub), "*.json")
            .Select(f => JsonConvert.DeserializeObject<T>(File.ReadAllText(f)));

        [Test]
        public void AllSevenHeroesHaveValidKits()
        {
            var abilities = Many<AbilityDefinition>("abilities").ToDictionary(a => a.id);
            var weapons = Many<WeaponDefinition>("weapons").ToDictionary(w => w.id);
            var heroes = One<HeroDefinition>("heroes").ToList();
            Assert.AreEqual(7, heroes.Count);
            foreach (var h in heroes)
            {
                Assert.AreEqual(3, h.skillTree.branches.Length, h.id);
                foreach (var a in h.abilityIds) Assert.IsTrue(abilities.ContainsKey(a), $"{h.id}: missing ability {a}");
                foreach (var w in h.startingWeaponIds) Assert.IsTrue(weapons.ContainsKey(w), $"{h.id}: missing weapon {w}");
                var nodes = h.skillTree.branches.SelectMany(b => b.nodes).ToDictionary(n => n.id);
                foreach (var n in nodes.Values)
                {
                    foreach (var r in n.prerequisiteIds.Concat(n.exclusiveWithIds)) Assert.IsTrue(nodes.ContainsKey(r), $"{n.id} -> {r}");
                    foreach (var x in n.exclusiveWithIds) CollectionAssert.Contains(nodes[x].exclusiveWithIds, n.id, $"{n.id} choice is not mutual");
                }
                Assert.AreEqual(1, abilities.Values.Count(a => h.abilityIds.Contains(a.id) && a.slot == AbilitySlot.Ultimate), $"{h.id} needs one Ultimate");
            }
        }

        [Test]
        public void AllWeaponPerksAndLootReferencesResolve()
        {
            var perks = Many<PerkDefinition>("perks").Select(p => p.id).ToHashSet();
            var weapons = Many<WeaponDefinition>("weapons").ToDictionary(w => w.id);
            var armor = Many<ArmorDefinition>("armor").ToDictionary(a => a.id);
            foreach (var w in weapons.Values)
            {
                foreach (var p in w.fixedPerkIds) Assert.IsTrue(perks.Contains(p), $"{w.id}: perk {p}");
                foreach (var c in w.perkColumns) foreach (var p in c.pool) Assert.IsTrue(perks.Contains(p.id), $"{w.id}/{c.columnId}: perk {p.id}");
            }
            foreach (var a in armor.Values) foreach (var p in a.perkPoolIds) Assert.IsTrue(perks.Contains(p), $"{a.id}: perk {p}");

            var tables = One<LootTable>("loot").ToDictionary(t => t.id);
            foreach (var t in tables.Values)
                foreach (var e in t.guaranteed.Concat(t.entries))
                {
                    var id = e.itemOrTableId;
                    bool ok = id.StartsWith("loot.") ? tables.ContainsKey(id)
                            : id.StartsWith("wpn.") || id.StartsWith("relic.") ? weapons.ContainsKey(id)
                            : id.StartsWith("arm.") ? armor.ContainsKey(id)
                            : id.StartsWith("currency.") || id.StartsWith("mat.");
                    Assert.IsTrue(ok, $"{t.id}: unresolved {id}");
                }
        }

        [Test]
        public void RaidBossTableGeneratesRealItems()
        {
            var weapons = Many<WeaponDefinition>("weapons").ToDictionary(w => w.id);
            var armor = Many<ArmorDefinition>("armor").ToDictionary(a => a.id);
            var tables = One<LootTable>("loot").ToDictionary(t => t.id);
            var svc = new LootService(
                new LootRoller(id => tables.TryGetValue(id, out var t) ? t : null),
                new ItemRoller(id => weapons.TryGetValue(id, out var w) ? w : null, id => armor.TryGetValue(id, out var a) ? a : null),
                id => weapons.TryGetValue(id, out var w) ? w.rarity : armor.TryGetValue(id, out var a) ? a.rarity : (Rarity?)null);
            var pity = new InMemoryPityStore();
            var rng = new LootRandom(2026);
            bool mythic = false;
            for (int clear = 1; clear <= 20; clear++)
            {
                var r = svc.Generate("loot.raid.saudi.sand_colossus", 1000, "boss.saudi.sand_colossus", rng, new[] { "firstClearWeekly" }, pity);
                Assert.That(r.HighestRarity, Is.GreaterThanOrEqualTo(Rarity.Legendary));
                Assert.That(r.Resources["currency.dinar"], Is.InRange(250, 400));
                mythic |= r.Items.Any(i => i.definitionId == "wpn.flintlock.desert_whisper");
            }
            Assert.IsTrue(mythic, "Desert Whisper must drop within 20 weekly first clears");
        }
    }
}
