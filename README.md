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
5. Controls: A/D move, W/S hop between depth lanes, Space jump (hold after the double jump to glide), Shift roll, left mouse fire, R reload, F or right mouse to slash and parry. Gamepad is bound as well (d-pad up/down for lanes).
6. **2.5D depth lanes (optional):** add a `DepthLanes` object listing each lane's Z depth, ground layer and hero layer (for example Street at z 0 and Rooftops at z 4). Put the hero's sprites or Spine skeleton under a child and assign it to `HeroMotor2D.visualRoot`; physics stays on one plane while the visual slides between lanes.
7. **Camera:** add `CameraRig25D` to the Main Camera. It switches the camera to perspective, so sprite planes placed at different Z depths scroll at different speeds (parallax with no scripts). Call `CameraRig25D.Shake(0.2f..1f)` for hits and boss introductions.
8. **Loot:** add a `LootDirector` to the scene and give it a cache prefab (a sprite with `Rigidbody2D`, `CircleCollider2D` and `LootCache`, plus an optional child sprite for the rarity beam). Defeated `EnemyShooter`s roll their loot table and burst colour-coded Relic Caches that fly to the hero.

Engine-independent rules live in `Assets/Scripts/Combat/Core` (combat, jump assist, lanes, camera maths) and `Assets/Scripts/Loot` (seeded loot tables, pity, item rolls). They are covered by EditMode tests in `Assets/Tests/EditMode` (Window > General > Test Runner), including content-integrity tests that load every JSON file in `Content/`.

The same tests run outside Unity in CI (`.github/workflows/core-tests.yml`): `DUNE_CONTENT_ROOT=$PWD/Content dotnet test ci/CoreTests/CoreTests.csproj`.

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
- [x] 2.5D controller: depth lanes, coyote time, jump buffer, variable jump height, perspective camera rig with look-ahead and shake (code; untested in editor)
- [x] Loot drop generator: seeded rolls, nested tables, pity, perk and stat rolls, rarity caches (code; core tested)
- [x] All 7 hero kits as JSON content
- [ ] Desert outpost test level with 2.5D parallax and one elite
- [ ] 2-player co-op over Netcode for GameObjects
- [ ] Instance server calls `grant_loot` on elite/boss death
