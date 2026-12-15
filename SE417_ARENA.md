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

1. **Isolated scene and playable terrain greybox** ← current (v5 layout approved 2026-12-15; v6 player and perimeter built the same day, awaiting the user's manual playtest)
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
2. Wasabi arena variant, chopsticks, mochi platforms, pickups placement
3. Difficulty system (`Configure()` + visual menu) and regression checks
4. River behaviour (provisional penalties)
5. Environment art, lighting and audio (teammate)
6. Balance, course build, report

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

## Status

See the "Güncel durum" section of `CLAUDE.md`.
