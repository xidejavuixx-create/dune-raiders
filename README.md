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

## Combat test scene (manual setup, ~10 minutes)
1. Create layers `Ground`, `Hero`, `Enemy`. Add a ground sprite with a `BoxCollider2D` on `Ground`.
2. **Hero:** a GameObject (layer `Hero`) with `Rigidbody2D` (gravity 3), `CapsuleCollider2D`, `HeroInput`, `HeroMotor2D`, `Health`, `FlintlockVolley`, `ScimitarRiposte`, `SaudiHunterLoadout`. Add child transforms `GroundCheck` (at the feet) and `Muzzle` and assign them. Set `groundMask` = Ground, `hitMask` = Enemy + Ground, `enemyMask` = Enemy.
3. **Elite:** a GameObject (layer `Enemy`) with `Rigidbody2D`, `BoxCollider2D`, `Health`, `Staggerable`, `EnemyShooter`. Add a small child collider with `WeakPoint` for the head.
4. **Projectile prefab:** a small sprite with `Rigidbody2D`, `CircleCollider2D` (Is Trigger) and `Projectile`; assign it to `EnemyShooter`.
5. Controls: WASD move, Space jump (hold after the double jump to glide), Shift roll, left mouse fire, R reload, F or right mouse to slash and parry. Gamepad is bound as well.

Engine-independent combat rules live in `Assets/Scripts/Combat/Core` and are covered by EditMode tests in `Assets/Tests/EditMode` (Window > General > Test Runner).

## Conventions
- Every piece of content has a stable string ID (`hero.*`, `ab.*`, `wpn.*`, `perk.*`, `loot.*`, `sn.*`).
- Definitions are static; player items are `ItemInstance` records created only by the server.
- Tier 5 rarity is **Mythic (Gold)**; drops are **Relic Caches**.

## Prototype milestones
- [x] Data schemas and Saudi Hunter content
- [x] Nakama loot roll RPC with personal loot and pity
- [x] Hero controller: movement, Dune Roll, double-jump glide (code; untested in editor)
- [x] Flintlock Volley and Scimitar Riposte with parry window (code; untested in editor)
- [ ] Fal...con companion: Dive, Mark, Fetch
- [ ] Desert outpost test level with 2.5D parallax and one elite
- [ ] 2-player co-op over Netcode for GameObjects
- [ ] Instance server calls `grant_loot` on elite/boss death
