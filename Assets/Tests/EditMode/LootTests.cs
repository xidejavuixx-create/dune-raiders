using System.Collections.Generic;
using System.Linq;
using DuneRaiders.Data;
using DuneRaiders.Loot;
using NUnit.Framework;

namespace DuneRaiders.Tests
{
    public class LootTests
    {
        static Dictionary<string, LootTable> Tables() => new Dictionary<string, LootTable>
        {
            ["loot.boss"] = new LootTable
            {
                id = "loot.boss", rolls = 2,
                guaranteed = new[] { new LootEntry { itemOrTableId = "currency.dinar", minQty = 250, maxQty = 400 },
                                     new LootEntry { itemOrTableId = "loot.pool.legendary" } },
                entries = new[] {
                    new LootEntry { itemOrTableId = "mat.core", weight = 60, minQty = 1, maxQty = 3 },
                    new LootEntry { itemOrTableId = "wpn.rare", weight = 40 },
                    new LootEntry { itemOrTableId = "wpn.mythic", weight = 5, requiresTags = new[] { "firstClearWeekly" } } },
                pity = new PityRule { trackedItemId = "wpn.mythic", baseChance = 0.05f, incrementPerMiss = 0.02f, hardPityAt = 20 }
            },
            ["loot.pool.legendary"] = new LootTable { id = "loot.pool.legendary", rolls = 1, entries = new[] { new LootEntry { itemOrTableId = "wpn.legendary", weight = 1 } } },
            ["loot.loop"] = new LootTable { id = "loot.loop", rolls = 0, guaranteed = new[] { new LootEntry { itemOrTableId = "loot.loop" } } },
        };

        static LootRoller Roller() { var t = Tables(); return new LootRoller(id => t.TryGetValue(id, out var x) ? x : null); }
        static readonly string[] FirstClear = { "firstClearWeekly" };

        [Test]
        public void SameSeedGivesSameDrops()
        {
            var a = Roller().Roll("loot.boss", new LootRandom(42), FirstClear, new InMemoryPityStore());
            var b = Roller().Roll("loot.boss", new LootRandom(42), FirstClear, new InMemoryPityStore());
            CollectionAssert.AreEqual(a.Select(d => d.ToString()), b.Select(d => d.ToString()));
        }

        [Test]
        public void GuaranteedAndNestedEntriesAlwaysDrop()
        {
            for (ulong s = 1; s <= 200; s++)
            {
                var d = Roller().Roll("loot.boss", new LootRandom(s), null, null);
                var dinar = d.Single(x => x.Id == "currency.dinar");
                Assert.That(dinar.Quantity, Is.InRange(250, 400));
                Assert.IsTrue(d.Any(x => x.Id == "wpn.legendary"));
            }
        }

        [Test]
        public void WeightsAreRespected()
        {
            int rare = 0, core = 0;
            var roller = Roller();
            var rng = new LootRandom(7);
            for (int i = 0; i < 5000; i++)
                foreach (var d in roller.Roll("loot.boss", rng, null, null))
                { if (d.Id == "wpn.rare") rare += d.Quantity; if (d.Id == "mat.core") core++; }
            // 2 rolls x 5000 = 10000 draws; expected 40% rare
            Assert.That(rare / 10000.0, Is.InRange(0.37, 0.43));
        }

        [Test]
        public void ChaseItemNeverDropsFromWeightedRollsAndRespectsTags()
        {
            var roller = Roller();
            var pity = new InMemoryPityStore();
            for (ulong s = 1; s <= 300; s++)
                Assert.IsFalse(roller.Roll("loot.boss", new LootRandom(s), null, pity).Any(d => d.Id == "wpn.mythic"),
                    "without the weekly first-clear tag the Mythic cannot drop");
            Assert.AreEqual(0, pity.GetMisses("wpn.mythic"), "ineligible clears do not count toward pity");
        }

        [Test]
        public void HardPityGuaranteesMythicByTwentiethClear()
        {
            var roller = Roller();
            for (ulong seed = 1; seed <= 50; seed++)
            {
                var pity = new InMemoryPityStore();
                var rng = new LootRandom(seed);
                int clears = 0;
                bool got = false;
                while (!got && clears < 25)
                {
                    clears++;
                    got = roller.Roll("loot.boss", rng, FirstClear, pity).Any(d => d.Id == "wpn.mythic" && d.FromPity);
                }
                Assert.IsTrue(got);
                Assert.LessOrEqual(clears, 20);
                Assert.AreEqual(0, pity.GetMisses("wpn.mythic"), "counter resets on drop");
            }
        }

        [Test]
        public void SelfReferencingTableStopsAtMaxDepth()
        {
            Assert.DoesNotThrow(() => Roller().Roll("loot.loop", new LootRandom(1), null, null));
        }

        static WeaponDefinition Legendary() => new WeaponDefinition
        {
            id = "wpn.legendary", rarity = Rarity.Legendary, powerFloor = 600, powerCap = 1200,
            perkColumns = new[] {
                new PerkColumn { columnId = "barrel", pool = new[] { new WeightedId { id = "perk.a" }, new WeightedId { id = "perk.b" } } },
                new PerkColumn { columnId = "magazine", pool = new[] { new WeightedId { id = "perk.c" } } } }
        };

        static ArmorDefinition Helmet(Rarity r) => new ArmorDefinition
        {
            id = "arm.helm", rarity = r, statRolls = new[] { new StatRollRange { stat = StatId.Precision, min = 0, max = 100 } },
            perkPoolIds = new[] { "perk.armor.x" }
        };

        [Test]
        public void WeaponRollGetsPerksFromItsColumnsAndClampedPower()
        {
            var w = Legendary();
            var roller = new ItemRoller(id => id == w.id ? w : null, _ => null, () => 1000);
            var item = roller.Roll(w.id, 50, new LootRandom(3), "boss.test");
            Assert.AreEqual(600, item.power, "below floor clamps up");
            Assert.Contains(item.selectedPerks["barrel"], new[] { "perk.a", "perk.b" });
            Assert.AreEqual("perk.c", item.selectedPerks["magazine"]);
            Assert.AreEqual(1000, item.acquiredUnix);
            Assert.IsTrue(System.Guid.TryParse(item.instanceId, out _));
        }

        [Test]
        public void ArmorStatsFallInsideRarityBand()
        {
            foreach (Rarity r in new[] { Rarity.Common, Rarity.Rare, Rarity.Mythic })
            {
                var h = Helmet(r);
                var roller = new ItemRoller(_ => null, id => h, () => 0);
                var (lo, hi) = ItemRoller.StatRange(r);
                for (ulong s = 1; s <= 200; s++)
                {
                    int v = roller.Roll(h.id, 500, new LootRandom(s), "x").statRolls["Precision"];
                    Assert.That(v, Is.InRange((int)System.Math.Floor(lo * 100), (int)System.Math.Ceiling(hi * 100)), r.ToString());
                }
            }
        }

        [Test]
        public void ServiceSplitsGearFromResourcesAndReportsRarity()
        {
            var t = Tables();
            var weapons = new Dictionary<string, WeaponDefinition>
            {
                ["wpn.legendary"] = Legendary(),
                ["wpn.rare"] = new WeaponDefinition { id = "wpn.rare", rarity = Rarity.Rare, powerFloor = 1, powerCap = 1000 },
                ["wpn.mythic"] = new WeaponDefinition { id = "wpn.mythic", rarity = Rarity.Mythic, powerFloor = 900, powerCap = 1200, fixedPerkIds = new[] { "perk.sig" } },
            };
            var roller = new LootRoller(id => t.TryGetValue(id, out var x) ? x : null);
            var items = new ItemRoller(id => weapons.TryGetValue(id, out var w) ? w : null, _ => null);
            var svc = new LootService(roller, items, id => weapons.TryGetValue(id, out var w) ? w.rarity : (Rarity?)null);
            var res = svc.Generate("loot.boss", 950, "boss.test", new LootRandom(11), null, null);
            Assert.That(res.Resources["currency.dinar"], Is.InRange(250, 400));
            Assert.IsTrue(res.Items.Any(i => i.definitionId == "wpn.legendary"));
            Assert.That(res.HighestRarity, Is.GreaterThanOrEqualTo(Rarity.Legendary));
        }
    }
}
