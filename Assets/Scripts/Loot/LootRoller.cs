using System;
using System.Collections.Generic;
using System.Linq;
using DuneRaiders.Data;

namespace DuneRaiders.Loot
{
    public readonly struct LootDrop
    {
        public readonly string Id;
        public readonly int Quantity;
        public readonly bool FromPity;
        public LootDrop(string id, int quantity, bool fromPity = false) { Id = id; Quantity = quantity; FromPity = fromPity; }
        public override string ToString() => $"{Id} x{Quantity}{(FromPity ? " (pity)" : "")}";
    }

    /// <summary>Per-player pity counters (persisted by the backend).</summary>
    public interface IPityStore
    {
        int GetMisses(string trackedItemId);
        void SetMisses(string trackedItemId, int misses);
    }

    public sealed class InMemoryPityStore : IPityStore
    {
        readonly Dictionary<string, int> _m = new Dictionary<string, int>();
        public int GetMisses(string id) => _m.TryGetValue(id, out var v) ? v : 0;
        public void SetMisses(string id, int misses) => _m[id] = misses;
    }

    /// <summary>
    /// Rolls loot tables: guaranteed entries, independent weighted draws (one per roll),
    /// tag-gated entries, nested tables (ids starting with "loot."), and a separate pity roll for a chase item.
    /// Mirrors server/nakama/src/loot.ts.
    /// </summary>
    public sealed class LootRoller
    {
        public const int MaxDepth = 4;
        readonly Func<string, LootTable> _tables;

        public LootRoller(Func<string, LootTable> tableLookup) => _tables = tableLookup ?? throw new ArgumentNullException(nameof(tableLookup));

        public List<LootDrop> Roll(string tableId, LootRandom rng, ICollection<string> tags, IPityStore pity = null)
        {
            var drops = new List<LootDrop>();
            var table = _tables(tableId) ?? throw new KeyNotFoundException($"Unknown loot table '{tableId}'");
            RollTable(table, rng, tags, drops, 0);
            if (table.pity != null && pity != null) RollPity(table, rng, tags, pity, drops);
            return Merge(drops);
        }

        void RollTable(LootTable t, LootRandom rng, ICollection<string> tags, List<LootDrop> drops, int depth)
        {
            foreach (var e in t.guaranteed ?? Array.Empty<LootEntry>())
                if (Eligible(e, tags)) Resolve(e, rng, tags, drops, depth);

            string chase = t.pity?.trackedItemId;
            var pool = (t.entries ?? Array.Empty<LootEntry>())
                .Where(e => Eligible(e, tags) && e.itemOrTableId != chase && e.weight > 0f)
                .ToList();
            for (int i = 0; i < t.rolls; i++)
            {
                var e = Pick(pool, rng);
                if (e != null) Resolve(e, rng, tags, drops, depth);
            }
        }

        void Resolve(LootEntry e, LootRandom rng, ICollection<string> tags, List<LootDrop> drops, int depth)
        {
            int qty = rng.Range(Math.Max(0, e.minQty), Math.Max(e.minQty, e.maxQty));
            if (qty <= 0) return;
            if (e.itemOrTableId.StartsWith("loot.", StringComparison.Ordinal))
            {
                if (depth + 1 > MaxDepth) return;
                var nested = _tables(e.itemOrTableId);
                if (nested == null) return;
                for (int i = 0; i < qty; i++) RollTable(nested, rng, tags, drops, depth + 1);
            }
            else drops.Add(new LootDrop(e.itemOrTableId, qty));
        }

        static void RollPity(LootTable t, LootRandom rng, ICollection<string> tags, IPityStore store, List<LootDrop> drops)
        {
            var p = t.pity;
            var chaseEntry = (t.entries ?? Array.Empty<LootEntry>()).FirstOrDefault(e => e.itemOrTableId == p.trackedItemId);
            if (chaseEntry != null && !Eligible(chaseEntry, tags)) return; // e.g. weekly first-clear only
            int misses = store.GetMisses(p.trackedItemId);
            double chance = p.baseChance + misses * p.incrementPerMiss;
            bool hit = (p.hardPityAt > 0 && misses + 1 >= p.hardPityAt) || rng.NextDouble() < chance;
            if (hit) drops.Add(new LootDrop(p.trackedItemId, 1, fromPity: true));
            store.SetMisses(p.trackedItemId, hit ? 0 : misses + 1);
        }

        static bool Eligible(LootEntry e, ICollection<string> tags)
            => e.requiresTags == null || e.requiresTags.Length == 0 || (tags != null && e.requiresTags.All(tags.Contains));

        static LootEntry Pick(List<LootEntry> pool, LootRandom rng)
        {
            if (pool.Count == 0) return null;
            double total = 0;
            foreach (var e in pool) total += e.weight;
            double r = rng.NextDouble() * total;
            foreach (var e in pool) { r -= e.weight; if (r < 0) return e; }
            return pool[pool.Count - 1];
        }

        static List<LootDrop> Merge(List<LootDrop> drops)
        {
            // Stack identical non-pity ids (currency, materials); items stay as separate drops if they are gear (qty 1 each).
            var merged = new List<LootDrop>();
            var index = new Dictionary<string, int>();
            foreach (var d in drops)
            {
                if (!d.FromPity && index.TryGetValue(d.Id, out int i))
                    merged[i] = new LootDrop(d.Id, merged[i].Quantity + d.Quantity);
                else { index[d.Id] = merged.Count; merged.Add(d); }
            }
            return merged;
        }
    }
}
