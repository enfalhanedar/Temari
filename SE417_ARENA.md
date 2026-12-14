# SE417 Open Arena — Plan & Status

Temporary priority (from 2026-12-14): a standalone open-arena level for the SE417 university project. 10 days, two people. The Level01 roadmap is paused (`LEVEL01_ROADMAP.md`, Phase 5 deferred). Phases 1–4, MainMenu, Level01 and Level02 are preserved.

## Ownership

| Area | Owner |
|---|---|
| Gameplay, level design, greybox, difficulty, systems | User |
| Environment visuals, materials, lighting (baked lighting and light probes allowed), audio | Teammate |

## Game modes (approved 2026-12-14)

- **Adventure Mode:** Level01, Level02 and future story levels. No difficulty selection: difficulty rises naturally from level to level. Level01 is the introductory/tutorial level. Existing scenes, menus and progression are preserved.
- **Challenge Mode:** standalone, replayable open arenas built around free exploration, ingredient collection, momentum and enemy avoidance. Easy, Normal, Hard and Impossible presets. Difficulty settings are isolated from Adventure Mode.
  - `SE417_OpenArena` is the first Challenge Arena.
- **University build:** a separate `SE417_MainMenu` with Play, Difficulty, Settings and Quit, reusing existing menu visuals and UI systems. The build contains only that menu and the arena.
- **Deferred:** integrating Challenge Mode into Temari's main menu, alongside Adventure, after submission.
- **Out of scope:** leaderboards, additional arenas, new game modes.
- **Order:** greybox first (awaiting the user's playtest feedback), then menu and difficulty.

## Decisions (revised plan, 2026-12-14)

- **One cohesive, organic open arena** with interconnected routes. No themed quadrants.
- **Natural boundaries:** a rim of hills. A hidden safety collider sits only behind the rim crest.
- **Player:** Level01's latest player physics (`RiceBallPhysics`, `TemariSettings`) and `TemariSoftBody`, copied from Level01. Shared settings assets are referenced, not changed.
- **Wasabi:** the approved kitchen Wasabi model, through an isolated arena prefab variant (`Hazard_Wasabi_Arena`, a variant of `Hazard_Wasabi_Kitchen`, with its own settings copy). Not built yet.
- **Recipes:** the arena uses its own recipe copy (`Assets/Data/Arena/`), so expanded sushi ingredients and recipes can be added later without touching Level01.
- **Difficulty:** Easy, Normal, Hard and Impossible, chosen in a proper visual menu.
  - Implementation approach is option A (approved): minimal, backward-compatible `Configure()` methods on existing components, with regression checks for Level01 and Level02.
  - Difficulty values and river penalties are **provisional**. Not implemented yet.
- **Isolation:**
  - The arena is not added to `LevelList`.
  - New files only: `Assets/Scenes/SE417_OpenArena.unity`, `Assets/Scripts/Arena/`, `Assets/Settings/Arena/`, `Assets/Data/Arena/`, `Assets/Art/Arena/`.
  - Do **not** run `Temari > Setup Terrain` in the arena: it writes shared terrain data.
- **Course build:** later, a menu builds only the arena scene. EditorBuildSettings stay unchanged.

## Git workflow (two developers)

- `main` stays stable for Level01 and Level02.
- Integration branch: `se417/arena`, created from `main`.
- Personal branches: `se417/<name>-<topic>`, merged into `se417/arena` by pull request.
- The scene file has a single writer at a time:
  - The user owns `SE417_OpenArena.unity` and the greybox/terrain heights.
  - The teammate works in their own prefabs, materials and lighting assets, and in a sandbox scene. Lighting changes to the main scene happen in agreed windows.
- Fetch/Pull before work. Commit `.meta` files together with their assets. Unity 2022.3.49f1 only. Configure UnityYAMLMerge locally.
- Commits and pushes are done manually by the team (GitHub Desktop). No Claude co-author trailers.

## Steps

1. **Isolated scene and playable terrain greybox** ← current (v5 built 2026-12-15: 150 m arena, free-roam test mode; awaiting the user's manual playtest)
   - Generator: **Temari > SE417 > Generate Arena Greybox** (only runs in `SE417_OpenArena`), layout values in `Assets/Settings/Arena/ArenaLayout.asset` (`layoutVersion` 15; an older asset is reset to the code defaults). Output in `Assets/Art/Arena/Greybox/`. Re-running rebuilds the terrain, bridges, river, safety wall, `Arena_Dressing` and `Arena_Gameplay`; hand-placed objects go outside these groups. Turn on `lockTerrain` before sculpting the terrain by hand.
   - **Terrain direction (user, 2026-12-15):** a spacious Japanese garden, mostly flat, with occasional gameplay features; not a skatepark or a mountainous landscape. No themed zones, no clutter, no excessive bumps.
   - **Design revision (user, 2026-12-15, v4):** a Sakura-pink river instead of soy; a taller central serving hill (9–12 m) with several ascent routes; a Japanese landmark on the summit; Japanese pavilions, torii, wooden decks, sakura, bamboo, rocks and interesting pickup spots. Reuse existing assets and greybox placeholders.
   - v4 layout:
     - Flat grass (noise 0.3 m), three broad low hills (1–1.4 m), asymmetric rim, invisible safety ring at r 64.
     - **Central hill:** plateau 10.5 m (radius 6.5 m), steep skirt (10 m wide, about 45°; it cannot be climbed outside the routes). Footprint about r 16.5. Plate at 10.56 m.
     - **Safe path:** a banked ledge winding counter-clockwise from the east around the north to the west summit edge. About 47 m long, about 12°, 4.8 m wide. Torii at its start and at the summit arrival.
     - **Mochi route (south-west):** after the south-west bridge and a torii, five Level01 mochi (`MochiBounce`, `PropSettings`) on wooden posts. Post tops: 0 / 2.3 / 4.6 / 6.9 / 9.2 m, 3.5 m apart. A step needs the held bounce (Space), so it is the skill route.
     - **Momentum shortcut (south):** a narrow (3.8 m) raised ramp, about 27°, with steep sides. Two spinning chopstick pairs (`Hazard_ChopstickPair`, tilted to the ramp; the second is 1.2× faster). Torii at its start.
     - **Summit landmark:** a greybox two-tier vermilion pagoda pavilion over the plate (about 11 m tall, visible from the whole arena).
     - **Sakura river:** `M_Arena_SakuraRiver` (Temari/Liquid: soft translucent pink, pearl-white edge, lavender-tinted gloss; `LiquidSurface` contact rings). Petals drift on the water (25 emitters, Level01 petal meshes and `M_Leaf`). The river is visual only: no soy coating component in the arena.
     - Four bridges (one log bridge) and two kickers (W and N); the east kicker was removed for the safe path.
     - **Dressing** (Level01 FBX copies + greybox): 8 torii (a 4-gate tunnel south of spawn), 2 garden pavilions, 2 wooden decks (a river pier and an east-pond deck), 3 weeping sakura, 4 large sakura on the rim, 2 bamboo groves on the rim, 6 paper street lanterns (`KIT_Lantern_Street_01`; the enum is still called StoneLantern), 4 stepping stones, 7 rocks.
     - **Pickups:** Nori in the NE pavilion, Avocado at the end of the river pier (W), Shrimp at the end of the torii tunnel (N). Spawn unchanged at (6, 40).
   - **Expansion (user, 2026-12-15, v5):** fix the heart loss on Play, add a free-roam test toggle, expand the playable area to about 150×150 m with the same player size, physics and summit height, spread landmarks and vegetation, keep broad connected flat areas, adapt the river and bridges. The arena must feel spacious and freely explorable.
   - v5 changes (on top of the v4 layout above; the central hill, its three routes, the summit shrine, mochi and chopsticks are unchanged):
     - Terrain 270 m (heightmap 1025, pixel error 1). Boundary radius 88 m (narrowest ~75 m), so the playable area is about 150 m across. Safety ring at r 118.
     - The river, bridges, kickers, low hills and outer dressing moved outward ×1.75. River bed deeper (water ~0.85 m) and wider; a fifth bridge in the south. Pier lengthened to 8 m.
     - More sakura (5 weeping, 5 large on the rim). Bamboo groves and rim trees moved to the new rim.
     - Spawn (8, 62). Torii tunnel south of spawn, Shrimp at (12, 41). Nori in the NE pavilion (42, 35). Avocado at the pier end (−54.4, −23.3).
   - **Heart loss on Play (fixed):** the scene was copied from Level01, so `TemariHealth.fallY` was 5 (the kitchen's engawa height). The arena ground is at 0 m, so the ball counted as fallen every frame and lost every heart at once. No checkpoint, Wasabi or chopstick damage was involved (no checkpoints or Wasabi in the scene; chopsticks only knock back). Now `ArenaSession` sets `fallY` −6 from `ArenaSession.asset`; the scene value was also set to −6.
   - **Free-roam test mode:** `Assets/Settings/Arena/ArenaSession.asset` → `freeRoam` (on by default for manual testing). No heart loss (falling still respawns), the timer is frozen and no recipe is needed (`freeRoamOpenPlate` optionally opens the plate). A small "FREE ROAM" label shows at the bottom left. Backward-compatible hooks, off by default and unused by Level01/Level02: `TemariHealth.DamageDisabled` / `FallY`, `GameManager.TimerPaused`, `OrderManager.CompleteForTesting()`.
   - Generator fix: re-generated meshes kept their old GPU buffers when the vertex count changed (the river was invisible and the bridges drew in their old places). `SaveMesh` now rewrites the mesh data through the Mesh API.
   - Backups:
     - v1: `../Blender/backups/Unity_SE417_greybox_v1_20261214_235042/`
     - v2: `../Blender/backups/Unity_SE417_greybox_v2_20261215_001313/`
     - v3: `../Blender/backups/Unity_SE417_greybox_v3_20261215_003803/`
     - v4: `../Blender/backups/Unity_SE417_greybox_v4_20261215_010725/`
   - The old kicker meshes `Assets/Art/Arena/Greybox/Meshes/Arena_Kicker_01..03.asset` and `M_Greybox_Soy.mat` are no longer used and can be deleted.
   - v4 short check (Unity MCP, Play Mode, 2026-12-15):
     - The bot reached the plate via the safe path at normal speed (11.8 s).
     - Shortcut: with the chopsticks on, the straight-line bot (no timing) was knocked off twice (max height 6.1 / 8.0 m). With the chopsticks off it reached the plate both with boost (5.3 s) and without (7.1 s). The risk comes from the chopsticks; timing is needed.
     - Mochi colliders sit at the visual tops (partial convex hull warning on the mochi mesh, top unaffected). **The mochi route was not playtested.**
     - Console clean. Bridges, kickers and pickups were not tested again.
   - v5 short check (Unity MCP, Play Mode, 2026-12-15): hearts stay 5 at spawn and after a forced fall (respawn works), state Playing, timer frozen at 150 s, FREE ROAM label shown, river and bridges visible, Console clean. Not tested: manual play, the routes after the expansion, bridges, kickers, pickups, Level01/Level02 (the new hooks are off by default; checked by reading the code only).
2. Wasabi arena variant, chopsticks, mochi platforms, pickups placement
3. Difficulty system (`Configure()` + visual menu) and regression checks
4. River behaviour (provisional penalties)
5. Environment art, lighting and audio (teammate)
6. Balance, course build, report

## Status

See the "Güncel durum" section of `CLAUDE.md`.
