using System;
using System.Collections.Generic;

namespace DuneRaiders.Data
{
    [Serializable]
    public class HeroDefinition
    {
        public string id;
        public string displayNameKey;
        public string archetype;
        public string spineSkeleton;
        public string companionSkeleton;
        public StatBlock baseStats;
        public StatBlock statsPerLevel;
        public string[] startingWeaponIds;
        public string[] abilityIds;
        public SkillTreeDefinition skillTree;
        public string[] tags;
    }

    [Serializable]
    public class StatBlock
    {
        public int vitality, might, precision, agility, focus, fortune;
        public float moveSpeed;
        public int maxHealth, maxShield;
    }

    [Serializable]
    public class AbilityDefinition
    {
        public string id;
        public AbilitySlot slot;
        public float cooldownSeconds;
        public int charges = 1;
        public Element element;
        public float baseDamage;
        public float range;
        public string[] statusEffectIds;
        public string animationEvent;
        public Dictionary<string, float> scaling;   // StatId name -> coefficient
        public Dictionary<string, float> parameters; // ability-specific tunables
    }

    [Serializable]
    public class SkillTreeDefinition
    {
        public BranchDefinition[] branches; // exactly three: Active, Passive, Ultimate
    }

    [Serializable]
    public class BranchDefinition
    {
        public TreeBranch branch;
        public string nameKey;
        public int[] tierUnlockPoints = { 0, 3, 6, 10, 15 };
        public SkillNode[] nodes;
    }

    [Serializable]
    public class SkillNode
    {
        public string id;
        public int tier;
        public int maxRank = 1;
        public int costPerRank = 1;
        public string[] prerequisiteIds = Array.Empty<string>();
        public string[] exclusiveWithIds = Array.Empty<string>();
        public ModifierDefinition[] modifiersPerRank;
    }

    [Serializable]
    public class ModifierDefinition
    {
        public string target; // e.g. "ab.saudi.falcon_dive.cooldownSeconds" or "stat.precision"
        public string op;     // "add", "mul", "set", "grant"
        public float value;
        public string grantId;
    }
}
