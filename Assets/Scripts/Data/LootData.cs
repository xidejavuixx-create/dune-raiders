using System;

namespace DuneRaiders.Data
{
    [Serializable]
    public class WeakPoint
    {
        public string id;
        public string boneName;
        public float damageMultiplier = 2f;
        public bool hiddenUntilRevealed;
    }

    [Serializable]
    public class EnemyDefinition
    {
        public string id;
        public string rank; // "minion", "elite", "miniboss", "boss", "raid_boss"
        public string factionId;
        public int baseHealth;
        public WeakPoint[] weakPoints;
        public string[] phaseIds;
        public string lootTableId;
    }

    [Serializable]
    public class LootEntry
    {
        public string itemOrTableId; // item id or nested "loot.*" table id
        public float weight = 1f;
        public int minQty = 1, maxQty = 1;
        public string[] requiresTags = Array.Empty<string>();
    }

    [Serializable]
    public class PityRule
    {
        public string trackedItemId;
        public float baseChance;
        public float incrementPerMiss;
        public int hardPityAt;
    }

    [Serializable]
    public class LootCondition
    {
        public string type;  // "weeklyLockout", "minDifficulty"
        public string value;
    }

    [Serializable]
    public class LootTable
    {
        public string id;
        public int rolls = 1;
        public LootEntry[] guaranteed = Array.Empty<LootEntry>();
        public LootEntry[] entries = Array.Empty<LootEntry>();
        public PityRule pity;
        public LootCondition[] conditions = Array.Empty<LootCondition>();
    }
}
