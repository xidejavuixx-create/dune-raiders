// Entry point. RPCs here are callable only server-to-server (from the instance server via http_key),
// never by game clients, so players cannot request drops.

interface GrantLootRequest { userIds: string[]; sourceId: string; lootTableId: string; tags: string[]; }

const rpcGrantLoot: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
  if (ctx.userId) throw Error("server-to-server only");
  const req = JSON.parse(payload) as GrantLootRequest;
  const table = nk.storageRead([{ collection: "content", key: req.lootTableId, userId: "00000000-0000-0000-0000-000000000000" }]);
  if (!table.length) throw Error("unknown loot table " + req.lootTableId);

  const results: { [userId: string]: { itemId: string; qty: number }[] } = {};
  for (const userId of req.userIds) {            // personal loot: one roll per player
    const drops: { itemId: string; qty: number }[] = [];
    rollTable(nk, req.lootTableId, req.tags, drops);
    rollPity(nk, userId, table[0].value as any, req.tags, drops);
    // TODO: convert item drops into ItemInstance records (perk + stat rolls) and write to "inventory".
    results[userId] = drops;
    logger.info("loot %s -> %s: %s", req.sourceId, userId, JSON.stringify(drops));
  }
  return JSON.stringify(results);
};

function InitModule(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, initializer: nkruntime.Initializer) {
  initializer.registerRpc("grant_loot", rpcGrantLoot);
  logger.info("Dune Raiders module loaded");
}
// Reference InitModule so the bundler does not drop it.
!InitModule && InitModule.bind(null);
