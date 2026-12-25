# SE417 Open Arena — Plan & Status

Temporary priority (from 2026-12-14): a standalone open-arena level for the SE417 university project. 10 days, two people. The Level01 roadmap is paused (`LEVEL01_ROADMAP.md`, Phase 5 deferred). Phases 1–4, MainMenu, Level01 and Level02 are preserved.

## Ownership

| Area | Owner |
|---|---|
| Gameplay, level design, greybox, difficulty, systems | User |
| Arena scene, TerrainData (heights and paint), Blender sync, arena bake and integration | User |
| Materials, textures, terrain layers and surface profiles, sky, lighting and post (Art Kit and sandbox only), VFX, Wasabi visual profiles, audio | Teammate |

Each file has exactly one owner. Both developers work on the shared `se417/arena` branch.

- File list and branch rules: "Git workflow" below.
- Guards that enforce this: "Collaboration fixes (2026-12-16)" below and [`SE417_ONBOARDING.md`](SE417_ONBOARDING.md).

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
  - Double jump and air dash are implemented (2026-12-16, see "Movement mechanics"); values are provisional. The layout must still work without them (single jump + mochi as the baseline); they only add faster or higher optional lines.
  - Core movement abilities are the same on all four difficulties.
- **World:** about 60 % open movement space, 25 % momentum terrain, 15 % dense landmark areas. Wide acceleration corridors, generous landing zones, interconnected routes. Ramps, rooftops, terraces, castles and natural jump opportunities.
  - Avoid clutter, narrow corridors, excessive obstacles and forced linear parkour.
  - Collectibles reward exploration and creative movement.
- The v02 terrain and natural boundaries are kept; structures are planned around the intended movement.

## Challenge collectibles and Temari toppings (design direction, approved 2026-12-22)

These are **approved design goals, not implemented features**, except score-only victory (implemented 2026-12-22, see "Score-only victory"). The topping system starts only on the user's go-ahead.

**Reference aesthetic:** elegant, colourful Japanese temari sushi with carefully arranged toppings. Never random objects stuck to a ball.

- **Victory:** score-based. The plate opens and delivery wins once the score goal is reached. There are no mandatory recipe or ingredient requirements.
- **Ingredients:** every pickup awards points and visually enriches the Temari.
  - Pickups still award points when the ball's visual capacity is full.
- **Structured spherical placement.** Each topping goes into a named region of the ball:
  - upper surface,
  - lower surface,
  - surrounding belt (equator),
  - top pole,
  - opposite (bottom) pole.
  - When the primary region is occupied, the topping prefers the opposite compatible surface. It is never stacked randomly.
- **Three visual layers:**
  1. rice base,
  2. surface toppings,
  3. garnishes.
  - Compatible garnishes may sit on top of a topping (garnish-on-topping), not only on rice.
- **Composition:** the arrangement stays attractive and balanced in any collection order.
- **Preserved:** the spherical silhouette, the SphereCollider and all movement and physics behaviour. Toppings are visual only, like Adventure's `TemariToppings`: no collider, no Rigidbody, they rotate with the ball. They must also work with the rice lattice soft body.
- **Readability:** collectibles are recognisable in the world through rarity-based glow, coordinated with the presentation teammate (VFX, materials).
- **Accessories:** future cosmetic accessories are a separate system and are independent of toppings and their slots.

### Smart toppings R1 integration (in progress, 2026-12-24)

This work is on the local branch `se417/smart-toppings-r1`, created from main `e990103` and not pushed. It is a temporary feature branch, approved as an exception to the one-branch rule. The plan has five stages: 3 → 6 → 9 → 12 → 15 ingredients. Full results: `D:\Temari_Builds\SmartToppings_R1_20261224\STAGE3_RESULTS.md`.

- **Kept from the approved direction:**
  - R1 adaptive layered compositions.
  - All three equatorial wraps go through the `EQ_*` join roots.
  - Placement is deterministic: it depends only on the sorted unique set, so pickup order and repeats do not change it.
  - R1 geometry is never decimated or modified. Only the runtime scale and placement adapt.
- **Off by default.**
  - In the committed `Challenge.asset`, `ChallengeSettings.toppingLayout` is empty.
  - When a layout is assigned, `ToppingLayoutSettings.r1` selects `ChallengeR1Toppings`. Without `r1`, the prototype path runs.
- **Scoring:**
  - The formula is unchanged.
  - With the topping system on, a repeat pickup scores the same as the first (`OrderManager.AcceptRepeats`).
  - Rarity is only a placement priority. `Epic = 4` is appended to `CollectibleRarity` with an explicit rank (Rare < Epic < Legendary).
  - Rarity and point balance are decided separately.
- **Shared hooks** (backward compatible, unused in Adventure):
  - `TemariToppings.ShowOnCollect`.
  - `TemariSoftBody`: radius taken from the rice, `Rebind`, `SetExcluded`, `Register`/`Unregister`, `TryGetRestVertices`, and lattice sampling.
  - The Level01 radius is unchanged (0.462594).
- **Import:** **Temari > SE417 > Toppings > Import R1 Package**.
  - Meshes: Read/Write on, MikkTSpace tangents, no mesh compression.
  - Standard materials are built from `standard_maps`, and each prefab has a `ToppingPart` at its root.
  - The R1 assets stay uncommitted until an LFS rule for `Assets/Art/Arena/Toppings/**` is decided.
- **Scale:** the R1 unit radius is the 99th percentile of the rest rice radius. Undersides nestle into the rice by at most 1.4 % R, and nothing floats.
- **Stage 3 results (editor bot measurements):**
  - Per-vertex (A): attachment stays within about 3–4 mm (p95) and layers never invert. At 15 ingredients it costs about +10 ms per frame and about 100 ms per pickup.
  - Rigid (B): nearly free, but it breaks the wraps and the layering.
  - Hybrid (C, ribbons per-vertex): fixes the wraps but not the layering.
  - In every mode, tall toppings go through the ground while the ball rolls, because the collider stays a sphere.
- **Approved architecture (2026-12-24): D2, sparse control points on the GPU, with contact compression.** Report: `D:\Temari_Builds\SmartToppings_R1_20261224\OPTION_D_RESULTS.md`.
  - Each piece binds up to 64 lattice control points (32 by default). Each vertex follows its 4 nearest control points with Gaussian weights.
  - The `Temari/ToppingDeform` shader applies the offsets; lighting matches Standard. `R1/Materials/Deform` holds copies of the R1 materials (**Temari > SE417 > Toppings > Rebuild R1 Deform Materials**).
  - The R1 source meshes are unchanged. Runtime copies carry the weights in UV2/UV3.
  - **Contact compression is visual only; physics and colliders are unchanged.** It reads the soft body contact planes through a read-only hook. Vertices squash above the plane, but never closer to the rice than 15 % of their thickness, so layer order is kept.
  - Bindings are prewarmed when the arena starts: about 0.57 s in the Development build. They stay cached across Retry.
  - **Development build (Medium, bot), 15 ingredients:** soft body step 1.65 ms (A: 10.8, baseline 1.67); topping update 0.22 ms.
    - First pickup: 6.3 ms of topping work, later ones 0.5–0.9 ms.
    - Upside-down ground contact: the lowest vertex sits at −30 mm with compression, −210 mm without.
  - The other modes (A, B, C, D1) remain for measurement and fallback only.
- **Adaptive compositions, stages 6–15 (2026-12-24; awaiting visual approval).** Report and captures: `D:\Temari_Builds\SmartToppings_R1_20261224\COMPOSITIONS_RESULTS.md`.
  - `ToppingR1Layout` (pure data, no scene changes) places roots in five regions: north garnish, upper shoulder ring, equator wraps, lower shoulder ring and south garnish.
  - Roots only rotate about the rice centre, shrink angularly, or lift outward. There is no mirroring, no duplication and no geometry change.
  - **Layers** come from `ToppingR1Entry.restsOn` (defaults in `ArenaToppingR1Import.DefaultRestsOn`):
    - Shrimp sits on Avocado.
    - Shiso goes under its first present partner, offset and rolled so the leaf tip shows.
    - Ikura and Kinpaku seat on top of their partner, lifted and fitted into its footprint.
    - A garnish with no partner goes to a pole.
  - The most-layered clusters are placed first, so they land on the upper hemisphere. Both hemispheres share one angular scale, set by `ToppingR1Set` "Kompozisyon" with a minimum of `minFitScale`.
  - Stage 3 keeps the authored pose. When a pose changes, the root is re-placed and its D2 bindings are rebuilt; this happens only on pickup.
  - **Bot results:**

    | Stage | Scale k | Vertices |
    |---|---:|---:|
    | 6 | 0.78 | 23.8 k |
    | 9 | 0.73 | 32.8 k |
    | 12 | 0.65 | 48.8 k |
    | 15 | 0.59 | 88.0 k |

    - Non-partner roots do not overlap at stages 3–12. Stage 15 has edge contact only (≤ 6.3 % of the smaller footprint).
    - Layout plus re-placement costs 3–8 ms per pickup in the editor.
  - Tests: `ToppingR1LayoutTests` (6). The capture tool `ToppingCompositionCapture` (editor-only, run through `execute_code`) is temporary.
  - Kinpaku looks dark with the original Standard material as well: a metallic material with no reflection probe. This is art scope and was not changed.
  - Not started (user decision): map pickup placement, rarity and scoring.

## Decisions (revised plan, 2026-12-14)

- **One cohesive, organic open arena** with interconnected routes. No themed quadrants.
- **Natural boundaries:** a rim of hills. A hidden safety collider sits only behind the rim crest.
- **Player:** Level01's latest player physics (`RiceBallPhysics`, `TemariSettings`) and `TemariSoftBody`, copied from Level01. Shared settings assets are referenced, not changed.
- **Wasabi:** the approved kitchen Wasabi prefab (`Hazard_Wasabi_Kitchen`), unchanged. The arena spawns it at runtime with arena-only behaviour settings (`WasabiVariant` assets, see "Gameplay content"). No prefab variant was needed.
- **Recipes:** the arena uses its own recipe copy (`Assets/Data/Arena/`), so expanded sushi ingredients and recipes can be added later without touching Level01.
- **Difficulty:** Easy, Normal, Hard and Impossible, chosen in a proper visual menu.
  - Implementation approach is option A (approved): minimal, backward-compatible `Configure()` methods on existing components, with regression checks for Level01 and Level02.
  - Difficulty values and river penalties are **provisional**. Presets are implemented (`Challenge.asset`); river penalties are not.
- **Isolation:**
  - The arena is not added to the shared `LevelList`; its GameManager uses its own `Assets/Data/Arena/LevelList_SE417.asset`.
  - New files only: `Assets/Scenes/SE417_OpenArena.unity`, `Assets/Scripts/Arena/`, `Assets/Settings/Arena/`, `Assets/Data/Arena/`, `Assets/Art/Arena/`.
  - Do **not** run `Temari > Setup Terrain` in the arena: it writes shared terrain data.
- **Course build:** later, a menu builds only the arena scene. EditorBuildSettings stay unchanged.

## Git workflow (two developers, one shared branch; decided 2026-12-16)

- **Branches:**
  - `main` stays stable for Level01 and Level02. SE417 work does not go to `main` before delivery.
  - Both developers commit directly to **`se417/arena`**, created from `main`.
  - There are no personal, feature or environment branches and no pull requests inside SE417. This replaces the earlier `se417/<name>-<topic>` rule.
- **Pull before work:**
  1. Fetch/Pull `se417/arena` before opening Unity, with no local changes.
  2. Pull again before every commit and push.
  3. If Unity was open during the pull, let it reimport, then check that the Console is clean.
- **Frequent commits:**
  - One small working step per commit: it compiles and the scene opens.
  - Commit at least every 1–2 hours and before you stop for the day, then push soon so the other developer sees it. Do not keep finished work local for days.
  - Commit `.meta` files together with their assets.
  - Use English Conventional Commits. Scope `se417` (user) or `art` (teammate).
- **Strict asset ownership:** every file has exactly one owner (table below and in "Ownership"). Commit only files you own.
  - If you need a change in the other developer's file, ask; the owner makes it.
  - In GitHub Desktop, untick and **discard** anything outside your area before committing.

  | Owner | Files |
  |---|---|
  | User (level owner) | `Assets/Scenes/SE417_OpenArena.unity` and `Assets/Scenes/SE417_OpenArena/` (lighting data). `Assets/Art/Arena/Greybox/**` (TerrainData). `Assets/Art/Arena/BlenderEdits/**`. `Assets/{Scripts,Settings,Data,Prefabs}/**`. `ProjectSettings/**`, `Packages/**`, `.gitattributes`, `.gitignore`. `Assets/Art/UI/Fonts/**`. `CLAUDE.md` and the `SE417_*.md` docs. |
  | Teammate (art) | `Assets/Art/Arena/ArtKit/**` (including the `Arena_Art` prefab, material map, terrain layers and profiles, lighting, post, VFX, audio and Wasabi visual profiles). `Assets/Scenes/SE417_ArtSandbox.unity`. |

- **Conflict prevention:**
  - Two people never edit the same file. The arena scene has a single writer (the user); the teammate sees it only through the sandbox. On the teammate's machine, Role = Art blocks saves of the user's arena files.
  - Binary and LFS files (TerrainData, lighting data, textures, audio, models) cannot be merged. Only their owner changes them.
  - Before you touch a file outside your area, say so in the team chat and wait for an answer.
  - A pull with a conflict is not resolved by guessing. In the other owner's file, take their version. In your own YAML, use Smart Merge. Then open Unity, check the Console, run **Check Project Setup**, and commit the merge.
  - Never rebase, amend pushed commits or force-push. A rejected push means: pull (merge), check, push again.
- **Tools:** Unity 2022.3.49f1 only. Git for Windows and Git LFS on PATH. UnityYAMLMerge configured locally.
- **Who commits:** the team commits and pushes manually (GitHub Desktop). Claude never commits or pushes, and adds no co-author trailers.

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
2. **Terrain & world layout (Blender v04)**: done; integrated into Unity on 2026-12-16 (Phase 1e). Awaiting the user's manual playtest.
3. **Collaboration infrastructure**: done (Art Kit, sandbox, non-destructive sync, guards, Git LFS for new art).
4. **Movement mechanics**: done; values provisional (double jump, air dash, resets, caps, camera).
   - Rice soft body: lattice v2 approved on 2026-12-17 (see "Sticky rice lattice v2"); Challenge only.
   - **Pending movement refinements (manual playtest by the user, then tuning):**
     - arcade ground control (`RiceBallPhysics_Arena` `arcadeControl`): steering, braking and speed feel with the keyboard; smooth steering and the air dash exit were added on 2026-12-17 (see "Smooth steering and air dash exit");
     - jump arc ("Jump arc refinement" values), air jump and air dash timing;
     - mochi chains, kickers and chopstick knockback;
     - camera feel (vertical follow, speed pull-back);
     - routes with the new abilities: castle shortcuts, rooftops, mountain descent, halfpipe, river jumps.
     - All of these were checked only with simulated input. Values change only after the user's playtest and request.
5. **Gameplay content**: done; values provisional (collectible system with 46 spots and a cave rare reward, three Wasabi variants).
6. **Challenge framework**: done; values provisional (four difficulty presets, score and collection objectives, HUD, results, retry).
   - Remaining: `SE417_MainMenu` (Play, Difficulty, Settings, Quit) writing `ChallengeDifficultySelection`; river penalties.
7. **Polish and delivery**: environment art, lighting and audio (teammate); balance from playtests; the SE417 build (menu + arena only); report.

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

## Phase 1e — v04 Unity integration (2026-12-16, scene saved)

- **Backups:** Unity `../Blender/backups/Unity_SE417_before_v04_integration_20261216_041528/` (scene, `Settings/Arena`, `Art/Arena`); Blender `../Blender/backups/Temari_SE417_Arena_v04_before_ledge_fix_*.blend`.
- **Sync:** Blender export → Apply Blender Edits. Terrain, 608 transforms, 172 new objects under `Arena_BlenderEdits`, `Arena_Bridge_03/04` disabled (ford and shallows). A second apply reports 0 differences. No protected reference changed; existing materials, GUIDs and Unity components untouched.
  - Bridge fix: `CreateObject` used `??` on Unity components (fake null), so new objects got no MeshFilter. Replaced with explicit null checks.
- **Cave ledge fix (Blender v04, then re-synced):** the Unity sweep found the ledge blocked by cliff boulders, the cave's right wall and the river-bank rim. In `temari_se417_v04_layout.py`: shelf flat to 2.6 m, path moved 0.6–1.0 m away from the water, low cliff boulders pushed outward until the path keeps 1.6 m, the wall boulder in the cave mouth dropped, slabs every 1.5 m (continuous). Everything else in v04 is unchanged.
- **Mochi:** new prefab `Assets/Prefabs/Arena/Mochi_Arena.prefab` (a copy of the arena `Mochi_01`: `MochiBounce` + shared `PropSettings`, no new values). 13 instances in the scene group `Arena_V04_Mochi`, one on each `MochiPad_*` (castle 3, mountain 7, village well 1, zen 2; the earlier count of 11 left out two mountain pads). The placeholders are disabled, not deleted, so the sync keeps matching them. The Mochi Garden spiral stays static platforms (0.8 m steps, reachable with the jump).
- **Relocated** (Undo-able scene edits):
  - `Pickup_Nori` (42, 1.1, 35), buried 3.8 m in the mountain → (37, 1.1, 24), under the moved NE pavilion.
  - `Mochi_01` y 0 → 2.30 and `Mochi_02` 2.30 → 2.75: the castle mound now covers their old bases.
  - `Chopsticks_06` floated 2.9 m above the slope where the removed shortcut ramp was. It now sits on the slope, tilted to the ground normal, same yaw.
- **Validated (Unity MCP, edit mode):**
  - All 133 collidable new objects have a non-empty MeshCollider; the 26 `_NOCOL` objects (curtain, shrubs, daidai) have none.
  - Sori roofs: no bumps. The only normal jumps are the convex ridge crest (28°) and the gradual eave lip (≤ 8° per 0.2 m). Roof bridge, Dash Wave and ramps ≤ 15°.
  - Cave: a ball-sized sweep along the ledge has 0 blocked points (largest step 0.26 m); a flood fill from the far-bank meadow reaches the cave floor; roof 3.3 m above the ball. The curtain has no collider.
  - Boundary: in all 360 directions the ball meets a visible obstacle (rock, wall, shrub, cliff) before the invisible safety wall.
  - Mochi, protected objects and pickups: none buried or floating after the fixes.
- **Smoke test (Play Mode):** hearts 5, state Playing, timer frozen (free roam on), ball dropped on the castle-ledge mochi bounced repeatedly to 2.9 m (ball bottom 8.4 m, above the 7.3 m ninomaru). Console clean.
- **Not tested:** manual play; Ishigaki/Dash Waves, hill launch, Kame/Tsuru and roof jumps at speed; Level01/Level02 (not touched).

## Collaboration infrastructure (2026-12-16, autonomous session phase 2)

Teammate guide: [`SE417_ONBOARDING.md`](SE417_ONBOARDING.md). The teammate needs only Unity and Git.
- **Art Kit** (`Assets/Art/Arena/ArtKit/`, owned by the art side):
  - `ArenaMaterialMap`: Blender material → Unity material.
  - `ArenaTerrainSurface`: terrain layers with height and slope rules.
  - `ArenaEnvironment`: sky, ambient, fog and reflections, each with its own override toggle.
  - `SE417_Arena_PostProcess`: an empty profile.
  - `ArenaAmbience`: loops.
  - `Arena_Art.prefab` (Sun, PostFX, Audio, VFX, ReflectionProbes) is the only art object in the arena scene.
  - The scene's Directional Light moved into the prefab with identical settings, `SceneShadowRange` included. The look is unchanged.
- **Sandbox** `Assets/Scenes/SE417_ArtSandbox.unity`: the same `Arena_Art` prefab plus a read-only arena copy. The copy is rebuilt on open with gameplay scripts stripped, is never saved (`DontSave`), and the arena scene is not modified.
- **Non-destructive sync** (`ArenaBlenderBridge`):
  - A material-map entry always wins.
  - Otherwise a material set in Unity is kept; only empty slots and bridge placeholders are replaced.
  - Static and lightmap flags are set only when an object is first created.
  - After a terrain-height import, the surface rules repaint the splat automatically.
- **Terrain:** heights belong to the level owner (from Blender); the paint is generated from `ArenaTerrainSurface`. On a TerrainData conflict, take the level owner's version and re-apply the surface.
- **Guards:**
  - **Temari > SE417 > Role** (per machine) warns the art owner when they save `SE417_OpenArena`.
  - **Temari > SE417 > Check Project Setup** checks the Unity version, Art Kit, missing scripts, empty material slots and relative sync paths.
- **Git:**
  - `.gitattributes` adds the UnityYAMLMerge driver to Unity YAML files and marks binaries.
  - **Git LFS** applies only to new art binaries under `ArtKit/`, so existing files are not converted (checked: `git status` unchanged).
- **Validated (Unity MCP):**
  - Setup created all assets.
  - Applying the one-layer surface leaves the splat identical (diff 0). A two-layer test on a terrain copy painted all slopes over 45° and no flats under 20° (weights sum to 1).
  - Material merge: Unity material kept, empty slot filled, map wins.
  - Dry-run sync: 0 differences.
  - Sandbox opens; the preview has 8 groups and 0 scripts and is not written to the file (10 KB). Console clean.
  - The project check passes.
- Backup: `../Blender/backups/Unity_SE417_before_artkit_20261216_043533/`.
- Parts of this section are replaced by "Collaboration fixes" below (terrain paint, lighting, Git LFS, guards).

## Collaboration fixes (2026-12-16, after the readiness audit)

- **Unity MCP package:** pinned in `Packages/manifest.json` to commit `81542a7e86292b5c4c21b1782c5af23b567f45ce` (the working one; same hash as the lock). It is a Git URL, so every machine needs **Git for Windows on PATH**. GitHub Desktop's private Git is not enough. **Check Project Setup** now checks `git` and `git lfs`.
- **Material map:**
  - **Temari > SE417 > Art > Apply Material Map To Arena (level owner)** applies the map to every eligible renderer in the arena scene. Skipped:
    - the gameplay roots, `Arena_Art` and `Arena_Challenge`;
    - protected references and prefab instances.
  - It is Undo-able and reports each replacement.
  - **Rule (sync and command):**
    - A slot follows the map when its current material is a map source or a map target.
    - A material assigned by hand that is neither is a manual override and is kept.
    - Empty slots and bridge placeholders are always replaced.
- **Terrain ownership:**
  - `SE417_Arena_TerrainData.asset` (heights and paint) belongs to the user.
  - The teammate edits Terrain Layers and `ArenaTerrainSurface` profiles in `ArtKit/Terrain` and previews them with **Art > Preview Surface Profile In Sandbox**. The sandbox terrain uses an in-memory copy (`DontSave`) of the TerrainData.
  - Only the user runs **Art > Apply Surface Profile To Arena Terrain (level owner)**. It uses the selected profile, otherwise the default.
- **Guards (Role = Art):**
  - `ArenaOwnershipGuard` removes the arena scene, its lighting folder and the TerrainData from every save, and logs it.
  - The level-owner tools refuse to run.
  - A bake started in the arena scene is cancelled.
- **Lighting:**
  - The teammate works only in the Art Kit, `Arena_Art` and the sandbox. Sandbox bake output (`Assets/Scenes/SE417_ArtSandbox/`) is git-ignored.
  - The arena bake and integration are the user's. Its output folder `Assets/Scenes/SE417_OpenArena/` goes through LFS; its `.meta` files stay text.
- **Git attributes:**
  - `Assets/Art/Arena/Greybox/*.asset` (TerrainData) is LFS and binary. It was matched by the YAML merge rule before.
  - `BlenderEdits/Meshes/*.asset` are not diffed or merged; the user regenerates them.
  - The `.mat` and other YAML files keep UnityYAMLMerge.
- **Wasabi visuals:**
  - `WasabiVariant.visualPrefabOverride` was removed. Visuals are `WasabiVisualProfile` assets (`ArtKit/Wasabi/WasabiVisual_<Variant>.asset`: model prefab, scale, material overrides per slot), linked to variants by `ArenaWasabiVisuals` on `Arena_Art`.
  - `ChallengeWasabiSpawn` applies the profile after spawning. The model's scripts, colliders and Rigidbodies are removed, so gameplay is unchanged.
  - The profiles were created empty (**Art > Setup Wasabi Visual Profiles (level owner, once)**).
- **Shared fonts:** the four `Assets/Art/UI/Fonts` SDF assets are dynamic, so Play Mode used to add glyphs and dirty them.
  - **Temari > Fonts > Prewarm Shared Font Atlases** adds, once:
    - ASCII;
    - common symbols;
    - every character in scene and prefab texts;
    - the non-ASCII characters in script strings.
  - It was run once: +66…+114 glyphs per font. About 10 symbols are not in the fonts.
  - `FontAtlasPrewarm` warns in the Console if a font still grows during Play Mode. Rendering is unchanged (still dynamic).
- **Machine-specific sync state:** `lastExport` and `lastImport` moved from `ArenaBlenderSync.asset` to `UserSettings/Temari_SE417_BlenderSync.json` (git-ignored). Use **Blender > Show Last Sync (this machine)** to see them. The asset changes only when the generator lock changes.
- **Terrain height range:**
  - The terrain was 40 m high (base −8 m, ceiling 32 m) and v04 reached 31.9 m. The height is now 56 m (ceiling 48 m), and `ArenaLayout.terrainHeight` follows it.
  - The heights were rescaled; the worst world-height change is 0.73 mm.
  - When an import would clip:
    - **Apply** extends the range automatically (16 m headroom).
    - The dry run reports the clipped points.
    - **Terrain > Fit Height Range (level owner)** extends it by hand.
  - The comparison uses representable heights, so out-of-range points are no longer reported as changed on every run.
- **Validated (Unity MCP):**
  - Compile clean; the package resolves to the pinned hash.
  - **Terrain:** v04 dry run 0 changes after the rescale; one apply absorbed mm-level quantization, then 0. A temporary +20 m bump (peak 51.9 m):
    - the dry run reported 5 clamped points;
    - Apply extended the range to 76 m without clipping;
    - the recheck showed 0.
    - The TerrainData and layout were restored (checksums match).
  - **Material map:** 18 roof renderers, one assigned by hand.
    - The command changed 17, and a second run changed 0.
    - A real v04 sync kept the hand-assigned material and the 17 mapped ones.
    - Restored.
  - **Wasabi:** a test material in all three profiles showed on all 4 spawned wasabis in Play Mode. Their brains and colliders were intact. Restored.
  - **Sandbox:**
    - The preview terrain is a non-persistent copy.
    - A two-layer test profile painted it.
    - The arena TerrainData was unchanged.
  - **Role = Art:**
    - Applying to the arena terrain refused.
    - `RequireLevelOwner` refused with a dialog.
    - Saving the dirtied TerrainData was blocked (file unchanged).
    - The role was restored.
  - **Fonts:** Play Mode in the arena (~4 s) and in Level01 (~8 s) left every font file unchanged. Console clean.
  - **Project check:** all ✓.
  - **Level01 Play Mode:** state Playing, Console clean.
- **Not tested:**
  - A bake cancel with Role = Art (code only).
  - A second machine (a clone without Git on PATH, the LFS checkout of the TerrainData).
- **Commit notes:**
  - The four font assets carry a one-time prewarm change: commit it once.
  - The TerrainData will be committed as an LFS object, so both machines need `git lfs install`.
- Backup: `../Blender/backups/Unity_SE417_before_collab_fixes_20261216_195754/`.

## Movement mechanics (2026-12-16, autonomous session phase 3)

Challenge Mode only. The user's tuned `TemariSettings_Arena` and `RiceBallPhysics_Arena` values are unchanged.
- **`AerialAbilitySettings`** (`Assets/Settings/Arena/AerialAbilities_Arena.asset`) is assigned only to the arena Temari (`TemariController` → Aerial Abilities). When the field is empty or `enabled` is off, the behaviour is the original, so Level01, Level02 and Adventure are unaffected.
- **Double jump:** `airJumps` 1, `airJumpHeight` 1.6 m from the take-off point.
  - The vertical speed is raised to the jump speed; it is never added, so a faster rise is kept.
  - The horizontal speed keeps its size and turns toward the input by `airJumpRedirect` 0.6.
  - It opens 0.1 s after leaving the ground. Close to the ground (0.6 m while falling) the press is kept as a buffered ground jump, so landing jumps don't waste the charge.
  - The coyote-time jump is still a ground jump. Inside steam it is disabled.
- **Air dash:** `airDashes` 1, 4 m in 0.16 s, holds height (`airDashVerticalSpeed` 0), keeps 55 % of the dash speed at the end, own cooldown 0.3 s. The ground dash and its 1.8 s cooldown are unchanged.
- **Resets:** charges come back on landing and on a mochi bounce (`resetOnMochiBounce`), which allows mochi chains. Wasabi knockback does not reset them.
- **Caps:** while airborne and not dashing, horizontal speed is capped at 24 m/s and rise speed at 20 m/s, so speed cannot pile up.
- **Events and HUD hooks:** `AirJumped`, `AirDashed`, `AirAbilitiesRestored`; `AirJumpsLeft`, `AirDashesLeft`, `MaxAirJumps`, `MaxAirDashes`.
- **Camera** (arena only, through `TemariCamera.ConfigureFollow()`, values in `ArenaPlayer.asset`):
  - Vertical follow is smoothed separately (0.14 s, at most 1.6 m behind), so double jumps and mochi bounces don't jerk the view.
  - At speed the camera pulls back up to 1.4 m (from 9 m/s, full at 20 m/s).
  - Not calling it leaves Level01 and Level02 as before.
- **Validated (Unity MCP, simulated input, Play Mode):**
  - Ground jump 1.98 m; air jump +1.53 m at the apex. A third press was ignored. Charges came back after landing.
  - Air dash covered 4.3 m with −0.08 m height change. A second air dash in the same flight was refused.
  - A press 0.35 m above the ground became a ground jump and the air charge was kept.
  - After using both charges above `Mochi_Castle_Ledge`, the mochi bounce (9.7 m/s) restored them.
  - The highest reachable point is about 12 m above the terrain (mochi plus air jump); the safety wall is 32 m, so the arena can't be left.
  - Level01: no abilities (field empty), ground jump 0.96 m, Console clean.
- **Not tested:** manual feel with the keyboard, camera feel, and the castle shortcuts, rooftops, mountain descent, halfpipe, mochi routes and river jumps with the new abilities. No geometry was changed for them; the layout already works with a single jump plus mochi.

### Jump arc refinement (2026-12-16, values temporary, for manual tuning)

- **Audit (old arena values):**
  - Rise gravity ×1.6, fall ×2.2, released jump ×2.5, max fall speed 30 m/s.
  - The scale jumped at the apex in one physics step (15.7 → 21.6 m/s²), and also when a ball rolled off a crest. This was the "pulled down" feel.
  - Releasing the jump key applied ×2.5 instantly.
  - The camera's vertical lag was hard-clamped at 1.6 m.
- **New shared hooks** (`RiceBallPhysicsSettings`, "Yumuşak yay"; default 0 = original behaviour, so Level01 is unchanged):
  - `apexBlendSpeed`: the rise and fall scales blend inside a ±m/s band around the apex.
  - `apexGravityScale`: the gravity scale at the apex.
  - `fallGravityRampTime`: the fall scale ramps up over time.
  - `jumpReleaseBlendTime`: the release scale eases in.
  - `LaunchSpeedFor` accounts for the band, so the jump, air-jump and mochi apex heights stay the same.
- **Camera** (`ArenaPlayerSettings`; `TemariCamera.ConfigureVerticalFollow`, arena only):
  - `cameraFallSmoothTime` 0.1 s, so a falling ball does not sink to the bottom of the screen.
  - `cameraSoftVerticalLimit`: the lag approaches its limit with tanh instead of a hard clamp.
- **New arena values** (`RiceBallPhysics_Arena`):

  | Setting | Old | New |
  |---|---|---|
  | rise | 1.6 | 1.35 |
  | free rise | 1.25 | 1.1 |
  | fall | 2.2 | 1.75 |
  | release | 2.5 | 2.1 |
  | max fall speed | 30 | 26 |
  | apex band | – | 2.2 m/s |
  | apex scale | – | 1.0 |
  | fall ramp | – | 0.2 s |
  | release blend | – | 0.08 s |

  Ground movement, adhesion, the air controls and the aerial abilities are unchanged.
- **Simulation** (the game's own gravity function, 50 Hz, 2 m jump):

  | | Old | New |
  |---|---|---|
  | Apex | 1.93 m | 1.93 m |
  | Airtime | 0.94 s | 1.10 s |
  | Landing speed | 9.3 m/s | 8.1 m/s |
  | Largest gravity change in one step | 5.9 m/s² | 1.5 m/s² |
  | 6 m drop | 0.74 s | 0.88 s |
- **Play Mode check (Unity MCP, simulated input):**
  - Standing jump: apex 1.96 m, landing 8.0 m/s; `LaunchSpeedFor(2)` 7.25 m/s matches the simulation.
  - Console clean. Level01's asset keeps all hooks at 0.
- **Not tested:** manual feel, mochi chains, air jump and air dash timing, kickers, and the camera feel.
- Backup: `../Blender/backups/Unity_SE417_before_jump_arc_20261216_201551/`.

### Sticky rice soft body (2026-12-16, values temporary, for manual tuning)

The soft body now reads as a mass of sticky cooked rice rather than an elastic sphere.

- **Scope:**
  - This is an extension of `TemariSoftBody`; nothing was rebuilt.
  - It is turned on by `SoftBodySettings.riceMass`, which is on only in `SoftBodySettings_Arena.asset`. It is off by default, so Level01's `SoftBodySettings.asset` keeps the original code path.
  - It is visual only. Rigidbody, collider, movement, jump height and momentum are unchanged.
- **What changes when `riceMass` is on:**
  - **Persistent bottom compression:** `restCompression` is added to the contact flatten. It does not fade with speed.
  - **Local impacts:** the uniform ellipsoid squash is replaced by up to 4 local dents.
    - Each dent follows the contact normal, turned toward the impact direction (`impactDirectionBlend`).
    - The contact side stays in place while the mass settles toward it and spreads sideways. The upper part moves as a whole, so its silhouette stays round.
    - Walls make their own dents.
    - A dent rises over `impactAttackTime` and recovers over `impactRecoveryTime` without oscillating.
  - **Grains:**
    - The 760 grain islands of the rice mesh (sub-meshes 1–3; sub-mesh 0 is the core) flatten along the compression direction and spread sideways near the contact (`grainSquash`, `grainSpread`, `grainResponse`).
    - Each grain recovers with its own delay (`grainRecoveryTime` × (1 + `grainRecoveryJitter` × random)). Grains squashed at the bottom are carried up as the ball rolls and open slowly.
    - Each grain deforms around its own centre, so no gaps open.
  - **Organic stretch:**
    - The leading side stretches more than the trailing side (`stretchAsymmetry`).
    - The stretch varies smoothly across the surface with a low-frequency noise fixed to the ball (`organicStretch`). Grains use the noise value at their centre, so they stay whole.
  - **Toppings:** they use the same smooth field as the rice, so they stay on the surface. The ground-plane flatten is the original one.
- **Inspector:** `SoftBodySettings_Arena` → the headers "Pirinç kütlesi", "Pirinç taneleri" and "Organik uzama".
- **Brief validation (Unity MCP, arena Play Mode, simulated input, toppings shown temporarily):**
  - **At rest:** the top drops 6.0 cm, the bottom rises 1.2 cm, and the width is unchanged (ball scale 1.46, visual radius 0.76 m).
  - **Rolling at 13 m/s:** stretch 0.12.
  - **Landing:** the peak dent is 0.13. The top drops at most 15 cm and comes back without overshoot in about 0.4 s.
  - **Dash:** stretch 0.11.
  - **Bounds:** the largest vertex displacement is 0.21 m. The collider radius and mass are unchanged.
  - **Topping attachment, measured against grain centres during a standing jump:**

    | | Upper surface | Side touching the ground |
    |---|---|---|
    | Original mode | 0.57 cm | 4.4 cm |
    | Rice mode | 0.66 cm | 5.3 cm |

    The ground-side value comes from the existing ground-plane flatten in both modes.
  - **Cost (editor):** 2.07 ms per frame, against 1.34 ms for the original path.
  - **Visual:** close-ups at rest show flattened, spread grains at the contact, no gaps and no clipping. The Console is clean.
  - **Level01 regression:** `riceMass` is off and the original ellipsoid squash runs. The Console is clean.
- **Not tested:**
  - Manual feel with keyboard input.
  - Wall impacts in isolation.
  - Soy coating together with rice mode (the soy sauce bowl exists only in Level01).
  - High speeds: at 13 m/s most grains still show a little residual squash.
- **Tuning hints:**
  - Lower `restCompression` if the resting squash looks heavy.
  - Shorten `grainRecoveryTime` or `grainResponse` if rolling looks too uniformly flattened.
  - Lower `impactRecoveryTime` for a firmer ball.
- **Backup:** `../Blender/backups/Unity_SE417_before_rice_softbody_20261216_232315/`.

### Sticky rice lattice v2 (2026-12-17, approved by the user)

v1 still read as an ellipsoid on repeated jumps: its `AxisScale` stretch (including the vertical air stretch) scaled the whole ball. v2 replaces that path with a stateful volumetric field.

- **Approval (user, 2026-12-17):** the appearance is approved.
  - The implementation (`TemariSoftBodyLattice.cs` and the lattice path in `TemariSoftBody.cs`) and the `SoftBodySettings_Arena` values listed below are kept exactly. Do not change them without the user's request.
  - It stays Challenge-only. Do not turn `riceMass` or `riceLattice` on in Adventure Mode (Level01's `SoftBodySettings.asset`, Level02) until the user asks.
  - v1 (`riceLattice` off) and the original path (`riceMass` off) stay as fallbacks.

- **Scope and fallback:**
  - On when `riceMass` **and** `riceLattice` are on. Only `SoftBodySettings_Arena` has both on.
  - `riceLattice` off → the v1 rice path. `riceMass` off → the original path. Level01 is unchanged and was checked.
  - Visual only. Rigidbody, colliders and movement are unchanged; the lattice only reads contacts and velocity.
  - Code: `TemariSoftBodyLattice.cs` (partial class of `TemariSoftBody`). v1 code and the original `Apply()` are untouched.
- **Architecture:**
  - **No global scaling.** The lattice path applies no ellipsoid or axis scale anywhere.
  - **Lattice:** 162 nodes (subdivision-2 icosphere) fixed to the ball. Each node has an offset, a velocity, a plastic memory, a compression value and an adhesion anchor. Overdamped springs run in 1/120 s substeps.
  - **Inertia from Δv:** an impact makes the leading side lag (the mass keeps travelling into the ground; `inertia`). A launch makes the trailing side lag (`launchInertia`). Δv is measured against gravity, so free fall causes no deformation.
  - **Per substep:**
    - cohesion between neighbours;
    - volume correction along normals, biased to the lower sides when grounded (`lowerSpreadBias`), so a crushed top bulges the lower body sideways;
    - contact planes from real collision points, so the surface flattens only where it touches;
    - ground adhesion: bottom nodes stay anchored briefly at takeoff and release late (`adhesion*`).
  - **Viscoelastic memory:** part of each deformation is kept as plastic memory (`residualAmount`). It builds over `residualAttackTime` and fades over `residualRecoveryTime`, so a landing leaves a short, subtle residual sag.
  - **Rest sag** (`restSag`, `sagReach`) and small velocity-trailing tails (`airTail`, `rollTail`, `dashTail`) replace the old axis stretch.
  - **Grains:** the 760 grain islands are carried by the field at their centre, tilted with the local surface (`grainTilt`), twisted (`grainTwist`) and squashed or spread by a viscoelastic per-grain state driven by local compression (`grainCompressionRef`). They move as rigid-ish grains, not as scaled copies.
  - **Other vertices and toppings:** skinned to the 6 nearest nodes, so toppings stay on the surface.
- **Inspector:** `SoftBodySettings_Arena` → header "Pirinç kafesi v2". Approved arena values: `inertia` 1.3, `launchInertia` 0.4, `restSag` 0.1, `cohesion` 0.12, `latticeDamping` 1.1, `volumeStiffness` 0.6, `maxOffset` 0.42, `airTail` 0.01, `grainCompressionRef` 0.06. The rest are the code defaults.
- **Visual validation (Unity MCP, arena Play Mode, simulated input):** close-up contact sheets in `Library/ClaudeCaptures/rice_v2d/` (`1_rest`, `2_roll`, `3_jumps`, `4_land`, `5_dash`, `6_toppings`). A red circle marks the undeformed radius. Visual radius R = 75.6 cm.

  | Case | Top / bottom / width change | What the sheet shows |
  |---|---|---|
  | Rest | −13 / +3 / +3 cm | Sagging, slightly pear-shaped mass with a heavier lower body. |
  | Landing (3 m drop) | peak −19 / +3 / +5 cm, settles to −13 cm in ~0.3 s | Flat-topped crush and side bulge, then a slow settle with no bounce or wobble. |
  | Repeated jumps | top −15…+5, width −9…+4 cm, different each jump | Irregular silhouettes; no repeated ellipsoid. Short lag at takeoff. |
  | Dash | width −12…+5 cm | Front compresses, then the mass catches up. |
  | Toppings | — | Shrimp, avocado and nori stay attached at rest, during a jump and after a drop. |

- **Cost (editor):** 2.87 ms per `ApplyLattice` call (v1 2.07 ms, original 1.34 ms).
- **Level01 regression:** `riceMass` and `riceLattice` are off, the lattice is not built, movement works and the Console is clean.
- **Not tested:**
  - Manual feel with keyboard input.
  - Wall impacts in isolation.
  - Steep slopes.
  - Long sessions (memory build-up).
  - A build: the cost was measured only in the editor.
- **Tuning hints:**
  - Weak landing crush → raise `inertia`.
  - Too saggy at rest → lower `restSag`.
  - Not enough side bulge → raise `volumeStiffness` or `lowerSpreadBias`.
  - Too much lingering shape → shorten `residualRecoveryTime` or lower `residualAmount`.
  - Too much takeoff lag → lower `adhesionStrength`.
- **Backup:** `../Blender/backups/Unity_SE417_before_rice_lattice_20261217_001755/`.

### Lattice contact spreading (2026-12-17, values temporary, awaiting the user's playtest)

This works on top of the landing and takeoff response below, which is kept as it is. It is visual only and arena-only. Every new field in `SoftBodySettings` (header "Kafes temas yayılması") defaults to off, so the shape stays exactly as before unless the arena asset turns it on.
- **Contact surfaces are tracked separately.** The ground and each wall get their own entry (up to 4, matched by normal), so ground and wall can deform at the same time without collapsing the whole ball.
  - On contact, part of the effect (`contactInstant`) appears at once. The rest builds up over `contactConformTime` while contact lasts.
  - When contact ends, the effect peels off over `contactPeelTime`. The shape memory (`nodeMem`) keeps the imprint.
  - Above `contactRollSpeed` along the surface the effect fades out, so rolling looks the same.
- **Per surface, only inside a band of `contactReach`·R from the surface, and only on the side facing it:**
  - `contactConformity`: nodes near the surface are pulled onto it, so the contact patch widens.
  - `contactSpread`: compressed rice moves sideways along the surface. That is horizontal on the ground and along the wall plane on a wall, which forms a soft bulge around the patch. The rest of the ball stays round.
  - Both act on the lattice goal, so the existing springs, cohesion and contact projection apply. That prevents penetration, detached grains and slime-like flow.
- **Adhesion:**
  - `contactAdhesionGain`: ground adhesion grows with sustained contact.
  - `contactWallAdhesion`: walls also anchor nodes, at this fraction of ground adhesion.
  - `contactSoftRelease`: grains peel off gradually instead of snapping.
- **Arena values:**

  | Setting | Value |
  |---|---|
  | contactSpread | 0.12 |
  | contactConformity | 0.7 |
  | contactReach | 0.3 |
  | contactInstant | 0.4 |
  | contactConformTime | 0.8 s |
  | contactPeelTime | 0.35 s |
  | contactRollSpeed | 2 m/s |
  | contactAdhesionGain | 0.6 |
  | contactWallAdhesion | 0.5 |
  | contactSoftRelease | 0.6 |

- **Check (Unity MCP, arena Play Mode, temporary test wall not saved).** "Patch" means the radius of the nodes within 1.5 cm of the surface. "Without contact spreading" uses a clone of the arena settings with the contact fields set to 0, measured in the same session.

  | Case | Without contact spreading | New |
  |---|---|---|
  | Resting top / bottom / width | −12 / +2 / +3 cm | −12 / +1 / +2 cm |
  | Resting ground patch | 26 cm | 35 cm at 0.15 s, 40 cm at 2 s (grows with sustained contact) |
  | Wall + ground at once | — | Wall patch 40 cm and ground patch 40 cm; wall side flattened by 4 cm; top unchanged |
  | After the wall is removed | — | The wall side is round again within about 0.2 s |
  | 3 m drop | −25 / width +7 cm (previous run) | −24 / width +6 cm; landing response unchanged |
  | Rolling at 7 m/s, patch | 21 cm | 23 cm |

  - Close-ups: `Library/ClaudeCaptures/rice_v2f/` (`1_corner_ground_wall.png`, `2_ground_rest_low.png`).
  - Console clean.
  - The rolling fade was strengthened after the rest, wall and peel measurements. Those cases involve almost no sliding speed, so the change should not affect them, but they were not measured again.
- **Not tested:** manual feel; slopes; moving platforms; wall adhesion while sliding down a wall; mochi; Level01 (all fields default to off there; checked by reading the code).
- **Tuning hints:**
  - Wider contact patch → `contactConformity`, `contactReach`.
  - Stronger side bulge → `contactSpread`.
  - Faster or slower imprint → `contactInstant`, `contactConformTime`.
  - Longer imprint after contact ends → `contactPeelTime`.
  - Rolling looks flat → lower `contactRollSpeed`.
  - To turn it all off: set `contactSpread`, `contactConformity`, `contactAdhesionGain` and `contactWallAdhesion` to 0.
- **Backup of the state before this change:** `../Blender/backups/Unity_SE417_before_lattice_contact_20261217_041153/`.

### Lattice landing and takeoff response (2026-12-17, values temporary, awaiting the user's playtest)

The approved v2 resting shape, grains, rolling and movement physics are unchanged. All new fields in `SoftBodySettings` default to the approved v2 behaviour; only `SoftBodySettings_Arena` sets them. Visual only.
- **Audit (why landing felt like a rigid core):**
  - The impact kick reached only the upper nodes: lag = height², so the top got 1, the equator 0.25 and the bottom 0. The collider stopped the centre at once, the base stayed put and only the top sank over ~60 ms. The bulge stayed small (+5 cm).
  - At takeoff, the adhesion pull weakened with speed (÷(1 + 0.12·v)). It ended at `adhesionTime` 0.12 s and let go at full tension, so the lower mass lagged only 3–5 cm.
- **Changes in `TemariSoftBodyLattice.cs`** (header "Kafes iniş" / "Kafes kalkış"):
  - **Landing** fires only after ≥ 0.06 s in the air, on a ground contact, at ≥ `landingMinSpeed`. Bumps and rolling never trigger it.
    - `landingMassCarry`: the whole mass keeps moving into the contact. The base spreads on the contact plane and volume correction pushes the sides out.
    - `landingBulge`: an outward push on the lower sides.
    - `landingUpperShare` / `landingUpperDelay`: part of the top kick arrives over a short delay, so the upper grains collapse after the base (grain inertia).
    - `landingSoftTime` with `landingStiffnessScale` / `landingDampingScale` / `landingMemoryAttackScale`: right after landing the lattice is softer and more damped (deeper, viscous collapse with no jelly bounce). The memory builds faster, so repeated jumps keep the impact shape. Everything blends back to the approved values within `landingSoftTime`.
  - **Takeoff** fires on a clear upward Δv (≥ `takeoffMinSpeed`) while in contact: jumps and mochi. Dash, boost and rolling never trigger it.
    - `takeoffInertia`: the lower mass lags behind.
    - `takeoffClingTime`, `takeoffAdhesionScale` and `takeoffReachScale`: the bottom nodes stay anchored longer and stronger. The pull does not fade with speed.
    - `takeoffSoftRelease`: the pull fades out near the break distance, so the grains peel off without a rubber snap.
- **Arena values:**

  | Setting | Value |
  |---|---|
  | landingMassCarry | 0.25 |
  | landingBulge | 0.3 |
  | landingUpperShare / delay | 0.35 / 0.05 s |
  | landingSoftTime | 0.35 s |
  | landingStiffnessScale / DampingScale / MemoryAttackScale | 0.6 / 1.35 / 0.75 |
  | landingMinSpeed | 2 m/s |
  | takeoffInertia | 0.6 |
  | takeoffClingTime | 0.12 s |
  | takeoffAdhesionScale / ReachScale | 1.8 / 1.6 |
  | takeoffSoftRelease | 0.8 |
  | takeoffMinSpeed | 2.5 m/s |

- **Check (Unity MCP, arena Play Mode, simulated input).** Lattice node extremes are given as top / bottom / width change in cm. The approved v2 baseline was measured in the same session with a neutral clone of the settings.

  | Case | Approved v2 | New |
  |---|---|---|
  | 3 m drop, peak | −20 / +2 / +5 | −25 / +1 / +7; the compression is already visible on the contact frame |
  | Settle after the drop | −13 at ~0.5 s | Monotonic, no bounce; −13 / +2 / +3 by ~1.5 s |
  | Repeated jump landings | −15…−16 / +3…+4 | −19…−20 / +5 |
  | Takeoff, lower-mass lag | −3…−5, released by ~0.3 s | −5…−7, held ~0.15 s longer and released gradually |
  | Rest after the final landing | −13 / +2 / +3 | −13 / +2 / +3 (identical) |

  - Close-ups: `Library/ClaudeCaptures/rice_v2e/1_landing_peak.png` (flattened top, wide spread base) and `2_takeoff.png`.
  - At 0.05 s after takeoff the ball is already well off the ground, so the cling is short and subtle on screen.
  - Console clean.
- **Not tested:** manual feel; mochi takeoffs; air jump and air dash landings; slopes and wall impacts; Level01 (all fields default there; checked by reading the code).
- **Tuning hints:**
  - Harder or softer whole-mass collapse → `landingMassCarry`.
  - More side spread → `landingBulge`.
  - Slower, heavier collapse → lower `landingStiffnessScale`.
  - Longer cling at takeoff → `takeoffClingTime`, `takeoffReachScale`.
  - A visible snap at release → raise `takeoffSoftRelease`.
  - To return to the approved v2 exactly: set `landingMassCarry`, `landingBulge`, `landingUpperShare`, `landingSoftTime`, `takeoffInertia` and `takeoffClingTime` to 0.
- **Backup of the approved state:** `../Blender/backups/Unity_SE417_before_lattice_landing_20261217_035507/` (`SoftBodySettings_Arena.asset`, `SoftBodySettings.cs`, `TemariSoftBody.cs`, `TemariSoftBodyLattice.cs`).

### Smooth steering and air dash exit (2026-12-17, values temporary, for manual tuning)

Challenge only. New fields default to the previous behaviour; only `RiceBallPhysics_Arena` and `AerialAbilities_Arena` turn them on. Level01 (`arcadeControl` off, no aerial abilities) and Level02 are unchanged. Jump arc, the other tuned values and rice lattice v2 are untouched.
- **Ground steering — cause:** the arcade path rotated the velocity at a fixed rate (300°/s at 9 m/s), and keyboard input jumps instantly from W to W+D. So the heading snapped 45° in ~0.15 s and stopped dead on the diagonal. Level01 turns with a force plus `lateralGrip` (6 m/s²), which gives curved paths; that was the reference.
- **Fix** (`RiceBallPhysicsSettings` → "Yumuşak yönlendirme (SE417, arcade)", `smoothSteering`):
  - Input smoothing: the movement input direction turns toward the keys at `inputTurnRate`. Its magnitude rises over `inputRiseTime` and falls over `inputReleaseTime`. A reverse press (past `reverseAngle`) and the first press from rest switch at once. Dash, boost and the air jump still use the raw input.
  - Speed-dependent turning: the turn rate is also limited by `steerLateralAccel / speed`, so arcs widen with speed (radius ≈ v²/a). The air uses `airSteerLateralAccel`.
  - Settle: within `steerEaseAngle` of the target the turn rate eases (down to `steerEaseMinRate`), so the heading settles without locking.
  - Release: while the input fades, braking ramps in with it, toward `cap × input`.
  - Speed is kept through turns (the existing `turnSpeedLoss`); there is no added slip or drift.
- **Air dash exit — cause:** at the end of the dash, 25 m/s dropped to 13.75 m/s in one step (`airDashExitKeep` 0.55). The rest decayed with the ground value 0.1 s, and gravity came back at full strength.
- **Fix** (`AerialAbilitySettings` → "Hava dash'i çıkışı"; 0 / 1 = previous behaviour):
  - `airDashExitKeep` 1, as in the approved ground dash exit (`dashExitSpeedKeep` 1).
  - `airDashExitDecayTime`: the over-speed decays to the normal airborne cap, including boost when `boostInAir` is on. `airDashExitDecayRamp` eases the decay in.
  - `airDashExitSteerScale`: air steering is reduced while over speed and comes back as the speed drops.
  - `airDashGravityBlendTime`: gravity fades back in after the level dash.
  - The 24 m/s air cap does not clip the exit (it can't exceed the dash speed and only decays). Air jump, knockback, mochi, landing and a new dash cancel the gravity blend.
- **Exploit limits:** air dash charges and cooldown are unchanged. During the exit the speed only decays. Steering and acceleration never add speed above the cap. The air speed caps still apply outside the dash exit. One air dash now carries further, about 3–4 m more than before (~6 m of over-speed travel at these values). Check the route gaps during the playtest; lower `airDashExitDecayTime` or `airDashExitKeep` if it is too far.
- **Arena values:**

  | Setting | Value |
  |---|---|
  | inputTurnRate | 540°/s |
  | input rise / release | 0.06 / 0.12 s |
  | steerLateralAccel | 28 m/s² (≈178°/s at 9 m/s, ≈123°/s at 13 m/s boost) |
  | airSteerLateralAccel | 30 m/s² |
  | steerEaseAngle / min rate | 15° / 0.25 |
  | airDashExitKeep | 0.55 → 1 |
  | airDashExitDecayTime / ramp | 0.2 / 0.06 s |
  | airDashExitSteerScale | 0.5 |
  | airDashGravityBlendTime | 0.1 s |

- **Short check (Unity MCP, simulated input, Play Mode, editor unfocused so timings are coarse):**
  - W at 9 m/s, then W+D: the heading reached 19° after 0.11 s, 40° after 0.26 s and 44° after 0.37 s, with no overshoot. Speed stayed at 8.9–9.8 m/s.
  - Air dash at 9 m/s: 25 m/s during the dash. Exit: 23.5 → 20.9 → 16.9 → 12.9 → 10.6 → 9.2 m/s over about 0.6 s, with no step. Vertical speed went from −0.1 to −2.0 m/s within 0.2 s after the dash.
  - Console clean.
- **Not tested:** key release on flat ground (the test spot sloped), ground-dash turning (now also limited by the lateral acceleration), jump → double jump → air dash → mochi chains, Level01 (the new paths are off there; checked by reading the code), and the manual keyboard feel.

### Sakura River rice staining (2026-12-17, values temporary)

The movement and rice lattice refinements were accepted by the user on 2026-12-17 and stay unchanged. Further softness tuning is deferred.

Staining is visual only and arena-only. It does not change river geometry, the water's appearance, movement physics, lattice deformation or the Level01 soy sauce. There are no river penalties yet.
- **Reuse:** it follows Level01's `TemariSoyCoating` approach.
  - Each rice grain (a connected group of vertices) is tracked on its own.
  - Stain and wetness are written to vertex colours (R = 1 − stain, G = 1 − wet) and drawn by the existing `Temari/RiceSoyCoat` shader, with a pink tint in place of brown.
  - The vertex colours sit on the soft body's own mesh copy, so a stain stays on its grain through lattice deformation and rolling.
  - The Level01 soy scripts, settings and shader are not changed.
- **Components:**
  - `TemariRiverStain` (`Assets/Scripts/Arena`) and its settings `RiverStainSettings`, with values in `Assets/Settings/Arena/RiverStain_Arena.asset`.
  - `ArenaPlayer` adds the component at the start of play, when `ArenaPlayerSettings.riverStain` is assigned. The scene was not edited.
  - Water surfaces are the scene's `LiquidSurface` renderers (`Arena_River_Surface`).
  - A grain stains when its lowest point, read from the deformed mesh, goes `contactDepth` below the water plane inside the surface bounds. Terrain covers the plane outside the river, so only river contact counts.
- **Behaviour:**
  - Staining builds up the longer the ball stays in the water, plus a bit on every new entry (`stainPerDip`, `stainPerSecond`).
  - After leaving the water each grain starts fading after its own random delay. Wet gloss goes first (`wetFadeFraction`), then the colour, and the rice is back to its original colour within `fadeSeconds`.
  - Re-entry refreshes the stain.
  - Only the rice renderer's materials are replaced, so topping colours stay as they are.
- **Inspector values** (`RiverStain_Arena`):

  | Setting | Value |
  |---|---|
  | tint | (0.96, 0.62, 0.72) |
  | intensity | 0.55 |
  | stainGloss | 0.3 |
  | wetGloss | 0.7 |
  | wetDarken | 0.12 |
  | wetFadeFraction | 0.4 |
  | stainPerDip / stainPerSecond | 0.3 / 0.5 |
  | fadeSeconds | 15 |
  | fadeVariation | 0.4 |
  | contactDepth | 0.02 m |
  | updateHz | 20 |

  Changes made in Play Mode reach the material within 0.5 s (editor only).
- **Check (Unity MCP, arena Play Mode, simulated rolling at 3.5 m/s through the river near (−16, −66), then teleported onto the bank):**

  | Moment | Coverage |
  |---|---|
  | In the water after 2 s | 0.70 |
  | 5 s after leaving | 0.57 |
  | 10 s after leaving | 0.13 |
  | 15.3 s after leaving | 0.00 |
  | 0.6 s after re-entry | 0.33 |

  - Only the rice renderer has the river materials; the 8 topping and other materials are unchanged.
  - Console clean.
  - Close-up: `Library/ClaudeCaptures/river_stain/1_exit_0.3s.png` shows soft pink grains with a light wet gloss.
- **Not tested:** manual play, look under the game camera with final lighting, waterfall and pond edges, the soy and river stains together (the arena has no soy).

## Gameplay content (2026-12-16, autonomous session phase 4)

Values are provisional. Setup: **Temari > SE417 > Setup Challenge Content (level owner, once)**. It never overwrites existing assets, and if `Arena_Challenge` already exists it leaves the scene alone, so hand placement is kept. Backup: `../Blender/backups/Unity_SE417_before_challenge_*/`.
- **Audit:**
  - Ingredient models: `Pickup_Nori`, `Pickup_Avocado` and `PickupShrimp` (`FleeingShrimp`) stay as the order and are unchanged.
  - Chopsticks, the rice projectile and the mochi are unchanged.
  - There are no separate senbei or mochi pickup models (those exist only inside the Level01 FBX), so the new collectibles use placeholder shapes until models arrive.
- **Collectible system:**
  - `CollectibleDefinition` (value, rarity, first-find bonus, rare-reward flag, optional model, placeholder shape and colour, size, glow).
  - `ChallengeCollectible` (region, min and max difficulty); it raises `ChallengeCollectible.Collected`. The visual and trigger are built at runtime.
- **Definitions** (`Assets/Data/Arena/Collectibles/`):

  | Definition | Rarity | Points | First-find bonus | Placement | Light |
  |---|---|---|---|---|---|
  | Sakura Petal | Common | 10 | — | 27 trail and flow spots | no |
  | Golden Senbei | Uncommon | 25 | +20 | 11 explore spots | no |
  | Star Mochi | Rare | 60 | +40 | 7 mastery spots (keep roofs, summit, Hōrai peak, Mochi Garden) | yes |
  | Kin-Temari | Legendary, rare reward | 250 | — | 1, in the waterfall cave | yes |

- **Placement:**
  - 46 collectibles under `Arena_Challenge/Collectibles/<Region>`: Castle 4, Mountain 6, Village 8, Mochi Garden 3, Momentum Hills 6, Meadow 9, Far Bank 9, Cave 1.
  - The spots come from the v03 plan list (`themed_layout.json`), dropped onto the v04 ground and placed 1 m above it.
  - Six spots ended far from their planned height after v04: four former air or roof spots are now on the ground, one is on the keep roof, and one is in the river bed. Review them in the playtest.
- **Wasabi variants** (`WasabiVariant` → `Assets/Settings/Arena/Wasabi/WasabiSettings_Arena_*`, copied from `WasabiSettings_Kitchen`):
  - **Wanderer:** roam 16 m, sight 7 m, chase 3.4 m/s, forgets after 3 s.
  - **Guard:** roam 6 m, sight 9 m, chase 4.2 m/s, forgets after 2 s.
  - **Hunter:** roam 30 m, sight 13 m, chase 5.2 m/s, forgets after 6 s. Still slower than the ball (9 m/s, boost 13 m/s).
  - Visuals are not part of `WasabiVariant`: they live in `ArtKit/Wasabi` profiles (see "Collaboration fixes").
- **Spawns:** 8 `ChallengeWasabiSpawn` points in priority order, each with a minimum difficulty: Easy 2, Normal +2, Hard +2 (Hunter), Impossible +2.
  - The prefab is created under an inactive holder, so `Configure()` runs before `Awake`. Difficulty multipliers go into a runtime copy, so no asset changes.
- **Shared code** (backward compatible; an uncalled method or unset property behaves as before):
  - `Configure(WasabiSettings)` on WasabiBrain, Motor, Navigator and Animator.
  - `TemariHealth.ConfigureMaxHearts()` and `GameManager.SetTimeLeft()`.
  - `OrderManager.CompletionGate`, `Reevaluate()` and `RecipeCollected`.
  - `EndScreenView.TextProvider`.
  - `GameManager.ReloadLevel` reloads a scene that is not in Build Settings by its path, in the editor only. Build Settings are unchanged.

## Challenge framework (2026-12-16, autonomous session phase 5)

- **`ChallengeSettings`** (`Assets/Settings/Arena/Challenge.asset`) holds four presets plus the ingredient score (30) and the full-set bonus (100). In the editor, `overrideDifficultyInEditor` forces a difficulty.
- **Selected difficulty:** `ChallengeDifficultySelection` (PlayerPrefs, default Normal). The future SE417 menu writes it.

  | | Easy | Normal | Hard | Impossible |
  |---|---|---|---|---|
  | Time | 300 s | 240 s | 200 s | 160 s |
  | Hearts | 6 | 5 | 4 | 3 |
  | Target score | 150 | 300 | 500 | 750 |
  | Max Wasabi | 2 | 4 | 6 | 8 |
  | Wasabi speed / sight / persistence | ×0.8 / 0.8 / 0.7 | ×1 / 1 / 1 | ×1.15 / 1.2 / 1.3 | ×1.3 / 1.4 / 1.6 |
  | Score multiplier | ×1 | ×1 | ×1.2 | ×1.5 |
  | Time bonus / heart bonus | 0.5 / 10 | 1 / 20 | 1.5 / 30 | 2 / 50 |

- **Objectives:** the castle plate opens only when both are met:
  - **Collection:** the order (Nori, Avocado, Shrimp).
  - **Score:** the preset's target.
  - Then roll onto the plate to win. Time-out or zero hearts loses. Retry reloads the scene. All of this is the existing GameManager flow.
- **Score:**
  - Collectible points × multiplier, plus a first-find bonus per type (diversity).
  - Full set of all four types: +100.
  - Each order ingredient: +30.
  - On delivery: remaining time × bonus plus hearts × bonus.
  - The rare reward (Kin-Temari) is shown on the results screen.
  - About 1,465 points are available on Normal before the delivery bonus.
- **HUD** (`ChallengeHUD`, provisional, built at runtime under the existing HUD canvas with `UiTheme`):
  - Top right, under the hearts: difficulty, score / target, and order, treasures and rare progress. The line turns to "Serve it on the castle plate!" when the plate opens.
  - A "+points" pop-up.
  - Air Jump and Air Dash pips at the bottom centre.
- **Results:** the existing end screen with Challenge text: score, treasures, rare, types and delivery bonus. Buttons are Play Again and Main Menu.
- **Validated (Unity MCP, Play Mode, Normal):**
  - 240 s, 5/5 hearts, 46 collectibles, 4 Wasabi, runtime NavMesh ready.
  - Collecting a petal gave +10. Kin-Temari gave +250 and rare 1/1.
  - With the gate closed the plate stayed shut after the full order; opening the gate with score ≥ 300 opened it.
  - Delivery went to Won (+340 bonus) with the Challenge results text. Screenshots show no HUD overlap.
  - A Wanderer noticed the ball at 4 m and chased it (4.0 → 1.3 m).
  - Retry reloaded the arena with a new session.
  - Level01 regression: 150 s, 5 hearts, gate and provider empty, original "Order Served!" screen. Console clean.
- **Not tested:** manual play; difficulty balance; Easy, Hard and Impossible in Play Mode; Wasabi damage with free roam off (free roam is still on in `ArenaSession.asset`, so no damage and the timer is frozen; turn `freeRoam` off to play the real challenge); Wasabi pathing on the castle and roofs; NavMesh build time in a build; Level02.

## Menus, camera, effects and build (2026-12-17, autonomous session)

Backup before the work: `../Blender/backups/Unity_SE417_before_menus_effects_20261217_045706/` (Scripts, Settings, Data, Prefabs, arena scene, Build/Quality/Project settings). Nothing committed. All new values are temporary. Adventure (MainMenu, Level01, Level02), the shared `LevelList.asset` and `EditorBuildSettings` are unchanged.

### Camera orbit (Phase 1)

- `TemariCamera.OrbitOptions` + `ConfigureOrbit()`; enabled from `ArenaPlayer.asset` › "Kamera yörüngesi" (`cameraOrbitEnabled`, `cameraOrbit`). Without it (Level01/02) the original code path runs unchanged (pitch 5–65°).
- Speed-dependent pull-back and pivot tracking are the approved code, reused.

| Field | Default | Meaning |
|---|---|---|
| `minPitch` / `maxPitch` | −40 / 82 | Vertical orbit range (negative = looking up from below). |
| `lowPitchStart`, `lowPitchDistanceScale`, `lowPitchPivotLift` | 8, 0.45, 0.5 | Below `lowPitchStart` the camera moves closer and the pivot rises, so it slides along the ground instead of digging in. |
| `highPitchDistanceScale` | 1.1 | Distance at `maxPitch` (top-down). |
| `lookSmoothTime` | 0.03 | Mouse look smoothing (0 = raw). |
| `honorInvertY` | true | Uses Settings › Invert Y. |
| `collisionRadius` | 0.3 | Sphere cast radius (never smaller than the near-plane corners). |
| `groundClearance` | 0.4 | Minimum height above ground under the camera; it rises and re-aims at the ball. |
| `recoverDelay`, `recoverSmoothTime` | 0.2, 0.35 | Pull-in is instant; recovery waits, then eases out. |
| `ignoreDynamicBodies` | true | Moving rigidbodies (pickups, props) do not push the camera. |

- Camera snaps behind the ball on respawn (`TemariHealth.Respawned` → `Snap()`).

### SE417 main menu and settings (Phase 2)

- Scene `Assets/Scenes/SE417_MainMenu.unity`: a copy of `MainMenu.unity` (same map background, light, petals, orbit camera); its menu is `Assets/Prefabs/Arena/UI/SE417_MainMenu.prefab` (`SE417MainMenuView`): **Play, Difficulty, Settings, Quit**. Difficulty screen: Easy/Normal/Hard/Impossible, the preset's description and time/hearts/goal. Selection is written to `ChallengeDifficultySelection` (same as before) and read by `ChallengeManager`.
- Tool: **Temari › SE417 › Setup SE417 Main Menu (level owner, once)**. It never overwrites an existing prefab or scene; delete them to rebuild.
- `LevelList_SE417.mainMenuScene` = `SE417_MainMenu`: the arena's Pause/Results **Main Menu** returns there. In the editor, scenes not in Build Settings load by path (`SceneFader.LoadAnywhere`); Level01 behaviour unchanged.
- Settings (persistent, `PlayerPrefs` via `GameSettings`): Volume and Camera Sensitivity (existing sliders) plus, only in SE417 scenes, **Invert Y, Graphics (quality level), Resolution, Fullscreen** (`SE417SettingsOptions` clones the Back button at runtime; the shared `GameMenus.prefab` is not modified). Display settings apply at start (`GameSettings.ApplyDisplay`) only after the player changed them; resolution changes only apply in a built player.

### Challenge wiring and HUD (Phase 3)

- `ChallengeManager` new events: `CollectibleCollected(collectible, points, firstOfKind)`, `ScoreGoalReached`, `FullSetCompleted`. Score is ignored outside `Playing`. With `requireRecipe` off the plate opens when the score goal is met.
- `ChallengeHUD`: center banner ("Score goal reached!", "Full set!", "The castle plate is open!") and an active-effects line (top right) that shows only effects with `showInHud`.
- Balance values unchanged; `ArenaSession.freeRoam` still **on** (no damage, timer frozen, plate open). Turn it off for the real challenge.

### Audio / VFX bindings (Phase 4)

- Arena `FeedbackPlayer` now uses `Assets/Art/Arena/ArtKit/Feedback/FeedbackSettings_Arena.asset` (a copy of the shared `FeedbackSettings`; land, damage, collect, delivery, results cues). The shared asset and Level01 are unchanged.
- Challenge-only cues: `ArtKit/Feedback/ChallengeFeedback.asset` (`ChallengeFeedbackSettings`, assigned in `Challenge.asset › feedback`): `airJump`, `airDash`, `airRestored`, `mochiBounce` (volume by `mochiFullSpeed`), `collect`, `firstFind`, `rareFound`, `fullSet`, `scoreGoalReached`, `plateOpened`, `riverEnter`, `riverExit`, `riverLoop` (looping), `pauseOpen`, `pauseClose`.
- A per-collectible `CollectibleDefinition.collectCue` overrides `collect`.
- Every cue is optional: empty clips/effects are skipped, no missing-reference errors. Listener: `ChallengeFeedback` (added at runtime by `ChallengeManager`).
- No final audio or VFX was created; all cue slots are empty.

### Gameplay effects foundation (Phase 5)

Minimal and Challenge-only; **no power-up, boost or penalty exists or is active.**

- `GameplayEffectDefinition` (Create › Temari › SE417 › Gameplay Effect): `duration` (0 = until removed), `stacking` (Refresh, Extend, Stack, Replace, Ignore), `maxStacks`, `maxDuration`, `magnitude`, `modifiers` (stat: MoveSpeed, Acceleration, JumpHeight, ScoreMultiplier; multiplicative or additive), `behaviours` (`GameplayEffectBehaviour` ScriptableObjects with OnApplied/OnRefreshed/OnTick/OnRemoved for health, abilities, visuals…), `appliedCue`, `expiredCue`, `attachedVfx`, HUD `displayName`/`icon`/`hudColor`/`showInHud`.
- `GameplayEffectController` (added to the ball by `ArenaPlayer`; settings `Assets/Settings/Arena/GameplayEffects_Arena.asset`): `Apply/Remove/RemoveFrom/ClearAll/Has/GetStat`, events. `maxActiveEffects` 8; per-stat clamps (MoveSpeed 0.5–1.5, Acceleration 0.5–1.75, JumpHeight 0.5–1.6, ScoreMultiplier 0.5–3). Effects clear on Won/Lost, scene unload and retry.
- Stats reach movement through `TemariController.SetEffectScales()` (runtime multipliers, 1 = identical; base settings are never written).
- Sources: `CollectibleDefinition.grantedEffect`, `GameplayEffectZone` (trigger; WhileInside or OnEnter), code. Sakura River: `TemariRiverStain.RiverEntered/RiverStay/RiverExited` events; `GameplayEffectSettings.riverEffect` applies while in the river (empty = nothing). Staining unchanged.

### Windows build (Phase 6)

- **Temari › SE417 › Build › Windows Development Build / Windows Release Build** (`SE417Setup.Build`): scenes `SE417_MainMenu` + `SE417_OpenArena` only, passed directly to `BuildPipeline`; `EditorBuildSettings` untouched. Output outside the repo: `../Builds/SE417_Windows[_Dev]/Temari_SE417.exe`.
- Unity 2022.3.49f1 builds are affected by CVE-2025-59489; for public distribution, build with a patched 2022.3 (62f2+).

### Tests done (Unity MCP, Play Mode)

- Compiles with no errors.
- SE417_MainMenu: buttons and settings options present; Hard selected → Play → arena loaded with the Hard preset, effect controller and feedback listener present; Main Menu from the arena returned to SE417_MainMenu with time scale 1 and effects cleared.
- Effects: a stacked ×2 speed effect was clamped to 1.5 and reset to 1 by ClearAll.
- Camera: orbit −40…82° active; at −40° the camera stayed above the ground, at 82° looked down from ~11 m. A HUD null-text bug found here was fixed.
- Level01 regression: original camera (5–65°), no SE417 options, effect scale 1, Console clean.

### Not tested / limitations

- Manual play with keyboard and mouse: camera feel and collision in tight spaces (castle, cave, bridges), invert Y, settings persistence across restarts, resolution and fullscreen (built player only).
- Pause cue sounds may be inaudible: the game pauses `AudioListener` while paused.
- River events stop if `TemariRiverStain` fails to initialise (no settings or no water).
- In the editor the resolution list only contains the current size.
- Level02 not re-run (its code paths are the same as Level01's).

### Modified files

- Shared (backward-compatible): `Player/TemariCamera.cs`, `Player/TemariController.cs`, `Game/GameSettings.cs`, `Game/GameManager.cs`, `Game/SceneFader.cs`, `UI/SettingsView.cs`, `UI/Editor/MenuBuilder.cs` (`Panel` made internal).
- Arena: `Arena/ArenaPlayer.cs`, `ArenaPlayerSettings.cs`, `TemariRiverStain.cs`, `Challenge/ChallengeManager.cs`, `ChallengeHUD.cs`, `ChallengeSettings.cs`, `CollectibleDefinition.cs`.
- New: `Arena/Effects/*`, `Arena/UI/SE417MainMenuView.cs`, `SE417SettingsOptions.cs`, `Challenge/ChallengeFeedback.cs`, `ChallengeFeedbackSettings.cs`, `Arena/Editor/SE417Setup.cs`.
- Assets: `SE417_MainMenu.unity`, `SE417_MainMenu.prefab`, `GameplayEffects_Arena.asset`, `ArtKit/Feedback/*` (new, then the teammate's), `ArenaPlayer.asset`, `Challenge.asset`, `LevelList_SE417.asset`, `SE417_OpenArena.unity` (FeedbackPlayer settings only).

## Tutorial and objective HUD (2026-12-17, Phase 1, awaiting visual approval)

A reusable, data-driven tutorial module (`Assets/Scripts/Tutorial/`) shared by both modes. Only Challenge installs it for now; Adventure is unchanged. All text, triggers and timings are provisional.

- **Content:** one `TutorialContent` asset per level (`Create > Temari > Tutorial > Tutorial Content`). Challenge uses `Assets/Settings/Arena/Tutorial_Challenge.asset`, assigned in `Challenge.asset › tutorial`. Leaving the field empty removes the tutorial, the objective card and pause › Controls.
  - Intro card (title, body, prompt), objective texts per stage (`gather`, `order`, `score`, `deliver`, with `{score}`, `{target}`, `{left}`, `{order}`), hint list, controls list, thresholds, timings and card positions.
  - Hint text: `[Key]` renders as a keycap, `\n` is a new row.
  - Hint fields: `id`, `title`, `text`, `trigger` (Start / Event / Proximity), `triggerKey` (`a|b`), `radius`, `requires`, `completeOn` (all required), `duration` (0 = until completed), `priority`, `persistent`.
- **Flow (`TutorialDirector`):**
  - First entry: the intro card shows, and `Time.timeScale` is 0 while it is open, so challenge time is not consumed. Only Enter dismisses it (Space would buffer a jump). Pausing and resuming keep the game frozen.
  - One hint at a time. Priority decides the order, `requires` chains the lessons and `hintGap` separates them.
  - A hint is skipped if its action was already done this session. It closes with an ink tick once the action happens.
  - A higher-priority contextual hint interrupts a lesson hint, which returns later.
  - Hints hide while paused or not Playing.
- **Challenge bridge (`Arena/Challenge/ChallengeTutorial.cs`):** maps events to action keys and registers proximity targets.
  - Actions: `move` and `look` (measured by the director), `jump`, `airJump`, `boost`, `dash`, `airDash`, `collect`, `ingredient`, `mochiBounce`, `scoreGoal`, `goalsMet`, `delivered`, `river`.
  - Proximity: `treasure`, `ingredient`, `mochi`, `wasabi`, `plate`.
  - Future keys (no content yet): `poison`, `cleanse`, `special`. Sent by `TutorialHintZone` (trigger collider) or by any code calling `TutorialDirector.Notify(key)`.
- **Challenge content:**
  - Lessons: move + look → jump → boost → double jump (in the air after a jump) → air dash.
  - Contextual hints: treasure, ingredient and mochi (8 s each); Wasabi (6 s, priority 90).
  - Delivery hint: on `goalsMet`, priority 100, shown every session.
- **HUD layout:** the objective card sits just under the order slip, persistent and always visible, even with the tutorial off. The hint card sits bottom-left, temporary. The intro is centred, before play.
  - Washi paper, sakura petal, vermilion small-caps title, generated keycap chips and fade/slide transitions.
  - Health, timer, score, goal and ability indicators are untouched. The centre of the screen stays clear during play.
  - Own canvas (sort order 15: above the HUD, below menus).
- **Pause › Controls:** a "Controls" button below Settings opens a clone of the pause card with keycap rows from `controls`; Back returns to pause.
- **Settings:** "Tutorial: On/Off" and "Reset Tutorial", in both the SE417 main menu and the arena.
- **Persistence (PlayerPrefs):**
  - `temari.tutorial.enabled`.
  - `temari.tutorial.<generation>.<profile>.<hintId>`, with the intro saved as `intro`. Reset bumps `temari.tutorial.generation`.
- **Shared hooks (backward-compatible):** `PauseMenuView.Panel` and `PauseMenuView.AddButton()`. Without a caller the menu is the same.
- **Tested (Unity MCP, Play Mode):**
  - Compiles with an empty Console.
  - Arena:
    - The intro shows with timeScale 0 and the timer frozen. Closing it saves `intro` and restores timeScale 1. Closing was triggered by reflection, not a real Enter press.
    - The move hint closes on `move` + `look` and the jump hint follows.
    - The Controls screen opens and closes back to pause, and the hint hides while paused.
    - The delivery hint interrupts a lesson.
  - Level01: no tutorial, no objective card, pause buttons unchanged, Console clean.
  - Screenshots: `Library/ClaudeCaptures/tutorial_*.png`.
- **Not tested:** real keyboard play (actual triggers, proximity hints near real objects, double jump and air dash prompts in flight), the objective stage changes with real score, the settings options, a build, and Level02. Tutorial progress was reset after the test, so the intro shows on the next run.
- **Files:**
  - New: `Tutorial/TutorialContent.cs`, `TutorialProgress.cs`, `TutorialDirector.cs`, `TutorialView.cs` (+ `TutorialUi`), `ControlsReferencePanel.cs`, `TutorialHintZone.cs`; `Arena/Challenge/ChallengeTutorial.cs`; `Settings/Arena/Tutorial_Challenge.asset`.
  - Changed: `UI/PauseMenuView.cs` (shared hook), `Challenge/ChallengeManager.cs`, `ChallengeSettings.cs`, `ChallengeHUD.cs` (`Theme`), `Arena/UI/SE417SettingsOptions.cs`, `Challenge.asset`.
  - Scenes unchanged.
- **Backup:** `../Blender/backups/Unity_SE417_before_tutorial_20261217_145636/`.

## Menu navigation: full game and SE417 (2026-12-17)

Navigation only. The visual style is the current one for now; the full menu and HUD redesign comes separately.

- **Full-game main menu (`MainMenu.unity`):** Play, Challenge Arena, Settings, Quit.
  - Play starts Adventure as before (`LevelList.asset`: Level01 → Level02).
  - Challenge Arena opens a difficulty screen: Easy, Normal, Hard, Impossible, Back. Esc also goes back.
    - The small line under the title shows the selected preset's time, hearts and goal.
    - Choosing a difficulty saves it (`ChallengeDifficultySelection`) and opens the arena.
  - Settings gets Tutorial On/Off and Reset Tutorial. Display options stay in the SE417 menu and the arena.
  - Built at runtime by `Arena/UI/ChallengeMenuEntry.cs`, a component on the `MainMenu` object in `MainMenu.unity` (the only scene change, saved by the editor). The difficulty screen is a runtime clone of the menu card.
  - If the arena scene is not in the build, nothing is added and the menu stays Adventure-only.
- **Launch context (`Arena/Challenge/ChallengeLaunch.cs`):** both menus open the arena through `ChallengeLaunch.Begin`.
  - A menu-launched session has free roam off at runtime: damage on, timer running, recipe required. Retry keeps this.
  - Pause › Main Menu and the results screen return to the menu that launched it: `MainMenu` in the full game, `SE417_MainMenu` in the SE417 build.
  - Opening `SE417_OpenArena` directly in the editor keeps `ArenaSessionSettings.freeRoam` for development. The values reset at every Play Mode start.
- **Builds:**
  - SE417 submission: unchanged, `Temari > SE417 > Build` (SE417_MainMenu + arena).
  - Full game: `Temari > Build > Full Game (Adventure + Challenge) > Windows Development/Release Build`. It builds the enabled Build Settings scenes plus the arena into `../Builds/Temari_Full_Windows(_Dev)/Temari.exe`.
  - `EditorBuildSettings`, `LevelList.asset` and `LevelList_SE417.asset` are unchanged.
- **Shared hooks (backward-compatible; without a caller nothing changes):**
  - `MainMenuView.Panel`, `.Settings` and `.AddButtonAfterPlay()`.
  - `GameManager.SetMainMenuScene()` and `.MainMenuScene`.
  - `SE417SettingsOptions.InstallTutorial()`, split out of `Install`, which still adds everything.
- **Tested (Unity MCP, Play Mode; buttons invoked from code, not clicked):**
  - Full-game menu:
    - The menu shows Play, Challenge Arena, Settings, Quit, and the difficulty screen shows its five buttons. Screenshot: `Library/ClaudeCaptures/menu_challenge_difficulty-1.png`.
    - Back returns to the menu.
    - Normal opened the arena with free roam off, timer running, damage on, difficulty Normal and the return menu set to MainMenu.
    - Pause › Main Menu returned to MainMenu. Hard then opened the arena with difficulty Hard.
    - Retry kept free roam off and the return to MainMenu. Results (Lost) › Main Menu returned to MainMenu.
    - Play opened Level01. Level01 has no tutorial and its pause buttons are unchanged.
  - SE417_MainMenu: Play opened the arena with free roam off and the return menu set to SE417_MainMenu.
  - Arena opened directly in the editor: free roam on, timer paused.
  - Tutorial:
    - The intro showed after a reset. Closing it saved it, and the next launch had no intro.
    - Settings › Reset Tutorial in SE417_MainMenu cleared it, and the intro showed again.
  - The full-game build scene list resolves to MainMenu, Level01, Level02, SE417_OpenArena.
  - Console clean.
- **Not tested:**
  - Neither build was run.
  - Real mouse and keyboard navigation (hover, Esc on the difficulty screen).
  - The win path's "next level" behaviour in the full build: the arena's LevelList_SE417 has no next level, so a win shows Demo Completed, and Enter replays the arena.
  - Level02.
- Tutorial progress was left reset, so the intro shows on the next run.
- **Files:**
  - New: `Arena/Challenge/ChallengeLaunch.cs`, `Arena/UI/ChallengeMenuEntry.cs`, `Arena/Editor/FullGameBuild.cs`.
  - Changed: `UI/MainMenuView.cs`, `Game/GameManager.cs`, `Arena/ArenaSession.cs`, `Arena/UI/SE417MainMenuView.cs`, `Arena/UI/SE417SettingsOptions.cs`, `Scenes/MainMenu.unity`.
- **Backup:** `../Blender/backups/Unity_before_menu_navigation_20261217_155811/` (Scripts, Settings, Data, MainMenu, SE417_MainMenu and arena scenes).

### Editor-only return menu (2026-12-22)

- **Problem:** with Play Mode started directly in `SE417_OpenArena`, the Main Menu button fell back to `LevelList_SE417.mainMenuScene` (`SE417_MainMenu`), and that menu's Play reopened the arena. The Adventure flow itself was intact.
- **Fix:** `ArenaSessionSettings.editorReturnMenuScene` (default and asset value `MainMenu`). `ArenaSession.Awake` uses it only inside `#if UNITY_EDITOR` and only when `ChallengeLaunch.ReturnMenuScene` is empty. Empty field = old behaviour. Builds are unaffected: there the arena is always opened from a menu.
- **Tested (Unity MCP, Play Mode):**
  - Started directly in the arena: free roam on, return menu `MainMenu`. The pause menu's Main Menu button opened `MainMenu`, and Play opened the Adventure world map with both chapters.
  - `SE417_MainMenu` → Play: free roam off, return menu still `SE417_MainMenu`.
  - Console clean.
- **Not tested:** builds were not rebuilt.
- **Backup:** `../Blender/backups/Unity_SE417_before_return_menu_and_design_doc_20261222_104358/`.

## UI redesign: Sakura Reverie, foundation (2026-12-17, awaiting visual approval)

"Sakura Reverie" is the art direction name, not a game subtitle. The concept sheet is the reference; it is not used as a texture. This first step covers only the main menus and the difficulty screen. Intro, HUD, pause/controls/settings and result screens come after approval. The menu background (live arena or kitchen) stays for now; the cinematic backdrop follows `SE417_WORLD_DESIGN_V2.md`.

- **Tool:** `Temari > UI > Sakura Reverie > Build Menu Foundation (level owner)` (`Arena/Editor/ReverieMenusSetup.cs`). It can be re-run. It:
  - generates the sprites, then creates the skin and button styles only if they are missing (an existing style is never overwritten),
  - builds `Prefabs/Arena/UI/DifficultyScreen.prefab`,
  - rebuilds only the "Main" card of `MainMenu.prefab` and `SE417_MainMenu.prefab`. The views, settings and navigation stay as they are.
- **Reusable theme:**
  - `UI/Reverie/UiSkin.cs` → `Settings/Ui/Reverie/SakuraReverie.asset`: palette (ink, cream, kraft, vermilion, sakura, matcha, gold), fonts (Shippori Mincho, Zen Maru Gothic, the existing shared fonts), sprites, icons and styles. Prepared for Adventure too; the Adventure HUD is not replaced.
  - `UI/Reverie/UiButtonStyle.cs` → `Button_Primary`, `Button_Secondary`, `Button_Easy/Normal/Hard/Impossible`: plate, label and icon colours, selected scale, nudge and speed.
  - Builders: `UI/Editor/ReverieMenuBuilder.cs` (paper card, ribbon and plaque buttons, hanko, blossoms, brush line); `UI/Editor/ReverieArt.cs` (procedural sprites).
- **Sprites** (`Art/UI/Reverie`, generated, transparent, 9-sliced where noted): `UIR_Card` (washi card with burnt kraft edge, sliced), `UIR_PaperGrain` (tiling fibres), `UIR_InnerCard` (double frame, sliced), `UIR_Plaque` (tintable button plate, sliced), `UIR_Ribbon` (vermilion swallowtail with stitch, sliced), `UIR_Seigaiha` (tiling wave band), `UIR_CordBow` (red cord with tassels), glyph icons Play, Torii, Gear, Door, Back, Clock, Fan, and `UIR_Icon_Coin`. Only abstract shapes are generated; illustrated art is listed below.
- **Main menus:** a cream washi card on the left with the Temari title, a vermilion brush line, a tagline, the 手毬 hanko and blossoms. Play is a vermilion ribbon with a red cord. The other buttons are paper plaques with icons. The selected button slides right and brightens.
  - Full game: Play, Challenge Arena, Settings, Quit; tagline "Roll · Gather · Serve".
  - SE417: Play, Difficulty: <name>, Settings, Quit; tagline "Challenge · Open Arena".
- **Difficulty screen (shared by both menus):** a centred sheet with the torii title "Challenge Arena", four tinted difficulty plates (matcha, sakura, kraft, plum), a CURRENT tag on the saved difficulty, and a stats card for the selected button.
  - Stats come from the presets: time, hearts (sakura blossoms, empty slots dimmed), goal points, Wasabi count and description. The card fades in when the selection changes.
  - Full game: choosing launches the arena (`ChallengeLaunch`). SE417: choosing saves and returns to the menu. Back and Esc return.
- **Shared hooks (backward-compatible):**
  - `InkButton`: optional `style`, `plate`, `icon`, `accent` and `Icon`. Without a style the classic ink underline runs unchanged.
  - `MainMenuView.AddButtonAfterPlay` now clones the Settings button (the same style as the new row) instead of Play.
  - `ChallengeMenuEntry.screenPrefab` / `buttonIcon` and `SE417MainMenuView.difficultyScreen`: when empty, the old runtime panels are used.
- **Scene:** `MainMenu.unity`: only the two `ChallengeMenuEntry` fields were set, and stale prefab overrides pointing at the removed old card were cleared. Saved by the editor. `SE417_MainMenu.unity` was not changed.
- **Responsive:** the CanvasScaler stays at 1920x1080, match 0.5. The card (600x760) and the sheet (1240x760) were checked by calculation at 1280x720, 1366x768, 1920x1080, 2560x1440, 1920x1200, 2560x1080, 3440x1440, 1024x768 and 1280x1024: they fit everywhere. Only 16:9 was looked at in a screenshot.
- **Tested (Unity MCP, Play Mode; buttons invoked from code):**
  - Screenshots in `Library/ClaudeCaptures`: `reverie_mainmenu_16x9.png`, `reverie_difficulty_16x9.png`, `reverie_se417_menu.png`, `reverie_level01_pause_regression.png`.
  - Full game: button order Play, Challenge Arena, Settings, Quit. Back closed the screen and reopened the menu. Normal launched the arena with free roam off, Normal difficulty and return to MainMenu. Pause › Main Menu returned. Play opened Level01.
  - SE417: Difficulty opened the screen; Easy saved, closed it and showed "Difficulty: Easy". Settings opened and closed. Play launched the arena (free roam off, return to SE417_MainMenu) and Main Menu returned. The saved difficulty was put back to Normal.
  - Stats follow the selected button (Normal: 4:00, 5 hearts, 300 points, 4 Wasabi).
  - Level01 regression: the pause menu looks and works as before. Console has no errors.
- **Not tested:** real mouse and keyboard (hover, Esc, keyboard navigation between the columns), other aspect ratios in a screenshot, builds, Level02.
- **Illustrated assets wanted** (to replace placeholders; PNG, transparent background unless noted; size at 1080p, delivered at 2x):

  | Asset | Size (px) | Notes |
  |---|---|---|
  | Temari logo lettering | 1024 × 384 | transparent; replaces the text title |
  | Rice ball mascot | 512 × 512 | transparent; menu card and intro |
  | Ingredient icons: Nori, Avocado, Shrimp | 256 × 256 each | transparent; order card and intro |
  | Ability icons: Air Jump, Air Dash, Boost, Dash | 256 × 256 each | transparent; HUD and controls |
  | Wasabi icon | 256 × 256 | transparent; difficulty stats and HUD warnings |
  | Intro illustrations: gather, avoid, serve | 512 × 512 each | transparent; three-step intro |
  | Treasure / Kin-Temari coin | 256 × 256 | transparent; replaces the generated coin |
  | Sakura branch corner | 512 × 384 | transparent; card corners |
  | Noren header banner | 512 × 160 | transparent; 9-slice borders about 96 px left and right |
  | Ensō brush timer ring | 512 × 512 | transparent, white or ink, used as a radial fill |
  | Difficulty crests (Easy, Normal, Hard, Impossible) | 128 × 128 each | transparent; replaces the blossom on each plate |

- **Backup:** `../Blender/backups/Unity_before_ui_reverie_20261217_172051/` (both menu prefabs and scenes, `Scripts/UI`, `Scripts/Arena`, `UiTheme.asset`, `Art/UI` with the fonts).

## Help, world map, settings and Reverie screens (2026-12-17, awaiting visual approval)

Not committed. Backup: `../Blender/backups/Unity_before_help_worldmap_20261217_175438/`.

### Rice ball stretched during the intro (fixed)

- Cause: with a menu launch, the scene-load hitch frames make the ball land with large time steps. The lattice takes a big landing impulse (max node offset 0.32 m, a drop hanging downward). The intro then sets `timeScale = 0`, `TemariSoftBody.LateUpdate` stops, and the deformed shape stays frozen until Enter, then slowly recovers.
- A direct editor play didn't reproduce it, because the intro opened while the ball was still airborne.
- Fix: `TemariSoftBody.SettleToRest()`, called by `TutorialDirector.OpenIntro`.
  - It resets the springs, dents and lattice, then steps a motionless rest for `SoftBodySettings.settleSeconds` (0.6 s, at 1/60).
  - Only for a grounded, slow ball. In the air it is a rigid sphere.
- Gameplay behaviour, movement and deformation values are unchanged. `LateUpdate`'s body moved into `Step(dt)` as-is.
- Tested (Unity MCP, menu launch):
  - Before the fix: max offset 0.32 m (`Library/ClaudeCaptures/ricebug_menu_launch_before_fix.png`).
  - During the intro: 0.107 m, natural rest (`ricebug_intro_after_fix.png`).
  - After dismissing: 0.124 m, no pop (`ricebug_after_dismiss.png`, `reverie_hud_after_intro.png`).

### Help (non-modal)

- `Assets/Scripts/Tutorial/HelpPanel.cs`. The `TutorialDirector` builds it when `TutorialContent.showHelp` is on and `TutorialContent.skin` is set; only Challenge sets these.
- Controls:
  - A small "?" button with an `[F1]` keycap sits top-right under the score.
  - F1 toggles the panel. The panel closes with F1, × or "?".
- The compact panel (600 px) shows:
  - the goal (`helpGoal`, with `{target}`-style tokens filled by `ChallengeTutorial.Fill`; empty means the live objective);
  - Controls (`content.controls`, the same list as pause › Controls);
  - "Good to know" (`helpHints`: treasure, ingredient, mochi, wasabi, deliver).
- It never touches `Time.timeScale`, the timer or `TutorialProgress`. It is hidden during the intro, pause and results.
- Mouse: gameplay keeps the cursor locked, so mouse-look is unaffected. Holding Left Alt frees the cursor to click "?".
  - The hook is `TemariCamera.AllowCursorHold`: opt-in, set by Help, reset when the camera is destroyed.
  - While Alt is held, `TemariInput.UiCursor` suppresses the left-click rice throw.
  - New `TemariInput` keys: `HelpPressed` (F1) and `CursorHeld` (Left Alt), in both input branches.
- Two new control rows: `[F1] Help` and `Hold [Alt] Free cursor`.
- Tested (Unity MCP, menu launch, Normal):
  - The timer kept running with Help open (239.3 → 232.7 s).
  - `timeScale` stayed 1; the game wasn't paused.
  - The tutorial generation and intro flag were unchanged.
  - Screenshots: `help_panel_compact.png`, `help_panel_open.png`.
  - Not tested: real keyboard/mouse input (F1, Alt + click). These were checked only through code calls.

### Settings

- "Reset Tutorial" was removed. "Tutorial: On/Off" stays, and `TutorialProgress.ResetAll` stays in code. Help replaces the reset.
- New "Advanced Camera +/-" row (SE417 menu and arena pause › Settings) expands and collapses Invert Y. It starts collapsed, and Invert Y still defaults to Off (`temari.invertY`).
- Tested: options list, expand/collapse, Invert Y stays Off. The full-game MainMenu shows only Tutorial: On/Off.

### Adventure world map

- `Assets/Scripts/UI/WorldMap/`:
  - `AdventureMap` (SO, `Assets/Data/AdventureMap.asset`);
  - `AdventureProgress` (PlayerPrefs `temari.adventure.cleared.<scene>`; recorded on `GameManager.StateChanged → Won`);
  - `WorldMapView` (built at runtime with `ReverieUi`).
- Hook: `MainMenuView` gets the optional fields `worldMap` and `worldMapSkin`. Empty means the old Play behaviour. Only `MainMenu.prefab` assigns them; SE417 is unchanged.
- Chapters are data-driven. Each has a scene, label, title, subtitle, description, icon and map position. `requires` defaults to the previous chapter. The first chapter is always open.
  - Chapter 1: Japanese Kitchen (`Level01_Kitchen`).
  - Chapter 2: Momentum Arena (`Level02_MomentumArena`); unlocks after chapter 1 is cleared.
- States:
  - Available: vermilion ring that breathes.
  - Cleared: check seal and "Replay".
  - Locked: muted disc with a lock and "Clear X to unlock".
  - A legend explains them.
- Selected chapter card: Play / Replay. Back button; Esc also goes back.
- Temporary map: kraft paper, seigaiha sea and blossoms. `AdventureMap.backdrop` takes the final illustration.
- Automatic progression is unchanged: LevelList, GameManager and Build Settings are untouched.
- Tested (Unity MCP):
  - Map opens from Play, with Level01 selected.
  - Play opens Level01.
  - A forced win records the clear and the outcome stays NextLevel; Level02 loaded automatically.
  - Back in the menu, Level01 is cleared (Replay) and Level02 is unlocked. Back returns to the menu.
  - Test progress was deleted afterwards.
  - Screenshots: `worldmap_fresh-1.png`, `worldmap_level01_cleared.png`.

### Sakura Reverie screens (Challenge only)

- Intro: `TutorialContent.introSteps` adds three numbered step discs (Gather / Order / Serve) with temporary icons, a hanko and a shorter body text. Width is 860. Screenshot: `reverie_intro.png`.
- `ReverieRestyle.Apply`: at runtime, every `UiTheme.paperPanel` card becomes the washi card with paper grain. This covers the order slip, objective, hint, pause, settings, Controls and results.
  - Layout, text and buttons are unchanged. Adventure prefabs aren't affected.
  - Screenshots: `reverie_pause.png`, `reverie_settings.png`, `reverie_results.png`.
- New sprites (generated by the existing tool): help, close, lock, check, bowl, plate, map dot, disc and ring. They are referenced from `UiSkin`.
- Known items:
  - The "SERVED" stamp slightly overlaps the "Challenge Cleared!" title (old layout).
  - The ChallengeHUD score text isn't restyled.

### Regression

- Level01 (direct play): no tutorial, Help or Alt cursor; the original paper cards and settings list; console clean.
- SE417_MainMenu: Play, Difficulty, Settings, Quit; no world map.
- Full-game MainMenu: Play, Challenge Arena, Settings, Quit.
- Console: no errors or warnings during the checks.

## Lighting regression, results and HUD refinements (2026-12-17, awaiting visual approval)

Backup: `../Blender/backups/Unity_before_lighting_ui_fix_20261217_183507/`.

### Lighting regression (root cause and fix)

- **Symptom:** near-black shadows and a dark rice ball when the arena was opened from a menu. Direct play in the editor looked normal.
- **Root cause:** `SE417_OpenArena` has never been baked (no LightingDataAsset in any commit). Its ambient (Skybox source) and default reflection are computed by the editor only for the scene open in the editor. When play starts in `MainMenu` or `SE417_MainMenu` and the arena is loaded with `LoadScene`, Unity keeps an empty ambient probe (0,0,0) and a 1 px black default reflection. Builds behave the same way. The scene's lighting values are identical in every commit; nothing was retuned.
- **Measured (Unity MCP):** direct play probe up (0.136, 0.208, 0.339); menu launch before the fix (0, 0, 0).
- **Fix:** `ArenaEnvironment` (user-owned script on the art prefab) waits one frame in play mode, calls `DynamicGI.UpdateEnvironment()` and renders a sky-only realtime reflection probe (`RuntimeSkyReflection`, culling mask 0, not saved). No lighting, sky, post or material asset changed; teammate files untouched.
- **Verified:** direct play, MainMenu → Challenge and SE417_MainMenu → Play all give the editor probe and a 128 px sky reflection; screenshots match.
- Screenshots (`Library/ClaudeCaptures`): before `light_before_direct.png`, `light_before_from_mainmenu.png`; after `light_after_direct-1.png`, `light_after_from_mainmenu.png`, `light_after_from_se417menu.png`.
- A proper bake (teammate's domain) would also fix it; the runtime fix stays harmless after a bake.

### Results screen

- Shared hook: `EndScreenView.StampAnimation` (optional) and `Seal`. Empty = Level01's original stamp.
- `ChallengeResults` (added by `ChallengeManager`): seal moved outside the title corner, a short stamp (0.35 s delay, scale 1.22 → 1, slight turn), and all gameplay HUD (order slip, timer, hearts, abilities, score card, tutorial cards) fades out on Won/Lost.
- Text: Won shows score, treasures/rare/types and the delivery bonus; Lost names what was missing ("Score goal not reached", "Order not finished", both, or "not served").

### Victory rules (tested)

- Ingredients only: `IsComplete` false, `TryDeliver` false. Score only: `TryDeliver` false. Both: plate opens and delivery wins.

### Score HUD, contrast and Help

- Score card (washi): difficulty, score / goal, progress bar, treasures and rare. The order count was removed (the slip shows it). "Plate open: serve the order!" appears only when the plate is open.
- `ReverieContrast`: faded ink text on Challenge canvases is raised to at least 0.82 alpha.
- Help: compact two-column layout. "To serve" lists live score and order requirements with checkmarks and the plate state. The wrong "The castle plate is open!" help hint was removed. F1 and non-modal behaviour kept.
- No new font characters.

### Spawn spike on the rice ball

- Cause: the scene-load frames last about 0.33 s and the lattice integrated them in one step, pushing a node 0.32 m (53% of the radius) before settling in ~0.4 s.
- Fix: `TemariSoftBody` processes at most 1/20 s per frame (`MaxStepSeconds`). No settings changed; above 20 fps nothing changes.
- Measured after: 0.04 m on the load frames, then the normal resting sag (about 0.12 m with contact spreading).

### Regression

- Level01: original results and stamp, HUD unchanged, no Challenge components, console clean.
- Not re-tested this round: Adventure world map (code untouched), build.

## Difficulty progression (2026-12-22; balance values provisional, not committed)

Backup: `../Blender/backups/Unity_SE417_before_difficulty_20261222_095757/`.

### Values (`Settings/Arena/Challenge.asset`)

Time, hearts, score goal, recipe, collectibles and score bonuses are unchanged. Damage is 1 heart on every difficulty.

| | Easy | Normal | Hard | Impossible |
|---|---|---|---|---|
| Wasabi (Guard / Wanderer / Hunter) | 5 (2/3/0) | 8 (3/5/0) | 12 (4/6/2) | 18 (6/7/5) |
| Speed × | 0.85 | 1 | 1.2 | 1.35 |
| Scale (from the prefab, not cumulative) | 1.5 | 1.5 | 1.5 | 1.5 |
| Sight × / persistence × | 0.8 / 0.7 | 1 / 1 | 1.2 / 1.3 | 1.4 / 1.6 |
| Notice delay × (base 0.4 s) | 1.5 | 1 | 0.75 | 0.5 |
| Knockback × (base 6 / up 3) | 0.8 | 1 | 1.15 | 1.3 |
| Contact slow duration × (base 2 s) | 0.75 | 1 | 1.25 | 1.5 |
| Invulnerability after a hit (s) | 1.5 | 1 | 1 | 0.75 |
| Dokukinoko poison magnitude | 0.6 | 1 | 1.3 | 1.6 |

### Implementation

- New `ChallengeDifficultyPreset` fields: `wasabiScale`, `wasabiNoticeDelay`, `wasabiKnockback`, `wasabiSlowDuration`, `invulnerableSeconds` (-1 = scene value), `poisonMagnitude` (-1 = ArenaInteractiveProps). The defaults are neutral.
- `ChallengeWasabiSpawn` sets the root scale to `prefab scale × wasabiScale`. The collider, model and animator's local hop/squash scale with it. It also scales `eyeHeight` and `navAgentHeight` on the runtime settings copy and seats the sphere on the ground under the point.
- Contact values go into a runtime copy of `HazardSettings` through the new `WasabiHazard.Configure`. The shared asset is unchanged.
- `TemariHealth.ConfigureInvulnerability` is called next to `ConfigureMaxHearts`.
- `DokukinokoReactor` reads the preset magnitude. Refresh stacking and the no-heart-damage design are unchanged.
- `ChallengeManager`: `overrideDifficultyInEditor` is ignored when launched from a menu. `WasabiSpawned` reports the spawned count.
- Difficulty screen: the Wasabi line shows the count and speed (for example "18 · 1.35× speed").
- **Navigation fix:** the runtime NavMesh silently dropped the Unity Terrain, whose build source is a `Terrain` component, not a `Collider`. As a result, arena wasabi had no paths on the ground. It is now opt-in: `WasabiSettings.navIncludeTerrain` → `LevelNavMesh.AgentProfile.includeTerrain`, set only on arena runtime copies. Level01 and Level02 also have terrains and stay on the old path (checked). `LevelNavMesh.LastBuildMilliseconds` records build time.

### Spawn points (18; `Arena_Challenge/.../WasabiSpawns`, priority = index)

Each point lists its position (x, z).

- Easy:
  - 00 Wanderer SouthMeadow (−20, −38)
  - 01 Guard MochiGarden (−30, −24)
  - 02 Wanderer VillageRoad (−28, 32)
  - 03 Wanderer FarBank (20, −15)
  - 04 Guard CaveMouth (17, −66), guarding the Kin-Temari cave
- Normal adds:
  - 05 Wanderer EastRoad (34, 14)
  - 06 Guard TeaBridge (−22, 8); was floating 6 m above the ground, now grounded
  - 07 Wanderer WestRiver (−45, 10)
- Hard adds:
  - 08 Hunter WestSpring (−57.5, 20)
  - 09 Hunter LakeRoad (40, −20)
  - 10 Guard MomentumHills (55, 5)
  - 11 Wanderer CastleNorth (−10, 20)
- Impossible adds:
  - 12 Guard LakeShore (20, −48)
  - 13 Hunter EastRidge (58, 26)
  - 14 Wanderer SouthField (0, −45)
  - 15 Hunter VillageWest (−48, 50)
  - 16 Guard AvocadoApproach (−55, −5)
  - 17 Hunter FordIslet (−35, −50)
- Rules:
  - On the NavMesh at 1.5× size, connected to the player spawn, no overlap.
  - At least 15 m apart.
  - At least 46 m from the player spawn; hunters at least 57 m, since they roam 30 m with up to 18 m sight.
  - No point on Skyblock, in the river bed or at a mandatory pickup. Guards on mandatory routes start only on Impossible (AvocadoApproach).
  - 10 points are new. Old 00–07 were reassigned and renamed (`WasabiSpawn_NN_Variant_Tier_Location`).

### Tests (Unity MCP, Play Mode, editor)

- All four launched from `SE417_MainMenu` through the real buttons: Difficulty → level → Play.
  - Exact counts (5 / 8 / 12 / 18) and variant mix.
  - Scale 1.5 and collider radius 0.93 m. All grounded at start.
  - Speeds, notice, eye/nav height, knockback/slow and invulnerability equal preset × base.
  - Free roam off, damage on, timer running.
- Normal AI values equal the original assets.
- Easy contact test:
  - Each hit took 1 heart; knockback velocity (4.8, 2.4) = 0.8 × (6, 3).
  - The last heart led to Lost, the results screen and Main Menu.
- Hard poison: magnitude 1.3, one stack after refreshes, move ×0.61 / jump ×0.675, no heart loss.
- Impossible navigation: 18/18 moved with complete paths, 0 blocked.
- Spawn camping:
  - The first layout let a hunter (home 35 m from spawn) reach the parked ball. Two hunters were moved.
  - Re-test: 80 s game time parked on spawn, closest wasabi 34.4 m, no damage.
- Direct editor play of the arena: free roam on (no damage, timer paused), as before.
- Level01 / Level02: scale 1, original settings and hazard assets, terrain not in their NavMesh, invulnerability 1 s, console clean.

### Measurements (editor, Unity unfocused; not a build)

- Runtime NavMesh build (terrain included, radius 0.93 m): 498–635 ms from the menu, 199 ms on direct editor play. 423 ms in edit mode. Synchronous, once per arena load, during the intro.
- Impossible CPU, 18 wasabi minus 0, same session, 125–148 frames each:
  - FixedBehaviourUpdate +2.37 ms per frame.
  - Physics.Simulate +2.47 ms per frame.
  - Update +0.22 ms; LateUpdate +0.5 ms.
- Editor frames averaged about 50 ms (about 2.5 physics steps per frame), so about 2 ms per physics step for all 18. The build estimate of about 2–2.5 ms per frame at 60 fps is **not measured**.

### Open

- Wasabi can wade into the river bed: feet up to 1.5 m below the waterline, body about 0.45 m above the water. Water is not excluded from the NavMesh. Not changed.
- Impossible hunters chase at 7.0 m/s. The ball's arena max is 9 m/s and boost 13 m/s.
- NavMesh build is synchronous (up to about 0.6 s hitch, hidden behind the intro). Async building was not added.
- Not tested: manual keyboard play, a build, the full-game `MainMenu` → Challenge path (it uses the same `ChallengeLaunch.Begin`).

## Score-only victory (2026-12-22, not committed)

- **Rule:** `requireRecipe` is off on all four presets (`Settings/Arena/Challenge.asset`; `ResetToDefaults` and the field default match). The score goal alone opens the castle plate (existing `ChallengeManager.AddScore` → `OrderManager.CompleteForTesting` path); delivery then wins.
  - Ingredients stay optional score sources (`ingredientScore` 30). Collection, ball toppings, scoring, bonuses, timers, hearts and difficulty values are unchanged.
- **Text (Challenge only):**
  - Arena recipe `Data/Arena/ShrimpTemari_Arena.asset` is titled "Bonus Toppings".
  - `ChallengeHUD.RelabelOrderSlip` changes the shared slip at runtime: header "BONUS", stamp "PLATE OPEN". `OrderSlipView` and the scene are unchanged.
  - Score card: "Plate open: roll onto it to serve!".
  - Results on a loss: "Score goal not reached" / "Score goal met, but not served in time", and "Ingredients x/3" instead of "Order".
  - `Tutorial_Challenge.asset`: intro step and hint "Toppings" (ingredients add bonus points), the score objective, Help goal and serve note. The Help "order" requirement was removed.
  - With `requireRecipe` on, the code paths show the old texts.
- **Tests (Unity MCP, Play Mode, Normal, target 300, launched from `SE417_MainMenu`).** Pickups were triggered through their own trigger handlers, and the ball was moved onto the plate trigger:

  | Case | Score | Ingredients | Result |
  |---|---|---|---|
  | No points, ball on plate | 0 | 0/3 | Plate closed, no win |
  | All ingredients, low score | 90 | 3/3 | Plate closed, no win |
  | All ingredients + treasures | 320 | 3/3 | Plate opened, won |
  | Zero ingredients | 410 | 0/3 | Plate opened, won |
  | Partial ingredients | 315 | 1/3 | Plate opened, won |
  | Time-out below target | 90 | 3/3 | Lost: "Time's Up! · Score goal not reached" |

  - All three toppings appeared on the ball when collected.
  - Level01 regression: 2/3 ingredients kept the plate closed with the ball on it; 3/3 opened it and won. The slip still reads ORDER / ORDER READY.
  - Console clean.
- **Not tested:** real keyboard play, Level02 (it has no Challenge components and its recipe is unchanged), and the builds.
- **Backup:** `../Blender/backups/Unity_SE417_before_score_only_20261222_105145/`.

## Status

See the "Güncel durum" section of `CLAUDE.md`.

## Challenge balance audit and UX fixes (2026-12-25)

Status: **applied** (values approved by the user). Verified in the editor only; no build, no human play.

### Final values

| | Target | Time | Hearts | Score multiplier | Time bonus /s | Heart bonus | Invulnerability |
|---|---|---|---|---|---|---|---|
| Easy | 600 | 300 s | 6 | 1.0 | 0.5 | 10 | 1.5 s |
| Normal | 1000 | 240 s | 5 | 1.0 | 1.0 | 20 | 1.0 s |
| Hard | 1400 | 200 s | 4 | 1.2 | 1.5 | 30 | 1.0 s |
| Impossible | 1800 | 160 s | 3 | 1.5 | 2.0 | 50 | 1.5 s (was 0.75) |

- Living Shrimp: Uncommon 45 -> **Rare 75** (popup colour follows the table; it has no bubble or ground ring by design). Topping layout unchanged.
- The full-set bonus is removed from Challenge (it was unreachable). The `fullSet` cue field stays so the ArtKit asset is untouched; it is never played. Adventure recipes are unchanged.
- Results card sits on the right with a lighter dim, so the decorated Temari stays visible.

### UI changes

Obsolete Treasures/Rare/Types counters removed from HUD and results; results show ingredient types (of 15), total pickups and Kin-Temari; treasure wording replaced in `Tutorial_Challenge.asset`; pickup popup is larger with an ink shadow; score card has no empty band; AIR JUMP / AIR DASH show keys; arena dash dial shows `[Ctrl] / [RMB]` (Adventure label unchanged).

### Economy

51 ingredients (15 types) 3085 + Kin-Temari 250 = **3335** base points (Hard 4002, Impossible 5003; points are rounded per pickup). Base points needed: Easy 600, Normal 1000, Hard 1167, Impossible 1200.

Route model with Shrimp = 75 (straight-line estimate, not play; regular 6.5 m/s, skilled 8.5 m/s, no enemies, perfect map knowledge, +/-30 %). Base points collectable and delivered:

| | Hard (200 s) regular / skilled | Impossible (160 s) regular / skilled |
|---|---|---|
| All pickups | 1430 / 1940 | 1200 / 1610 |
| Without the waterfall | 1070 / 1505 | 845 / 1250 |
| Without Skyblock | 1410 / 1860 | 1185 / 1560 |
| Without Legendary | 1270 / 1705 | 1090 / 1435 |
| Without all three | 1065 / 1455 | 825 / 1215 |

In the model a skilled player can reach Hard and Impossible without any single mandatory route. Margins are thin: Impossible without the waterfall is 4 % above the need (1 % without all three), and a regular player on Hard without the waterfall is 8 % short.

### Validation (2026-12-25)

EditMode tests all passed. Editor Play Mode: the four presets read their values at runtime; Shrimp scores 75 / 75 / 90 / 112 and a repeat scores again; a Normal win and a Hard loss screen were produced by **direct calls** (collect, teleport to the plate, damage), so this is UI validation and not gameplay. Screenshots in `D:\Temari_Builds\Economy_20261225\ui\` (1920x1080 only). The earlier bot logs in that folder are supporting evidence, not human play.

Not verified: manual play, elevated and hidden pickup reachability, living shrimp chase, castle return difficulty, other aspect ratios, performance, player build. A Shrimp collected alone sits low on the ball and is barely visible (existing R1 layout).
