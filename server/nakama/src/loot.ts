// Server-authoritative loot rolling. Mirrors Assets/Scripts/Data/LootData.cs.
// Loot tables are copied into storage collection "content" at deploy time (key = table id),
// so designers edit only the JSON in /Content.

interface LootEntry { itemOrTableId: string; weight: number; minQty: number; maxQty: number; requiresTags?: string[]; }
interface PityRule { trackedItemId: string; baseChance: number; incrementPerMiss: number; hardPityAt: number; }
interface LootTable { id: string; rolls: number; guaranteed?: LootEntry[]; entries?: LootEntry[]; pity?: PityRule; }
interface Drop { itemId: string; qty: number; }

const MAX_DEPTH = 4;

function randInt(min: number, max: number): number {
  return min + Math.floor(Math.random() * (max - min + 1));
}

function loadTable(nk: nkruntime.Nakama, id: string): LootTable | null {
  const res = nk.storageRead([{ collection: "content", key: id, userId: "00000000-0000-0000-0000-000000000000" }]);
  return res.length ? (res[0].value as LootTable) : null;
}

function eligible(e: LootEntry, tags: string[]): boolean {
  return !e.requiresTags || e.requiresTags.every(t => tags.indexOf(t) >= 0);
}

function pick(entries: LootEntry[]): LootEntry | null {
  const total = entries.reduce((s, e) => s + e.weight, 0);
  if (total <= 0) return null;
  let r = Math.random() * total;
  for (const e of entries) { r -= e.weight; if (r <= 0) return e; }
  return entries[entries.length - 1];
}

function resolve(nk: nkruntime.Nakama, e: LootEntry, tags: string[], out: Drop[], depth: number): void {
  const qty = randInt(e.minQty, e.maxQty);
  if (e.itemOrTableId.indexOf("loot.") === 0) {
    if (depth >= MAX_DEPTH) return;
    for (let i = 0; i < qty; i++) rollTable(nk, e.itemOrTableId, tags, out, depth + 1);
  } else {
    out.push({ itemId: e.itemOrTableId, qty });
  }
}

function rollTable(nk: nkruntime.Nakama, tableId: string, tags: string[], out: Drop[], depth = 0): void {
  const t = loadTable(nk, tableId);
  if (!t) return;
  (t.guaranteed || []).forEach(e => resolve(nk, e, tags, out, depth));
  const pool = (t.entries || []).filter(e => eligible(e, tags) && (!t.pity || e.itemOrTableId !== t.pity.trackedItemId));
  for (let i = 0; i < t.rolls; i++) {
    const e = pick(pool);
    if (e) resolve(nk, e, tags, out, depth);
  }
}

/** Pity: separate roll for the chase item, with chance rising per miss and a hard guarantee. */
function rollPity(nk: nkruntime.Nakama, userId: string, t: LootTable, tags: string[], out: Drop[]): void {
  const p = t.pity;
  if (!p) return;
  const chaseEntry = (t.entries || []).filter(e => e.itemOrTableId === p.trackedItemId)[0];
  if (chaseEntry && !eligible(chaseEntry, tags)) return;
  const key = "pity." + p.trackedItemId;
  const read = nk.storageRead([{ collection: "pity", key, userId }]);
  const misses: number = read.length ? (read[0].value as any).misses : 0;
  const chance = p.baseChance + misses * p.incrementPerMiss;
  const hit = misses + 1 >= p.hardPityAt || Math.random() < chance;
  if (hit) out.push({ itemId: p.trackedItemId, qty: 1 });
  nk.storageWrite([{ collection: "pity", key, userId, value: { misses: hit ? 0 : misses + 1 }, permissionRead: 1, permissionWrite: 0 }]);
}
