using System;
using System.Collections.Generic;
using DuneRaiders.Data;

namespace DuneRaiders.Loot
{
    public sealed class LootResult
    {
        public readonly List<ItemInstance> Items = new List<ItemInstance>();
        public readonly Dictionary<string, int> Resources = new Dictionary<string, int>(); // currencies and materials
        public Rarity HighestRarity = Rarity.Common;
    }

    /// <summary>One call per defeated enemy per player: rolls the table, then rolls each gear drop into an item.</summary>
    public sealed class LootService
    {
        readonly LootRoller _tables;
        readonly ItemRoller _items;
        readonly Func<string, Rarity?> _rarityOf;

        public LootService(LootRoller tables, ItemRoller items, Func<string, Rarity?> rarityOf)
        {
            _tables = tables; _items = items; _rarityOf = rarityOf;
        }

        public LootResult Generate(string lootTableId, int activityPower, string sourceId, LootRandom rng, ICollection<string> tags, IPityStore pity)
        {
            var result = new LootResult();
            foreach (var drop in _tables.Roll(lootTableId, rng, tags, pity))
            {
                if (_items.IsGear(drop.Id))
                {
                    for (int i = 0; i < drop.Quantity; i++)
                    {
                        result.Items.Add(_items.Roll(drop.Id, activityPower, rng, sourceId));
                        var r = _rarityOf(drop.Id);
                        if (r.HasValue && r.Value > result.HighestRarity) result.HighestRarity = r.Value;
                    }
                }
                else
                {
                    result.Resources.TryGetValue(drop.Id, out int have);
                    result.Resources[drop.Id] = have + drop.Quantity;
                }
            }
            return result;
        }
    }
}
