# Dune Raiders (working title) — 2.5D Looter MMORPG Prototype

Vertical-slice repository for the Saudi Hunter prototype. Design reference: *Game architecture and Saudi Hunter kit* (Claude Doc).

## Approved stack
| Layer | Technology |
| --- | --- |
| Client | Unity 6.7 LTS, URP 2D Renderer, spine-unity 4.3, Cinemachine |
| In-instance multiplayer | Netcode for GameObjects 2.x (FishNet as evaluated alternative) |
| Persistent backend | Nakama 3.x (TypeScript runtime module in `server/nakama`) |
| Content | Versioned JSON in `Content/`, loaded by client and server |

## Repository layout
```
Assets/Scripts/Data/       C# data schemas (heroes, skill trees, weapons, perks, loot)
Assets/Scripts/Loading/    ContentDatabase: loads Content/*.json
Content/                   Designer-authored JSON (single source of truth)
  heroes/ abilities/ weapons/ perks/ loot/
server/nakama/             Server-authoritative loot rolls with pity (grant_loot RPC)
docs/                      Design notes
```

## First-time setup
1. Install Unity 6.7 LTS through Unity Hub and open this folder as a project. Unity generates `ProjectSettings/` and `Packages/` on first open; commit both.
2. In Package Manager, add: Universal RP, 2D Animation, Cinemachine, Input System, Addressables, Netcode for GameObjects, Newtonsoft Json (`com.unity.nuget.newtonsoft-json`).
3. Import spine-unity 4.3 from https://esotericsoftware.com/spine-unity-download (requires a Spine licence).
4. Set Git LFS up before adding art: `git lfs install`.
5. Server: `cd server/nakama && npm install && npm run build`, then mount `build/index.js` into Nakama's `data/modules`.

## Conventions
- Every piece of content has a stable string ID (`hero.*`, `ab.*`, `wpn.*`, `perk.*`, `loot.*`, `sn.*`).
- Definitions are static; player items are `ItemInstance` records created only by the server.
- Tier 5 rarity is **Mythic (Gold)**; drops are **Relic Caches**.

## Prototype milestones
- [x] Data schemas and Saudi Hunter content
- [x] Nakama loot roll RPC with personal loot and pity
- [ ] Hero controller: movement, Dune Roll, double-jump glide
- [ ] Flintlock Volley and Scimitar Riposte (parry window)
- [ ] Fal...con companion: Dive, Mark, Fetch
- [ ] Desert outpost test level with 2.5D parallax and one elite
- [ ] 2-player co-op over Netcode for GameObjects
- [ ] Instance server calls `grant_loot` on elite/boss death
