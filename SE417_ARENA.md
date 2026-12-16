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

## Challenge Mode design direction (user, 2026-12-15)

Temari Challenge is a **momentum-driven Japanese fantasy playground**.

- **Movement vision:** fast, smooth rolling with responsive steering; momentum-based long jumps; mochi bounce and movement chaining; landing on the ground restores aerial abilities; freedom without unlimited flight.
  - **Proposed, not final:** double jump and air dash. Nothing is implemented and player physics is unchanged. The layout must work without them (single jump + mochi as the baseline); they only add faster or higher optional lines.
  - Core movement abilities are the same on all four difficulties.
- **World:** about 60 % open movement space, 25 % momentum terrain, 15 % dense landmark areas. Wide acceleration corridors, generous landing zones, interconnected routes. Ramps, rooftops, terraces, castles and natural jump opportunities.
  - Avoid clutter, narrow corridors, excessive obstacles and forced linear parkour.
  - Collectibles reward exploration and creative movement.
- The v02 terrain and natural boundaries are kept; structures are planned around the intended movement.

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

1. **Isolated scene and playable terrain greybox** (v5 layout approved 2026-12-15; v6 player and perimeter built the same day, awaiting the user's manual playtest)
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
     - v5: `../Blender/backups/Unity_SE417_greybox_v5_20261215_013216/`
   - The old kicker meshes `Assets/Art/Arena/Greybox/Meshes/Arena_Kicker_01..03.asset` and `M_Greybox_Soy.mat` are no longer used and can be deleted.
   - v4 short check (Unity MCP, Play Mode, 2026-12-15):
     - The bot reached the plate via the safe path at normal speed (11.8 s).
     - Shortcut: with the chopsticks on, the straight-line bot (no timing) was knocked off twice (max height 6.1 / 8.0 m). With the chopsticks off it reached the plate both with boost (5.3 s) and without (7.1 s). The risk comes from the chopsticks; timing is needed.
     - Mochi colliders sit at the visual tops (partial convex hull warning on the mochi mesh, top unaffected). **The mochi route was not playtested.**
     - Console clean. Bridges, kickers and pickups were not tested again.
   - v5 short check (Unity MCP, Play Mode, 2026-12-15): hearts stay 5 at spawn and after a forced fall (respawn works), state Playing, timer frozen at 150 s, FREE ROAM label shown, river and bridges visible, Console clean. Not tested: manual play, the routes after the expansion, bridges, kickers, pickups, Level01/Level02 (the new hooks are off by default; checked by reading the code only).
   - **v6 (user, 2026-12-15):** v5 layout approved; terrain, structures and routes preserved. Arena player refined and a non-playable perimeter added. Everything is arena-only.
   - **Arena player:** `ArenaPlayer` on the arena Temari, values in `Assets/Settings/Arena/ArenaPlayer.asset`; movement in the arena copies `TemariSettings_Arena.asset` and `RiceBallPhysics_Arena.asset` (assigned only in `SE417_OpenArena`). The shared `TemariSettings`, `RiceBallPhysics` and `SoftBodySettings` and Level01/Level02 are unchanged.
     - Size: physics radius 0.6 → 0.73 m (diameter +22 %). `ArenaPlayer` sets the scale in Awake, before `TemariController` reads the radius.
     - Ground-contact gap (cause): the dish model sits under `ToppingAnchor`, which cancels the ball's scale, so the rice surface stayed at its modelled ~0.45 m while the collider was 0.6 m (≈15 cm floating). `ArenaPlayer` now scales the dish so the average rice radius matches the collider (`dishRadiusRatio` 1). Toppings scale with the dish; soft body, rice grains and dirt read the scaled mesh or the collider radius.
     - Movement (shared → arena): max speed 5 → 7, acceleration 20 × 0.85 → 28 × 1, braking 8 → 11, lateral grip 6 → 8, boost 8 → 11.2 m/s (accel 30 → 40, stamina 3 → 4 s, refill 3 → 3.5 s), dash 2 m / 0.15 s → 3.2 m / 0.18 s (cooldown 2 → 1.8 s), jump 1 → 1.1 m, jump soft cap 5.5 → 7.7 m/s. Air control, rolling resistance, adhesion and dash exit unchanged.
     - Camera: distance 7.2 → 8.6 m, pivot 1.2 → 1.45 m (`TemariCamera.Configure()`, backward-compatible; Level01/Level02 keep their Inspector values).
     - Compatibility (by geometry, not playtested): bridges 3.4 m and the 3.8 m shortcut ramp are wider than the 1.46 m ball; mochi caps 2.7 m; the pier 2.6 m. The mochi steps (2.3 m) still depend on the mochi bounce, not on the jump.
   - **Perimeter:** **Temari > SE417 > Build Arena Perimeter**, values in `Assets/Settings/Arena/ArenaPerimeter.asset` (seed 417). Rebuilds only the scene-root group `Arena_Perimeter`; reads the existing terrain and never regenerates it. Generate Arena Greybox does not touch this group; re-run the perimeter after a layout change. Unused `Perimeter_*` meshes from earlier builds are deleted automatically.
     - Outer ground from the terrain edge to 900 m, rising gently with soft hills (hides the map edge).
     - Three broken mountain layers (300–390, 470–560, 650–760 m) in sage, lavender and pale pink haze; materials partly emissive for aerial perspective. No shadows.
     - Mid distance: 8 Level01 hills (`KIT_Hill`), distant sakura/green tree clusters, a tree belt along the terrain's square edge, 24 Level01 far sakura (`ART_Sakura_Far_*`) outside the safety ring.
     - Three village silhouettes (gabled houses, warm lit windows); a five-tier pagoda in the sunset-side village (300°).
     - Playable edge, two staggered rows: front (~108 m) rock clusters, clipped shrubs (karikomi, green and azalea pink), bamboo clumps and 6 tsuiji garden walls, with gaps; back row on the safety ring (118.5 m). A final pass fills spots where the ball would reach the invisible wall first: 712/720 directions now hit a visible object first (8 narrow single-ray gaps remain).
     - Materials: new `M_Perimeter_*` (Standard) in `Assets/Art/Arena/Materials`; reused Level01 `KM_Stone`, `KM_Bamboo`, `KM_GardenGrass`, `KM_SakuraBark` (unchanged). Sky, fog and lighting not changed (teammate); the arena has no fog yet.
   - v6 short check (Unity MCP, 2026-12-15): rice bottom 6 mm into the ground at rest (was 15 cm above); a 3 s forward input reached 7.4 m/s (slight downhill), 4.9 m/s after 0.33 s; camera framing screenshot; Play Mode with the perimeter: hearts 5, Playing, Console clean. Not tested: manual play, boost/dash/jump feel, the mochi and shortcut routes with the bigger ball, frame rate in a build.
   - **v7 weight pass (user, 2026-12-15):** the ball felt floaty. Cause: plain 9.81 m/s² gravity with a bigger, faster ball (a 1.1 m jump spent ~0.95 s in the air). No mass change.
     - New `RiceBallPhysicsSettings` fields (defaults 1 / 0 = original; Level01's asset keeps them, so Level01 is unchanged), applied only in the air and never inside steam:
       - `riseGravityScale` (own jump and mochi);
       - `freeRiseGravityScale` (ramps, crests, knockback);
       - `fallGravityScale`;
       - `jumpReleaseGravityScale` (releasing Space early gives a lower hop);
       - `maxFallSpeed`.
     - The jump and the mochi launch use `TemariController.LaunchSpeedFor(height)`, so the apex height stays the same under the stronger rise gravity. `MochiBounce` calls the new `Knockback(v, true)`; the old `Knockback(v)` is unchanged. Ground gravity is unchanged, so slope momentum and ramps keep working.
     - Arena values (`RiceBallPhysics_Arena`): rise 1.5, free rise 1.25, fall 2.0, release 2.2, max fall 28 m/s, adhesion 6 → 12, adhesion release 2.5 → 3 m/s, landing absorb 0.7 / 0.1 s → 0.9 / 0.12 s, air over-speed drag 3 → 4.
     - `TemariSettings_Arena`: jump height 1.1 → 1.2 m, air control 0.5 → 0.42.
     - Landing squash: new `SoftBodySettings_Arena.asset` (assigned only in the arena):
       - impact threshold 1.5 → 2.5 m/s, squash 0.07 → 0.028 per m/s, max 0.22 → 0.2, stiffness 260 → 300, damping 0.85 → 0.9;
       - air stretch 0.014 → 0.009, max stretch 0.16 → 0.14.
       - A normal jump landing gives about 12 % squash instead of always hitting the cap; big drops reach 20 %.
     - Mochi (shared `PropSettings`), boost and dash were not changed: the mochi apex is preserved and the flights are only shorter.
     - Short check (Unity MCP, Play Mode): a standing jump reached 1.18 m, stayed 0.71 s in the air (was ~0.95 s) and landed at 6.6 m/s. Console clean. Not tested: manual feel, mochi route, kickers, chopstick knockback, Level01 (it was checked only by reading the code; its asset values stay at the neutral defaults).
   - **v8 arcade controls (user, 2026-12-15):** the user's manual tuning still felt bad: slow movement, hard steering, weak jump, and W+A/D barely turned the ball. Before this pass the user had set `RiceBallPhysics_Arena` back to gravity scales 1, adhesion 6, falloff 0, boostInAir on and jump soft cap 5.5.
     - Causes found in the controller (not the values):
       1. Movement pushed the ball's center with a force while the Rigidbody kept spinning in its old direction. Contact friction pulled the velocity back to the old rolling direction, so turning and braking fought the spin. A centered force on a rolling sphere also only gets ~70 % through.
       2. Turning relied on `lateralGrip` (8 m/s²): about 0.6 s to bend 45° at full speed.
       3. The jump was 1.2 m for a 1.46 m ball, and the soft cap (5.5 m/s) cut the speed of every jump taken at full speed.
       4. Air control was only 0.42 × acceleration, and only while slower than the cap.
     - Fix: new `arcadeControl` mode in `RiceBallPhysicsSettings` (off by default; Level01 keeps the original path). When on, `TemariController.ApplyArcadeMovement`:
       - rotates the velocity direction toward the camera-relative input at `turnRateSlow` 720°/s → `turnRateFast` 300°/s, keeping speed (small `turnSpeedLoss` 0.08 per 90°);
       - brakes hard (`reverseBraking` 36 m/s²) when the input points more than `reverseAngle` 135° backwards;
       - accelerates up to the cap on the ground (TemariSettings acceleration) and in the air (`airAcceleration` 18 m/s², `airTurnRate` 240°/s);
       - steers at `knockbackSteerScale` 0.35 during knockback grace;
       - keeps ground control for the coyote time when the ball leaves the ground without jumping (bumps);
       - syncs the spin to rolling on the ground (`spinSync` 1), so friction no longer fights the input.
       - Slope gravity, over-cap momentum decay, braking, rolling resistance, boost, dash and the air gravity scales work as before. With spin sync, slopes accelerate the ball slightly more than real rolling.
     - Values (`TemariSettings_Arena`):
       - max speed 7 → 9, acceleration 28 → 32, braking 11 → 20;
       - boost 11.2 → 13 m/s, boost acceleration 40 → 45;
       - dash 3.2 → 3.6 m, jump 1.2 → 2.0 m, jump forgiveness 0.1 → 0.12 s.
     - Values (`RiceBallPhysics_Arena`):
       - gravity: rise 1.6, free rise 1.25, fall 2.2, release 2.5, max fall 30;
       - jump soft cap off (0);
       - adhesion 10 (release 3 m/s), landing absorb 0.85 / 0.12 s.
       - The user's falloff 0 and boostInAir on are kept.
     - The jump (2.0 m center rise) still cannot skip a 2.3 m mochi step.
     - Short check (Unity MCP, simulated input; editor unfocused, so timings are coarse): 9 m/s reached; W+D turned the heading 45° within 0.5 s with no speed loss; S+A reversed the direction in 0.2 s; standing jump apex 1.98 m. Console clean. Not tested: manual feel, slopes, mochi, kickers, chopsticks, Level01 (the arcade path is off there; checked by reading the code).
2. **Terrain & world layout (Blender Phase 1)** ← current: themed landmark layout refined in Blender as v04, **awaiting the user's approval; nothing applied to Unity** (see Phase 1d)
3. Gameplay relocation on the new layout: serving plate, mochi route, chopsticks, pickups; Wasabi arena variant; many collectibles and encounters (final objective and scoring TBD)
4. Difficulty system (`Configure()` + visual menu, Easy / Normal / Hard / Impossible) and regression checks
5. River behaviour (provisional penalties)
6. Landmark blockouts in the reserved areas (castle, temple, village rooftops, platforms), then environment art, lighting and audio (teammate)
7. Balance, course build, report

## Blender workflow (2026-12-15)

The arena is now edited in Blender; generators are locked so they cannot overwrite manual edits.

- **Blender file:** `Desktop/Temari_SE417_Arena_v01.blend` (built from Unity, nothing redesigned).
  - Collections: `SE417_Terrain` (1025² terrain grid, 1 m = 1 m), `SE417_Greybox/*`, `SE417_Perimeter/*`, `SE417_Colliders` (hidden, separate MeshCollider meshes as `_COL`), `SE417_New` (put new objects here), `SE417_Protected_Refs` (player, spawn, plate, pickups, mochi/chopsticks, safety wall, camera, light: unselectable and locked).
  - World coordinates match Unity: Unity = (−x_b, z_b, −y_b). Hierarchy, materials (Principled + Unity textures) and `unity_id` per object are kept.
- **Unity → Blender:** Temari > SE417 > Blender > Export Arena To Blender (`../Blender/SE417_Arena/unity_export`), then `blender -b --factory-startup --python ../Blender/scripts/temari_se417_arena.py -- build <export dir> <out.blend>`.
- **Blender → Unity:**
  1. In the .blend, run the text block `SE417_Export_To_Unity.py` (writes only changed data to `../Blender/SE417_Arena/blender_export`).
  2. Unity: Temari > SE417 > Blender > Check Blender Edits (dry run), then Apply Blender Edits (Undo-able), then save the scene.
  - Terrain heights go into TerrainData (TerrainCollider follows). Edited meshes are saved under `Assets/Art/Arena/BlenderEdits/Meshes` and replace MeshFilter + the matching MeshCollider. New objects go under `Arena_BlenderEdits` with a MeshCollider (`_NOCOL`: none, `_COL`: collider only). Deleted objects are only disabled.
  - Scripts, Rigidbodies and gameplay components are untouched; protected references are never applied (reported only). NavMesh is built at runtime from colliders (`LevelNavMesh`), so it follows new geometry.
- **Generator lock:** `Assets/Settings/Arena/ArenaBlenderSync.asset` → `generatorsLocked`. Generate Arena Greybox and Build Arena Perimeter refuse to run while it is on (Toggle Generator Lock to change; back up first).
- **Verified 2026-12-15 (round trip without edits):** terrain 0.00 mm, 391 meshes 0.00 mm and same triangle count, 780 transforms max 0.034 mm, 0° rotation, 0 scale difference; a normal export reports 0 changes.
- Backup before this work: `../Blender/backups/Unity_SE417_before_blender_workflow_20261215_024218/`.

## Phase 1 — Terrain & world layout (2026-12-15, Blender only)

Vision (user): a large Japanese fantasy playground for free exploration, smooth rolling, momentum, jumping and collectible gathering. Every terrain feature serves gameplay or composition; no arbitrary slopes, clutter or disconnected parkour islands.

- **Files:** `Desktop/Temari_SE417_Arena_v02.blend` (from v01; v01 kept). Script `../Blender/scripts/temari_se417_phase1_layout.py` (`build` / `preview`). Backup `../Blender/backups/Temari_SE417_Arena_v01_before_phase1_20261215_041009.blend`. Previews and `phase1_report.json` in `../Blender/SE417_Arena/previews/phase1/` (`v01_*` = before, `v02_*` = after). A discarded earlier attempt is kept as `backups/Temari_SE417_Arena_v02_discarded_attempt_0350.blend`.
- **Terrain (same object, grid, `unity_id` and 1:1 scale; only heights change):**
  - Bowl rim removed: the ground stays flat or gently undulating (±0.5 m) up to an organic **playable boundary at r 91–102 m** (was a rim rising from ~80 m). The playable area grows to about 190 m across.
  - Boundary: a 3 m rock bank with 51 blockout rock clusters (`SE417_New_BoundaryRocks`, `KM_Stone`, MeshCollider in Unity), then a gentle shelf carrying the existing perimeter shrubs, bamboo and walls, then the mountain foot. The terrain edge still meets the perimeter ground; distant scenery is unchanged. Safety wall (r 118) unchanged.
  - The 10.5 m central hill is replaced by distributed features (highest point in play 6.3 m):
    - **Castle Mound** (centre): 3 m plateau, r ≈ 15, four broad ramps (N, E, S, W). Reserve: castle and rooftop route.
    - **Temple Hill** (NE, 50/58): 6 m plateau r 11, long gentle ramp toward the centre, steep back merging into the boundary. Reserve: temple.
    - **Lookout Ridge** (E): curved ridge, crest up to 4.8 m, for momentum runs.
    - **Rolling Waves** (SE): 0.85 m swells across the castle → river line.
    - **Lantern Knoll** (S): 3.3 m, joins the castle's south ramp.
    - Flat reserve pads: **Village Flat** (NW, −26/30, r 12: houses, rooftop routes) and **Platform Field** (W, −36/−16, r 14: jump platforms, obstacles). Open meadows (E, N) are kept for chases and encounters.
    - Kept as they were: spawn, torii tunnel, both kickers, the river channel, the pier and the three remaining bridges' banks.
  - **River crossings:** arched bridge (W), log bridge (W), high-arch bridge (SE) kept. `Arena_Bridge_03` → shallow **ford** (bed −0.8 m under −0.55 m water); `Arena_Bridge_04` → **stepping-stone shallows** (bed −1.0 m; stones to be added later). Deleted bridges are only disabled in Unity.
- **Objects:** 181 dressing/perimeter groups moved only vertically to the new ground (no horizontal or rotation changes). Plan overlay `SE417_Layout_Plan` (zone rings, labels, boundary line) is curves/text only and never exported. Notes in the text block `SE417_Phase1_Notes`.
- **Gameplay objects to relocate** (protected, not moved):
  - `ServingPlate`: 7.3 m in the air (old summit). Candidate: castle plateau or temple terrace.
  - `Mochi_01–05` (+ `MochiPost_06–09`): the route led to the old summit; 3 are buried, 2 float. Rebuild against a new target.
  - `Chopsticks_06/07`: float 3.1 / 5.8 m (old shortcut ramp removed).
  - `Pickup_Nori`: 2.5 m under the temple ramp.
  - OK: `SpawnPoint`, `Temari`, `Pickup_Avocado`, `Pickup_Shrimp`, safety wall, camera, light.
  - Dressing that lost its purpose: `SummitShrine` and `Torii_02` (now on the castle plateau), route gates `Torii_03/04/05`, lanterns `StoneLantern_10/11`.
- **Sync check (dry run, nothing applied):** Blender export → Unity Check Blender Edits read v02 correctly: terrain 829,603 cells changed (max 13.0 m, no height clamping), 573 transforms (vertical only, 0° rotation, 0 scale change), 51 new rock objects, 2 bridges to disable, 0 protected changes. Unity scene unchanged.
- **To apply after approval:** in v02 run `SE417_Export_To_Unity.py`, then Unity Check → Apply Blender Edits → save the scene. NavMesh follows the colliders at runtime.

## Phase 1b — Movement-driven layout plan (2026-12-15, plan only)

A grey-box spatial plan on the unchanged v02 terrain, sized from the current arena movement values. **Superseded by Phase 1c** (the user found the box layout too generic); the movement metrics and rules below still apply.

- **Files:** `Desktop/Temari_SE417_Arena_v02_movement_plan.blend` (a copy of v02 plus the collection `SE417_Movement_Plan`). It is a reference only: **never run the Unity export from it** (its blockout meshes would be exported as new objects). v02 itself is unchanged.
  - Script: `../Blender/scripts/temari_se417_movement_plan.py` (`plan` / `preview`).
  - Previews and `movement_plan.json` (metrics, area split, structures, collectible spots): `../Blender/SE417_Arena/previews/movement_plan/`.
- **Sizing from the current arena values** (read from `TemariSettings_Arena`, `RiceBallPhysics_Arena`, `PropSettings`):

  | Move | Apex | Airtime | Flat distance (9 / 13 m/s) |
  |---|---|---|---|
  | Single jump (current) | 2.0 m | 0.94 s | 8.4 / 12.2 m |
  | Mochi, held bounce (current) | 3.0 m | 1.15 s | — |
  | Double jump (proposed, 2nd jump at apex) | 4.0 m | 1.62 s | 14.6 / 21.0 m |
  | + air dash (proposed, 3.6 m) | — | — | ≈ 24.6 m |

  - Rules: a ledge for everyone ≤ 1.6 m; with a mochi ≤ 3.5 m; with the proposed double jump ≤ 3.2 m. Gaps for everyone ≤ 6.3 m (running) / 9.1 m (boost). Landing zones ≥ 8 m deep, corridors ≥ 12 m, rooftops ≥ 5 m. Turning circle at boost speed ≈ 2.5 m, so wide corridors are about flow, not steering.
- **Measured area split** (playable ground 25,477 m², water excluded): open 60.5 %, momentum terrain 25.3 % (designed relief, kickers, crossings), landmarks 14.2 %.
- **Landmarks:**
  - **Castle** (centre, on the 3 m mound): 18 m stone base with a deck at +3 m reached by two 6 m stone gate ramps (W 17°, E 15°) — everyone. Keep galleries at +6.5 / +9.5 m (3 m wide, mochi on the deck and on the first gallery, or double jump); crown +11.5 m (double jump only). The base deck is the serving-plate candidate.
  - **Temple Hill** (NE): main hall with a roof deck at +3.6 m (mochi), five-tier pagoda as the NE beacon (13 m), three wide torii on the 30 m approach ramp, and a timber stage at +6 m facing west: a downhill long-jump launch into a 9 m landing meadow near spawn.
  - **Village** (NW): six machiya in two rows along a 12 m main street that **is part of the loop road**. Roofs 3.35–4.55 m with 2.9 m gaps (one jump at running speed); a 4 m roof bridge over the street; a 10° back-lane ramp from the north sweep onto the highest outer roof (everyone); a street mochi; a 7 m fire tower (mochi on roof In1).
  - **Matsuri Grounds** (W pad): four grounded festival decks (1.2 / 2.2 / 3.1 / 3.9 m, 3 m gaps, one jump each) spiral to a 4.5 m yagura; the loop road passes the open east half. Grass under every gap. The yagura roof (+7 m) needs the double jump or a mochi (not placed yet).
  - Small: Ridge Lookout pavilion on the ridge crest (roof +3.8 m), Knoll Shrine (hokora) as the jump-off toward the stepping stones.
- **Momentum:** castle mound ramps, temple ramp, Lookout Ridge run, Rolling Waves, Lantern Knoll, the two existing kickers (W, N) and two new ones (Ridge north end → Open Meadow; Waves → castle south), each with a marked landing zone.
- **Routes:** a 14 m **loop road** around the castle (through the village street, past Matsuri, across the waves, by the Open Meadow) plus the Spawn Run (16 m), Temple Approach, Ridge Run, North Sweep and River Bank corridors (12–14 m). Encounter meadows: Open Meadow (E), North Meadow (moved to −34/74), South Meadow (by the ford).
- **River crossings:** arch, log and high-arch bridges; the ford; 3 stepping stones in the shallows (3.6 m apart, single hops).
- **Collectible plan (47 spots, count and objective TBD):** 15 trail (on corridors, visible), 12 flow (jump arcs over ramps, crests and launches), 12 explorer (coves, under the stage, ford, stepping stones, back lanes), 8 mastery (castle galleries and crown, fire tower, yagura roof, temple roof, pagoda, ridge lookout, roof bridge). Only the castle crown and the yagura roof need the proposed double jump.
- **Gameplay objects (planned positions; protected objects not moved):** serving plate → castle base deck; 6 mochi pads (castle deck, castle T1, temple, village street, village roof In1, matsuri) — reuse `Mochi_01–05` + one more; chopsticks → castle N and S mound ramps (21 m wide, can be passed around); Nori → temple plateau.
- **Existing dressing to review later:** a garden pavilion sits at the south-west end of the village street (on the loop road); the Phase 1 relocation list above still applies.
- **Open questions for the user:** double jump / air dash yes or no (affects only the crown and yagura roof); castle gate ramp slope (15–17°) acceptable; whether the loop road should be marked on the ground (path material) or stay implicit.

## Phase 1c — Themed landmark layout (2026-12-15, Blender v03, not approved)

**Refined by Phase 1d (v04).** The items below still hold unless Phase 1d changes them.

Replaces the Phase 1b boxes with Japanese-themed landmarks shaped around rolling, boost, mochi bounces and momentum chains. Composition and level geometry only: no final materials, no decorative detail. Nothing is applied to Unity.

- **Files:**
  - `Desktop/Temari_SE417_Arena_v03.blend`: built from v02, which is unchanged. v01 and its user edit (`Arena_Terrain.001`) are not used.
  - Script: `../Blender/scripts/temari_se417_themed_layout.py` (`build <v02> <v03>` / `preview`).
  - Previews and `themed_layout.json` (stats, heights, protected check, moves): `../Blender/SE417_Arena/previews/themed_v03/`.
- **Sync stays intact:**
  - The terrain is edited in place.
  - Moved dressing keeps its Unity id.
  - New geometry is plain meshes in `SE417_New/SE417_New_<Landmark>` and reuses existing materials (KM_Stone, KM_Mochi, Greybox, KM_DarkWood, AM_LacquerRed).
  - Plan overlays (routes, labels, collectible and mochi rings) are curves and text in `SE417_Themed_Plan`, so the export ignores them.
  - Export dry run (scratch folder, not Unity): 128 new meshes (77 themed + 51 Phase 1 boundary rocks), 0 protected changed, the same 2 deleted objects as v02.
- **Measured area split** (26,081 m² playable, water excluded): open 59.0 %, momentum terrain 24.7 %, landmarks 16.3 %. The flattened perimeter is unchanged, except in the NE sector, where the mountain's back slope meets the bank as a natural boundary.
- **Landmarks** (Unity x, z; heights are world y):
  - **Sakura Castle** (0, 0), on the mound:
    - Battered ishigaki enclosures: ninomaru deck 7.3, honmaru deck 10.5.
    - The serving plate (0, 10.56, 0) now sits in the honmaru courtyard, unmoved.
    - Ascent routes:
      - W and E gate ramps hugging the walls (everyone).
      - An inner wooden ramp from the ninomaru to the honmaru.
      - The existing `Mochi_01–05` stair, which now climbs through an open south notch in the ninomaru.
      - A 1.5 m north bastion with a mochi.
      - Mochi on the east ring and in the honmaru.
    - Three-tier keep (13.7 / 16.9 / 18.7) with curved roof skirts. The roof bands are landings for the proposed double jump.
  - **Mountain Shrine** (48, 58): a 22 m summit (was a 6 m temple hill).
    - **Pilgrim road:** 7 m wide, climbs clockwise around the inner faces from the foot (64, 37) to the **Torii Terrace** (12.4 m, WNW shoulder), about 10°.
    - **Rock terraces:** T2 15.6 and T3 18.8, with 3.2 m cliffs between them (mochi pads, or the proposed double jump).
    - **Spawn-side ascent:** four rock steps, each about 3 m high with a mochi, lead from the senbon-torii tunnel to the Torii Terrace.
    - The SummitShrine moved from the arena centre to the summit.
  - **Momentum Hills:** the long descent.
    - **Route:** Torii Terrace → down the pilgrim road → run-out channel → **halfpipe valley** (x ≈ 54, z 10 → −13; 3.4–3.8 m concave walls) → banked turn → exit west toward the Rolling Waves and the castle.
    - The ridge, knoll and waves from Phase 1 stay.
  - **Mochi Garden** (−38, −18), on the former Platform Field:
    - A spiral of six oversized mochi on stone plinths, tops 1.0 → 5.0 (0.8 m apart, about 6.7 m spacing), ending at a giant **kagami mochi** (top 4.5, daidai orange).
    - Three ground-level giant mochi.
  - **Rooftop Village** (NW):
    - Six machiya with gable roofs along a 12 m street.
    - Monoboshi roof decks at 4.7–5.7, each one running jump from the next.
    - A lacquered roof bridge over the street.
    - A back-lane ramp onto the Out3 deck (everyone).
    - A 7 m fire tower; a well platform with a street mochi.
  - **Sakura River:**
    - Four stepping stones across the shallows (2.9 m apart, single hops).
    - **Koi Leap:** a 1.4 m launch lip on the north bank at 162°, framed by two rocks; jump the 13 m channel with boost, or with the proposed double jump.
    - The three existing bridges stay.
- **Torii only where they mean something:**
  - The four-torii senbon tunnel leads from spawn to the mountain's rock steps.
  - Shrine-route gates stand at the road foot, mid road, the Torii Terrace and the T3 summit gate.
- **Dressing moved** (keeps its Unity ids):
  - torii, SummitShrine, lanterns (castle gate, road foot, tunnel entrance);
  - spawn stepping stones (now point toward the castle);
  - Pavilion_16 → (37, 24), Pavilion_17 → (−49, −5);
  - SakuraWeeping_21/22/23/24 and Rock_42/44/45 (out of the new geometry);
  - the rest re-snapped to the new ground.
- **Protected objects:** not moved.
  - Plate, spawn, Temari, Avocado, Shrimp, mochi and chopsticks are clear.
  - **Pickup_Nori (42, 1.1, 35) is now 3.8 m inside the mountain's lower slope.** It must be moved at Unity integration; candidate: the Torii Terrace or the halfpipe exit.
- **New gameplay at Unity integration:** 12 mochi pads are placed as static `MochiPad_*` meshes (castle 3, mountain 7, village 2), and the 6+1+3 Mochi Garden mochi are KM_Mochi meshes. All of them must become the existing Mochi prefab (bounce); the meshes are placeholders.
- **Collectible plan:** 45 spots (16 trail, 11 flow, 11 explore, 7 mastery); count and objective TBD.
- **Proposed, not built:** double jump and air dash. Needed only for the keep roofs, the T2/T3 cliffs without a mochi and the short Koi Leap.

### Tripo asset wishlist (to replace grey-box geometry; same footprint, colliders kept simple)

| Asset | Use | Notes |
|---|---|---|
| Castle keep (tenshu), 3 tiers | Sakura Castle | Curved karahafu/chidori gables; collider from the grey-box tiers |
| Ishigaki wall modules (straight, corner, gate) | Castle, bastion | Concave batter, large fitted stones |
| Curved roof skirt / hip roof modules | Keep, gate houses | Tiled, flared corners |
| Machiya house + monoboshi deck | Rooftop Village | Two widths; walkable deck on top |
| Hinomi-yagura (fire tower) | Village | 7 m deck, bell |
| Taikobashi roof bridge | Village | Lacquered arch |
| Kagami mochi with daidai | Mochi Garden | 9 m wide |
| Oversized mochi (3 shapes) + stone plinths | Mochi Garden, mountain, castle | Soft, slightly squashed |
| Shrine haiden / honden | Summit | Could replace SummitShrine |
| Rock terrace and cliff pieces | Mountain, Koi Leap | Stackable, flat tops |
| Stepping stones (river) | Sakura River | Flat-topped, mossy |
| Stone lanterns (tōrō), stone-stair pieces | Pilgrim road | Optional, after layout approval |
| Sori roof module (machiya) | Rooftop Village | Smooth curved tile roof with an up-turned eave; collider stays the smooth grey-box roof |
| Musha-gaeshi ishigaki curve | Castle north waves | Concave stone face matching the quarter pipe; smooth collider |
| Waterfall cliff + cave mouth set | Sakura River east end | Rock arc, cave walls and roof; curtain VFX separate |
| Zen garden rocks (Hōrai group, sanzon triad, kame / tsuru) | Far bank, river | Flat walkable tops at the given heights |
| Gravel bed edging (kerb stones) | Zen garden | Low, no gameplay |
| Cliff vegetation (shrubs, azalea, small pines) | Mountain back, waterfall | No collider |

## Phase 1d — v04 refinement (2026-12-16, Blender v04, awaiting approval)

Refines v03 on the user's request. Layout and playable geometry only: final materials, waterfall VFX, collectibles and enemies are deferred. Nothing is applied to Unity; player physics unchanged.

- **Files:**
  - `Desktop/Temari_SE417_Arena_v04.blend`. Built from v02 with the v03 pipeline plus the v04 changes, because v03 had no manual edits (file time = build time). v01, v02 and v03 are unchanged.
  - Script: `../Blender/scripts/temari_se417_v04_layout.py` (`build <v02> <v04> <report_dir>` / `preview`). It reuses `temari_se417_themed_layout.py` and overrides only the changed parts.
  - Previews and `themed_layout.json` (with a `v04` block): `../Blender/SE417_Arena/previews/themed_v04/`.
- **Sync:** same rules as v03. New collections `SE417_New_FarBank`, `SE417_New_ZenGarden` and `SE417_New_Waterfall`. Vegetation reuses perimeter shrub meshes as `_NOCOL` objects. Export dry run (scratch folder): 172 new meshes, 0 protected changed, the same 2 pre-existing deleted objects; all 11 materials map to existing Unity materials.
- **Area split:** open 55.4 %, momentum 26.0 %, landmark 18.7 %. Far-bank playable area 5,482 m², of which hills 2.0 % and the gravel bed 6.9 % of the arena.
- **Mountain Shrine back:** the smooth rear cone is gone. The back face is steep (summit 22 → ground by about 12 m from the centre) and covered by five organic rock-cliff groups with ledge gaps and 19 shrubs. The ground stays level from the cliff foot to the boundary. The pilgrim road, terraces and front side are unchanged.
- **Rooftop Village:**
  - The gable roofs and monoboshi decks are replaced by smooth **sori roofs**: rounded ridge, a concave run that accelerates the ball downhill, and a 0.3 m eave lip that exits at about 28°. Ridges 4.5–5.5. The collider is the smooth roof itself (40 segments, no tiles).
  - The street is about 10.8 m eave to eave: a boost launch from one lip onto the opposite roof.
  - The lacquered bridge now links the In1 and Out1 ridges near the gable ends.
  - The back-lane ramp lands at the Out3 back eave. The fire tower deck is one jump above the In1 ridge. The well mochi stays; the In1 roof mochi is removed.
- **Sakura Castle:** concept kept. The accessible route is unchanged (W/E gate ramps, inner ramp, `Mochi_01–05` stair).
  - The north bastion and its mochi are removed. The honmaru is shortened to z −7..9. The keep moved to (−2.5, 5.5) and is narrower, so the plate (0, 10.56, 0) stays clear.
  - **Ishigaki Wave** (x −12.5..−5.5): a musha-gaeshi quarter pipe from the ground to a 4.8 m stone ledge (needs about 8.6 m/s, boost). A mochi on the ledge bounces to the ninomaru (7.3).
  - **Dash Wave** (x 4.5..10.5): a quarter pipe straight to the ninomaru (needs about 10.2 m/s: boost + dash at the foot). Hard optional shortcut.
  - Required speeds use v² = 2gh; they need tuning in Unity.
- **Far bank** (the former empty outer band, 140–300°):
  - **Hanami Hills:** a 5 m hill (183°), a 3.6 m hill rolling down to the ford (207°) and three low swells.
  - **Hill launch:** a curved kicker on the Hanami Hill's river face. The run-in drops from 5 m; the lip is at 2.7 m, exits at 28° and points across the 13.5 m channel to the inner bank. Fast and risky; needs Unity tuning.
  - **Zen rock garden** (222–262°): a levelled gravel bed (material later) with three rock compositions with flat tops:
    - a sanzon triad 1.2 / 2.6 / 4.0 (single jumps);
    - a Hōrai group 1.5 / 3.0 / 4.5 with a mochi to the 7.4 peak;
    - a low stone and a 3.6 standing rock with a mochi on the gravel.
  - **Kame / Tsuru rocks** (236°): two rocks mid-river (tops +0.75 and +2.1 above the water); gaps 3.5 / 3.6 m, single jumps.
  - **Waterfall** at the river's east end (136°): a rock-cliff arc on a raised shoulder (mostly outside the boundary); the curtain is a `_NOCOL` mesh with the river material.
  - **Hidden cave** behind the curtain: floor 0.3, 4.3 m roof, about 9 × 7 m, rock walls. It is reserved for a future rare collectible.
  - **Ledge path:** a shelf carved along the lobe's south shore, with stone slabs (top 0.75), runs from the far-bank meadow behind the curtain.
- **River crossings:** the stepping stones, Koi Leap, ford and three bridges stay. New crossings: Kame / Tsuru and the hill launch.
- **Dressing:**
  - Boundary rocks BND 018–021, GardenWall_004 and SakuraFar_26 (all outside the boundary) now sit on the waterfall shoulder.
  - SakuraFar_27 stands at the foot of the mountain cliffs. These two trees are reported as near the new rocks; this is intended.
- **Still open:** Pickup_Nori is buried 3.8 m inside the mountain front, as in v03, and must move at integration. 11 planned mochi are `MochiPad_*` placeholders. The Ishigaki Wave, the Dash Wave and the hill launch need Unity tests.

## Status

See the "Güncel durum" section of `CLAUDE.md`.
