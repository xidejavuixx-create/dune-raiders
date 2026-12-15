using System;
using System.Collections.Generic;
using DuneRaiders.Data;

namespace DuneRaiders.Loot
{
    /// <summary>Turns a dropped item id into a rolled, player-owned ItemInstance (power, perks, stats).</summary>
    public sealed class ItemRoller
    {
        /// <summary>Stat roll range by rarity as a fraction of the stat's max (design doc, rarity rules table).</summary>
        public static (float min, float max) StatRange(Rarity r) => r switch
        {
            Rarity.Common => (0.40f, 0.55f),
            Rarity.Uncommon => (0.50f, 0.65f),
            Rarity.Rare => (0.60f, 0.75f),
            Rarity.Legendary => (0.70f, 0.90f),
            _ => (0.80f, 1.00f),
        };

        /// <summary>Perk columns that roll for each rarity.</summary>
        public static int PerkColumns(Rarity r) => r switch
        {
            Rarity.Common => 1,
            Rarity.Uncommon => 2,
            Rarity.Rare => 3,
            _ => 4,
        };

        readonly Func<string, WeaponDefinition> _weapons;
        readonly Func<string, ArmorDefinition> _armor;
        readonly Func<long> _clock;

        public ItemRoller(Func<string, WeaponDefinition> weapons, Func<string, ArmorDefinition> armor, Func<long> unixClock = null)
        {
            _weapons = weapons;
            _armor = armor;
            _clock = unixClock ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }

        /// <summary>True if the id names gear that needs rolling; currencies and materials do not.</summary>
        public bool IsGear(string id) => _weapons?.Invoke(id) != null || _armor?.Invoke(id) != null;

        /// <param name="activityPower">Recommended power of the activity; drops land near it, within the item's floor and cap.</param>
        public ItemInstance Roll(string definitionId, int activityPower, LootRandom rng, string sourceId)
        {
            var inst = new ItemInstance
            {
                instanceId = NewId(rng),
                definitionId = definitionId,
                acquiredUnix = _clock(),
                sourceId = sourceId,
            };

            var w = _weapons?.Invoke(definitionId);
            if (w != null)
            {
                inst.power = RollPower(activityPower, w.powerFloor, w.powerCap, rng);
                if (w.rarity == Rarity.Mythic && w.fixedPerkIds != null)
                {
                    for (int i = 0; i < w.fixedPerkIds.Length; i++) inst.selectedPerks["signature" + i] = w.fixedPerkIds[i];
                }
                int cols = Math.Min(PerkColumns(w.rarity), w.perkColumns?.Length ?? 0);
                for (int c = 0; c < cols; c++)
                {
                    var col = w.perkColumns[c];
                    var perk = PickWeighted(col.pool, rng);
                    if (perk != null) inst.selectedPerks[col.columnId] = perk;
                }
                return inst;
            }

            var a = _armor?.Invoke(definitionId) ?? throw new KeyNotFoundException($"'{definitionId}' is not a weapon or armor definition");
            inst.power = RollPower(activityPower, 1, int.MaxValue, rng);
            var (lo, hi) = StatRange(a.rarity);
            foreach (var s in a.statRolls ?? Array.Empty<StatRollRange>())
            {
                // Roll inside the item's own min..max, then bias by rarity band.
                float t = lo + (float)rng.NextDouble() * (hi - lo);
                int value = (int)Math.Round(s.min + (s.max - s.min) * t);
                inst.statRolls[s.stat.ToString()] = value;
            }
            if (a.perkPoolIds != null && a.perkPoolIds.Length > 0)
                inst.selectedPerks["armor"] = a.perkPoolIds[rng.Range(0, a.perkPoolIds.Length - 1)];
            return inst;
        }

        static int RollPower(int activityPower, int floor, int cap, LootRandom rng)
        {
            int p = activityPower + rng.Range(-5, 5);
            return Math.Max(floor, Math.Min(cap, p));
        }

        static string PickWeighted(WeightedId[] pool, LootRandom rng)
        {
            if (pool == null || pool.Length == 0) return null;
            double total = 0;
            foreach (var p in pool) total += Math.Max(0f, p.weight);
            if (total <= 0) return pool[0].id;
            double r = rng.NextDouble() * total;
            foreach (var p in pool) { r -= Math.Max(0f, p.weight); if (r < 0) return p.id; }
            return pool[pool.Length - 1].id;
        }

        static string NewId(LootRandom rng)
        {
            var b = new byte[16];
            ulong a = rng.NextULong(), c = rng.NextULong();
            for (int i = 0; i < 8; i++) { b[i] = (byte)(a >> (8 * i)); b[8 + i] = (byte)(c >> (8 * i)); }
            b[6] = (byte)((b[6] & 0x0F) | 0x40); b[8] = (byte)((b[8] & 0x3F) | 0x80); // RFC 4122 v4 layout
            return new Guid(b).ToString();
        }
    }
}
