using System;
using System.Collections.Generic;
using System.IO;
using DuneRaiders.Data;
using DuneRaiders.Loading;
using DuneRaiders.Loot;
using UnityEngine;

namespace DuneRaiders.Gameplay
{
    /// <summary>
    /// Offline loot generator for the prototype: rolls a loot table when an enemy dies and bursts colour-coded
    /// Relic Caches out of it. In networked builds the same LootService runs on the server (or Nakama)
    /// and the client only spawns the caches it is told about.
    /// </summary>
    public class LootDirector : MonoBehaviour
    {
        [Tooltip("Cache prefab with a LootCache component")] public LootCache cachePrefab;
        public int activityPower = 50;
        [Tooltip("Tags for this activity, e.g. firstClearWeekly, difficulty.master")] public string[] activityTags = Array.Empty<string>();
        [Tooltip("0 = random seed each session")] public ulong seed;
        public float burstSpeed = 7f;
        [Tooltip("Rarity colours: Common, Uncommon, Rare, Legendary, Mythic")]
        public Color[] rarityColors =
        {
            new Color(0.96f, 0.95f, 0.92f), new Color(0.31f, 0.75f, 0.35f), new Color(0.24f, 0.56f, 0.94f),
            new Color(0.64f, 0.36f, 0.90f), new Color(0.95f, 0.71f, 0.20f)
        };

        public static LootDirector Instance { get; private set; }
        public ContentDatabase Content { get; private set; }
        public readonly List<ItemInstance> Inventory = new List<ItemInstance>();
        public readonly Dictionary<string, int> Wallet = new Dictionary<string, int>();
        public event Action<ItemInstance, Rarity> ItemCollected;
        public event Action<string, int> ResourceCollected;

        LootService _service;
        LootRandom _rng;
        readonly InMemoryPityStore _pity = new InMemoryPityStore();

        void Awake()
        {
            Instance = this;
            string root = Path.Combine(Application.dataPath, "..", "Content");
            if (!Directory.Exists(root)) root = Path.Combine(Application.streamingAssetsPath, "Content");
            Content = ContentDatabase.LoadFrom(root);
            var db = Content;
            _service = new LootService(
                new LootRoller(id => db.LootTables.TryGetValue(id, out var t) ? t : null),
                new ItemRoller(id => db.Weapons.TryGetValue(id, out var w) ? w : null, id => db.Armor.TryGetValue(id, out var a) ? a : null),
                db.RarityOf);
            _rng = new LootRandom(seed != 0 ? seed : (ulong)DateTime.UtcNow.Ticks);
        }

        /// <summary>Roll a table for the local player and burst caches from the given position.</summary>
        public LootResult DropFor(string lootTableId, string sourceId, Vector3 position)
        {
            if (string.IsNullOrEmpty(lootTableId) || !Content.LootTables.ContainsKey(lootTableId))
            {
                Debug.LogWarning($"No loot table '{lootTableId}' for {sourceId}");
                return null;
            }
            var result = _service.Generate(lootTableId, activityPower, sourceId, _rng, activityTags, _pity);

            foreach (var item in result.Items)
            {
                var rarity = Content.RarityOf(item.definitionId) ?? Rarity.Common;
                Spawn(position, rarity, () => { Inventory.Add(item); ItemCollected?.Invoke(item, rarity); }, item.definitionId);
            }
            foreach (var kv in result.Resources)
            {
                var (id, qty) = (kv.Key, kv.Value);
                Spawn(position, Rarity.Common, () =>
                {
                    Wallet.TryGetValue(id, out int have);
                    Wallet[id] = have + qty;
                    ResourceCollected?.Invoke(id, qty);
                }, $"{id} x{qty}", small: true);
            }

            if (result.HighestRarity >= Rarity.Legendary) CameraRig25D.Shake(result.HighestRarity == Rarity.Mythic ? 0.7f : 0.35f);
            return result;
        }

        void Spawn(Vector3 at, Rarity rarity, Action onCollect, string label, bool small = false)
        {
            if (cachePrefab == null) { onCollect(); return; } // no visuals configured: award directly
            var c = Instantiate(cachePrefab, at + Vector3.up, Quaternion.identity);
            var dir = new Vector2(UnityEngine.Random.Range(-0.6f, 0.6f), 1f).normalized;
            c.Launch(dir * burstSpeed * (small ? 0.8f : 1f), rarity, rarityColors[(int)rarity - 1], onCollect, label, small);
        }
    }
}
