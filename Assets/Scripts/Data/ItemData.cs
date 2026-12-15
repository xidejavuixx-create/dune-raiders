using System;
using System.Collections.Generic;

namespace DuneRaiders.Data
{
    [Serializable]
    public class WeaponDefinition
    {
        public string id;
        public string nameKey;
        public string archetype;
        public WeaponSlot slot;
        public Rarity rarity;
        public Element element;
        public WeaponStats baseStats;
        public PerkColumn[] perkColumns = Array.Empty<PerkColumn>();
        public string[] fixedPerkIds = Array.Empty<string>();
        public string[] heroRestriction = Array.Empty<string>();
        public int powerFloor, powerCap;
    }

    [Serializable]
    public class WeaponStats
    {
        public float damage, fireRateRpm, reloadSeconds, range, stability, critMultiplier;
        public int burstCount = 1;
        public int magazine, reserves;
    }

    [Serializable]
    public class WeightedId
    {
        public string id;
        public float weight = 1f;
    }

    [Serializable]
    public class PerkColumn
    {
        public string columnId;
        public int rollsAtRarity = 1;
        public WeightedId[] pool;
    }

    [Serializable]
    public class PerkDefinition
    {
        public string id;
        public string nameKey, descriptionKey;
        public string trigger; // "onPrecisionHit", "onReload", "onCompanionHit", "idle", "passive"
        public float durationSeconds, cooldownSeconds;
        public int maxStacks = 1;
        public ModifierDefinition[] effects;
    }

    [Serializable]
    public class StatRollRange
    {
        public StatId stat;
        public int min, max;
    }

    [Serializable]
    public class ArmorDefinition
    {
        public string id;
        public ArmorSlot slot;
        public Rarity rarity;
        public StatRollRange[] statRolls;
        public string[] perkPoolIds;
        public string setId;
    }

    /// <summary>Player-owned rolled item. Created only by the server.</summary>
    [Serializable]
    public class ItemInstance
    {
        public string instanceId;
        public string definitionId;
        public int power;
        public Dictionary<string, string> selectedPerks = new();
        public Dictionary<string, int> statRolls = new();
        public int masterworkLevel;
        public bool locked;
        public long acquiredUnix;
        public string sourceId;
    }
}
