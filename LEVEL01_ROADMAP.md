# Level01 Roadmap — Gameplay & Visual Refinement

Planned refinement work for `Level01_Kitchen`, after the M1/M2 mechanics.

## Working rules

- Work on **one phase at a time**, and start a phase only after the user approves it.
- Preserve all manual Blender and Unity modifications and every existing mechanic.
- Keep Level02 (Momentum Arena) untouched.
- Never commit or push. The user handles Git manually. Suggested commit messages are in English (Conventional Commits) and carry no Claude/Anthropic co-author trailer.
- Report test results honestly. Keep play-mode tests separate from static checks.

## Status

| Phase | Topic | Status |
|---|---|---|
| 1 | Player Physics | Completed (approved after manual playtest, 2026-12-13) |
| 2 | Blender Art | Completed 2026-12-14 (Mochi, Wasabi and Sakura shell integrated into Unity) |
| 3 | Lighting & Materials | Completed 2026-12-14 (golden-hour sky, lighting, post-processing and material pass) |
| 4 | Soy Sauce | Completed 2026-12-14 (visual immersion, calm surface, splashes, temporary rice coating, drips) |
| 5 | Interactive Environment | Deferred 2026-12-14 (plan saved; paused for the SE417 open-arena level) |
| 6 | Ingredients & Recipes | Planned |
| 7 | Tutorial & HUD | Planned |
| 8 | Character Animation | Planned (Wasabi model approved 2026-12-14; animation refinements deferred here) |

## Phase 1 — Player Physics

- [x] Excessive acceleration.
- [x] Abrupt speed loss after dash.
- [x] Excessive horizontal jump distance and airborne momentum.
- [x] Excessive Mochi bounce force.
- [x] Player, camera and environment scale perception (evaluated only; nothing resized, camera proposal 7.2 → ~6.0 not applied).

Notes (2026-12-12, approved 2026-12-13; these are the approved settings — do not change without approval):
- 2026-12-12 manual playtest tuning: accelerationScale 0.65 → 0.85, accelerationFalloff 0.55 → 0.25 (0 → 4.75 m/s in 0.50 s).
- Level01 only: new fields in `RiceBallPhysicsSettings` (Hızlanma / Dash çıkışı / Havada momentum) and Mochi values in `PropSettings`. `TemariSettings` (shared with Level02) is unchanged.
- Fallback: the original values are `accelerationScale 1`, `accelerationFalloff 0`, `dashExitSpeedKeep 0`, `boostInAir on`, `jumpSpeedSoftCap 0`, `jumpOverSpeedKeep 1`, `airOverSpeedDrag 0`; Mochi `3 / 4 / 0.85`. Turning off `RiceBallPhysics.enabled` restores the full original controller.
- Backup: `../Blender/backups/Unity_before_phase1_physics_20261212_213308/`.
- `TemariInput.Simulated` (editor only) lets the Unity MCP bot press keys in play-mode tests; it is not in builds.

## Phase 2 — Blender Art

- [x] Soft, organic Mochi shapes with visible flour/starch textures. **Completed in Blender (approved 2026-12-13); integrated into Unity 2026-12-14 (Build Level, materials verified; bot bounce test 6/6).** Shapes saved to v11 at 05:09 (backup `../Blender/backups/Temari_Kitchen_v11_before_phase2_mochi_20261213_041441.blend`); the approved materials and decals are saved as `Temari_Kitchen_recovered_v12.blend`. v11 is unchanged and kept as the backup. Not exported to Unity.
  - 2026-12-13 material refinement (approved, saved to v12): finer, less patchy starch maps, a weaker normal map, and `KM_FlourDust` residue decals on the Wagashi plate and tray (inside `KIT_Wagashi_Set`, 3 mm above the wood, no collider). Backup `../Blender/backups/Temari_Kitchen_v11_before_mochi_material_refine_20261213_053427.blend`.
  - **Unity material setup (for later integration, Standard shader):**

    | Material | Albedo (sRGB) | Metallic (R = 0, A = smoothness) | Normal map | Settings |
    |---|---|---|---|---|
    | `KM_Mochi` | `T_MochiStarch_White` | `T_MochiStarch_MetallicSmoothness` | `T_MochiStarch_Normal` | Smoothness Source: Metallic Alpha; Smoothness 1 (map range 0.02–0.20); normal scale 0.6–0.8 |
    | `KM_MochiSakura` | `T_MochiStarch_Sakura` | same | same | same |
    | `KM_MochiYomogi` | `T_MochiStarch_Yomogi` | same | same | same (new material in Unity) |
    | `KM_FlourDust` | `T_FlourDust` (alpha) | — | — | Rendering Mode **Fade**, Smoothness 0.05, cast shadows **Off**, receive shadows on |

    - Texture import: albedo sRGB on; MetallicSmoothness sRGB **off** with Alpha Source "Input Texture Alpha"; Normal type Normal map (OpenGL, no flip); all 1024 px, Mipmaps on, Aniso 4. `T_FlourDust` 512 px, Alpha Is Transparency on, Wrap **Clamp**.
    - Tiling 1/1: the Blender UVs are in world metres (1 tile ≈ 1 m on gameplay mochi; the decals use one quarter of the atlas each).
    - `KitchenSetupTool` applies this table once per material (`MochiStarch`, `FlourDust`, label `TemariMochiPreset_v1`); later manual edits in Unity are kept.
    - `T_MochiStarch_Rough` is the Blender roughness map (= 1 − smoothness); Unity does not need it.
- [x] Larger, lighter-green and more threatening Wasabi design. **Completed in Blender (approved 2026-12-14); integrated into Unity 2026-12-14 (see below). Remaining animation refinements are deferred to Phase 8.** Approved design: the Tripo mesh `wasabi character 3d model.006` in `C:\Users\enfal_3mm7nhb\OneDrive\Masaüstü\Wasabi.blend`, with the face painted into its texture. The earlier `PROP_Wasabi_Kitchen` / shape-keyed face attempts are superseded. Level02 `Hazard_Wasabi` is unchanged.
  - **Texture face layers (done, saved 2026-12-14 00:24):** `UV_Face` + 4K base, 11 straight-alpha layers (`T_WasabiFace_*`, 2048 px), masks and pivots; geometry, UV0 and the original texture untouched.
  - **2026-12-14 (pack + animation material, saved):**
    - All `T_Wasabi*` images packed into `Wasabi.blend`; the external PNGs in `../Blender/textures/custom/Wasabi` are kept (eye layers and masks rewritten there; previous versions in `../Blender/backups/Wasabi_face_layers_png_before_anim_20261214_003536/`). Blender backup: `Wasabi_before_pack_anim_20261214_002614.blend`.
    - Eye layers rebuilt for animation (same look): the iris is an ellipse fit, separated from the static upper line, with fill behind it. Rest matches the approved face (texture error mean 0.09/255; render diff vs the original material mean 0.09/255, edge pixels max 36/255).
    - `M_Wasabi_FaceAnim` (object-linked slot; mesh material unchanged): object properties `face_blink` 0..1, `face_look_x`/`face_look_y` −1..1. Look shifts pupil + highlight inside the eye clip mask. Blink lowers the upper line using `T_WasabiFace_LidMap` (float EXR, Non-Color: R = lid edge − v, G = lid travel, UV units). CPU reference: scratchpad `wasabi_face_anim_sim.py`.
    - Preview: 72 frames at 24 fps (look right, blink, look left, look up, blink), action `Wasabi_FacePreview` (fake user, not assigned). Output in `Library/ClaudeCaptures/wasabi_face_anim/`.
    - Known: the flat inset quad in the right eye shows as a lighter patch while the eye is closed (geometry, not touched); the closed eye keeps the outer contour stroke; at full look, thin fill slivers can appear at the eye edge (preview uses ±0.6).
  - **Eye cleanup + gaze sync (saved 2026-12-14 02:35, on top of the user's manual white/line/pupil edits):**
    - Backups: blend `../Blender/backups/Wasabi_before_eyefix_gaze_save_20261214_023450.blend` (and `Wasabi_user_white_cleanup_before_test_20261214_015717.blend`); the user's packed textures `Wasabi_user_edited_packed_textures_20261214_021617/`; old external PNGs `Wasabi_external_png_before_sync_20261214_021617/`.
    - Textures (both eyes): line scratch islands and thin hooks under the pupil removed; clip mask (`T_WasabiFace_Masks` R/G) smoothed + anti-aliased with the same shape and limited to the painted eye; eye-white holes filled and the white hidden under the pupil recoloured from the visible white; pupil scraps outside the iris ellipse removed, interior patches smoothed (dark median kept); EyeR pupil alpha ring under the highlight closed. Highlight layers untouched. All 14 `T_WasabiFace_*` packed images match their external PNGs (verified, ≤ 0.5/255).
    - Gaze: the shared UV offset (0.035 / 0.022 per unit) was replaced by per-eye offsets from each eye's surface direction, so both pupils move toward the same world target. Ranges (world cm at ±1): nasal 0.28, temporal 0.45, up 0.15, down 0.40; highlight follows the pupil at 25 % so it never leaves the pupil or the clip. Values are on `M_Wasabi_FaceAnim` as `gaze_*` custom properties (UV vectors per eye/direction) for the Unity shader.
    - Checked: center / left −1 / right +1 renders. Texture-space check: pupil-on-white ≥ 84 % of rest and highlight ≥ 99 % in all 8 directions. Vertical and diagonal gaze were not rendered.
  - **Unity integration (2026-12-14, Level01 scene saved; no Build Level):**
    - `Assets/Art/Blender/Characters/Wasabi_Kitchen.fbx` + `Textures/T_WasabiKitchen_BaseColor.png` (matches `T_Wasabi_Base_4K` in `Wasabi.blend`, mean diff 0.003).
    - **Exported UV mapping (verified in the FBX and Unity mesh):** `UV_Wasabi` (4K base) = TEXCOORD0, `UV_Face` (face layers) = TEXCOORD1, `UV_Tripo` (original Tripo UV) = TEXCOORD2. The export order differs from the layer order in `Wasabi.blend`.
    - `M_Wasabi_Kitchen.mat`: Standard shader, base texture on TEXCOORD0, smoothness 0.3, metallic 0. (A first attempt read TEXCOORD1 and scrambled the face; fixed.)
    - `Assets/Prefabs/Hazards/Hazard_Wasabi_Kitchen.prefab`: variant of `Hazard_Wasabi`. Model at scale 5 (≈ 1.49 m wide, 1.28 m tall; the ball is 1.2 m). SphereCollider radius 0.62 (slightly inside the 0.745 visual half-width). The old PROP visuals are inactive only in the variant. `RiceCling.surfaceRoot` = the new model (ellipsoid fallback; mesh not Read/Write).
    - `Assets/Settings/WasabiSettings_Kitchen.asset` (Level01 only): navAgentHeight 0.9 → 1.3. NavMesh roam area 142 → 117 m². `Hazard_Wasabi`, `WasabiSettings` and Level02 are unchanged.
    - The scene's `Wasabi` keeps its name, so Build Level still finds it: it only moves it to `SPAWN_Wasabi` (ledger rules) and ensures its `ZoneConstraint` (`Zone_Wasabi`, forbidden `Zone_PlateDais`; restored after the swap). Build Level never re-instantiates it. **Do not run the old Temari > Apply Blender Visuals in Level01:** it rebuilds `Hazard_Wasabi` from the scene's `Wasabi` object.
    - Play-mode tests (Unity MCP): the face renders correctly at runtime; smoke test Notice → Chase → hit in 1.7 s, hearts 5 → 4, knockback 3.8 m/s, Console clean. Not tested: longer chases, the rice-throw slow, Level02.
    - Phase 8 assets stay only in `Wasabi.blend` and `../Blender/textures/custom/Wasabi` (face layers, `M_Wasabi_FaceAnim`, `Wasabi_FacePreview`); nothing of them was imported.
- [x] Inspect and remove unintended geometry inside Sakura foliage. **Done 2026-12-14 (saved as `_v13.blend`, not exported):** `ART_Sakura_Hero_Shell` had been left at x 0 when the hero wood and cards moved +3.862 m in v10; only 42% of it sat under the cards and dark blobs showed over the roof. Shifted +3.862 x (object location only; mesh, UVs, wind colours and materials unchanged), so coverage is now 95%. Exported 2026-12-14 03:09 and integrated; in Unity the shell bounds sit ≈ 0.15 m from the cards (static check). No stray or embedded geometry was found in the other trees; the root pieces and knot are intentional and kept.
- [ ] New ingredient and appetizing completed sushi models.

## Phase 3 — Lighting & Materials

**Completed 2026-12-14 (Level01 only; Level02 and MainMenu do not reference any of the assets below).**

**Art direction (keep):** cozy golden hour / early sunset. Peach, pink and lavender sky with soft clouds; low golden sun with long, soft shadows; cool ambient shadows to balance the warm sunlight; noticeable warm lantern and window glow; lush green distant hills with light atmospheric depth. Avoid strong orange grading, heavy fog, crushed shadows and overexposure. Warmth comes from the lights, not from colour grading.

- [x] Remove unwanted foggy, dark and washed-out appearance.
- [x] Improve natural lighting, shadows, shaders and material richness.
- [x] Reduce the dry appearance of surfaces.
- [x] Improve collectible ingredient visibility and highlights. Only colours and gloss were tuned. Collectibles are still placeholder shapes; new models come in Phase 6.

**Sky:** new shader `Assets/Art/Shaders/TemariStylizedSky.shader` (`Temari/StylizedSky`, no textures) with material `Assets/Art/Materials/Environment/M_Sky_Level01.mat`, used as Level01 `RenderSettings.skybox`.
- Gradient and sun glow.
- Domain-warped clouds that shade themselves and drift slowly.
- Two hazy ridge layers of distant mountains.
- Golden-hour values:
  - Sky gradient: zenith (0.46, 0.52, 0.78), horizon (1, 0.76, 0.64), power 0.45.
  - Sun: colour (1, 0.78, 0.52), glow 1.1.
  - Clouds: lit (1, 0.82, 0.78), shadow (0.66, 0.58, 0.78), coverage 0.44.
  - Mountains: far (0.42, 0.58, 0.50), near (0.27, 0.46, 0.30), height 0.11, haze 0.38.
- If the procedural sky ever looks artificial, use a ready-made stylized skybox asset instead of refining it again; ask before importing.

**Lighting (Level01 scene):**
- Sun: elevation 20° (yaw 325), colour (1, 0.82, 0.62), intensity 1.15, shadow strength 0.72.
- Ambient (Trilight):
  - Sky (0.52, 0.54, 0.70).
  - Equator (0.66, 0.58, 0.56).
  - Ground (0.30, 0.26, 0.26).
- Fog (ExponentialSquared): colour (0.88, 0.74, 0.70), density 0.0032.
- Lanterns: 10 interior and street lanterns plus 2 andon, colour (1, 0.70–0.72, 0.44–0.46), intensity ×1.35. Hearth and kamado fire lights unchanged.
- `Kitchen_ReflectionProbe` re-rendered.
- `KitchenSetupTool.SetupEnvironment` writes environment values only once (ledger), so Build Level keeps these values.

**Post-processing (`Assets/Settings/Kitchen_PostProcess.asset`):**
- Bloom: 1.2, threshold 1.0.
- Colour grading (Neutral tonemapper):
  - Temperature +3, tint +2.
  - Saturation 12, contrast 12.
  - Post exposure 0.05.
- AO: MSVO 0.5, colour (0.10, 0.09, 0.12).
- Vignette: 0.18.

**Materials (`Assets/Art/Materials/Blender`):** `KitchenSetupTool` configures each material only once (label `TemariKitchenPreset_v4`), so Build Level keeps these edits. This was confirmed from the code; Build Level was not run.
- `KM_GardenGrass`: colour (0.66, 0.86, 0.50). This turns the far hills green, together with `KIT_Hill_01–04` and `KIT_Ground_Garden`.
- Window and lantern glow:
  - `KM_Shoji`: emission (1, 0.80, 0.55) × 0.62.
  - `KM_LanternPaper`: emission (1, 0.78, 0.52) × 1.7.
- Wood smoothness:
  - Hinoki/HinokiAlt/DarkWood/TerracePlanks/EngawaPlanks 0.2.
  - CounterTop/CounterRim/PaleBoard 0.34.
  - `M_WoodHoney`/`M_WoodDark` 0.32.
- Ceramic: glazes and ceramics 0.8; `M_PlateCeramic` 0.6 (at 0.8 the sun glare washed the plate out).
- Fabric: `M_SakuraFabric` 0.1.
- Food:
  - Brighter colours and fresh gloss on carrot, persimmon, eggplant, kabocha, cabbage, sweet potato and negi.
  - Small gloss increase on daikon, shiitake and avocado.

**Tested (Unity MCP, Play Mode):**
- Three fixed camera views (kitchen interior, Sakura terrace, serving area). Screenshots are in `Library/ClaudeCaptures/phase3/`; the final set is `*_mat`.
- Console clean.
- Not tested: real keyboard play-through, performance profiling.

**Unresolved: foliage preview issue.** In positioned (fixed-camera) captures through `manage_camera`, the hero sakura canopy renders pure white. This happens both in Edit Mode and in Play Mode with a positioned camera. The same canopy renders pink in the normal gameplay camera.
- The white canopy stays even with all old lighting, ambient, fog and post values restored and the default skybox, so the Phase 3 changes did not cause it.
- Root cause not found. The most likely cause is a camera or capture-path difference affecting the `Temari/Foliage` shader, for example the global `_TemariWind` or a camera depth/HDR setting.
- Judge foliage only from the gameplay camera until this is investigated.

**Backups:**
- `../Blender/backups/Unity_Level01_before_phase3_lighting_20261214_051034/`
- `Unity_Level01_before_golden_hour_*`
- `Unity_Level01_before_phase3_materials_*` (all 136 `Materials/Blender` assets)

## Phase 4 — Soy Sauce

Completed 2026-12-14. All values are in `Assets/Settings/SoySauceSettings.asset` (`SoySauceSettings`). Player physics, bowl geometry and collider, lighting and Level02 are unchanged.

- [x] Interactive liquid physics, displacement, splashes and partial immersion instead of simple circular ripples.
- [x] Soy sauce coating on rice grains, wetness, gloss and dripping.

**Liquid (`SoySauceSurface` on `GP_SoySauce_Liquid`, shader `Temari/SoySauce`, material `AM_SoySauce`):**
- Surface at y 10.20, below the rim (10.235). Heightfield waves: broad, damped displacement driven by the ball, with surface tension and blurred sources. The resting surface is nearly flat and glossy (single weak micro-ripple octave). Max wave height 0.03.
- **Visual-only immersion** (user-approved option 1): the bowl collider lid is kept, so the ball physically rolls on it. The visual (`ToppingAnchor` and `TemariSoftBody.VisualOffset`) sinks smoothly about 7 cm and is clamped against the bowl's inner profile (no clipping through the bottom or rim). Ingredients and soft-body deformation stay in sync. Rigidbody, collider, movement and camera are unchanged.
- `TemariSoftBody` got `VisualOffset`, `FloatWeight` and `VisualRadius`. With the default values its behaviour is unchanged.

**Splashes and drips (`SoyDroplets`, `M_SoyDroplet`):** speed-dependent splashes above 1.2 m/s, plus an entry ring. Drops falling back into the sauce dent the surface; drops landing elsewhere flatten and fade. Drawn with GPU instancing (no GameObjects, colliders or Rigidbodies). After the ball leaves the bowl, the lowest wet grains drip for about 3 s.

**Rice coating (`TemariSoyCoating`, shader `Temari/RiceSoyCoat`):**
- Added to the Temari at runtime and set up on first contact; until then the rice is unchanged.
- The 922 grains are tracked individually, and only grains below the liquid surface are stained.
- Stain builds up with repeated dips. Per-grain absorption gives an organic look.
- Stored in vertex colours, so the coating follows rotation and soft-body deformation.
- **Temporary:** after leaving the sauce, each grain fades with a random delay (wet gloss first, then the brown stain). The rice is fully restored within `coatingSeconds` (10 s). Re-entering refreshes the coating.
- Ingredients and `TemariDirt` are not touched.

**Tested (Unity MCP, Play Mode, scripted driver):**
- Immersion of 0.070 m; the rim clamp is smooth.
- Coverage builds up with rolling (0 → 0.42 in 4 s).
- Fade: 448 stained grains → 0 about 9.5 s after exit. Re-entry re-coats immediately.
- Console clean.

**Not tested:** real keyboard play, coating with collected ingredients on the ball, per-frame cost.

**Known:** the bowl collider lid (10.23) makes a fast entry from the counter (8 m/s) bounce over the bowl. This is unchanged.

**Backup:** `../Blender/backups/Unity_Level01_before_phase4_soy_20261214_184922/`

## Phase 5 — Interactive Environment

**Status: deferred (2026-12-14).** Paused before any implementation so the team can prioritise the SE417 university project (a new standalone open-arena level). No Phase 5 code or scene changes were made. Resume from the plan below only after user approval.

- [ ] Scatterable Prep Mochi decorations and boxes on Dansu Steps.
- [ ] Soft collision reactions.
- [ ] Interactive salon furniture and decorations.

**Inspection (2026-12-14):**
- **Prep Mochi:** `KIT_Wagashi_Set` (on Dansu Step1, y 12) is one mesh: 11 small mochi (≈0.47 × 0.30 m), two trays, a large display mochi and flour dusts. Its collider (`KIT_Wagashi_Set_COL`) is 3 boxes around the trays and the display.
- **Dansu:** both steps share one top at y 12. The route enters from the east ramp to `GP_Mochi_01` (−25.9, −7.5) and `Checkpoint_04`. Guards on the west and north. `Push_MasuBox_01` is a gameplay box on the counter and stays unchanged. The masu mesh (`GP_MasuBox_01` visual) can be reused.
- **Salon:** `KIT_Salon_Furniture` is one mesh with 75 islands: 6 zabuton, 2 low tables with tea sets, a floor lacquer tray, a standing shoji screen, an ikebana vase, a bonsai and a bamboo basket. Its collider has 6 boxes (tables, screen, vase, bonsai, basket); the zabuton have none. The andon lanterns are separate objects. Wasabi patrols the salon.

**Saved plan (each step needs separate approval):**
1. **Shared system (new files).**
   - `InteractiveProp`: Rigidbody preset, return-home, impact events for audio, soft squash.
   - `MeshIslandSplitter`: splits chosen islands out of a combined mesh at runtime. The remainder stays static, and their static collider boxes are removed. FBX and Blender are untouched; the component survives Build Level as a scene override.
   - Values go in a new `InteractivePropSettings.asset`. Material presets:

     | Preset | Mass | Friction | Bounce | Behaviour |
     |---|---|---|---|---|
     | Mochi | 0.15 | 0.9 | 0.1 | squash, flour puff |
     | Wooden box | 2–4 | 0.5 | 0.05 | can topple |
     | Ceramic | 0.3 | 0.4 | 0.15 | — |
     | Cushion | 0.8 | 0.9 | 0 | no tipping, squash |
     | Table | 25 | 0.8 | 0 | slides only |

   - Safety: capped `maxDepenetrationVelocity` and sleep thresholds. Props that fall off, or enter `ZONE_PlateDais` or the koshi entrance, return home after a delay while the ball is away.
2. **Prep Mochi:** the 11 small mochi scatter, squash and puff flour (existing puff). They return home if they fall off the dansu. Trays, the display mochi and the flour dusts stay static.
3. **Dansu boxes:** 3 scaled masu boxes stacked in the west corner of Step1 (≈ −27.8, −12; off route). They can be pushed and toppled, and return home if they fall. `PushableBox` is unchanged.
4. **Salon:**
   - Zabuton can be pushed and squash when rolled over.
   - Tea sets and trays topple and can fall off the tables.
   - Tables are heavy and slide only slightly.
   - The shoji screen, vase, basket and andon lanterns wobble on a spring (with a slight light flicker on the lanterns).
   - The bonsai and `KIT_Salon_Byobu` stay static.
   - Check that the route, Wasabi's NavMesh and the path to the plate stay clear.
5. **Test (Unity MCP, Play Mode):** bot impacts, route sweep (plate and High Shelf), stability and a gameplay preview. Save the scene only after approval.

Preserve player physics, soy sauce, lighting, Blender, FBX and Level02. No Build Level, commit or push.

**Backup:** `../Blender/backups/Unity_Level01_before_phase5_interactive_20261214_214741/` (scene, `PropSettings`, Props scripts, `KitchenSetupTool`).

## Phase 6 — Ingredients & Recipes

- [ ] Expand ingredient variety and sushi recipes.
- [ ] Improve completed sushi appearance.
- [ ] Integrate additional ingredients into the existing map and order system.

## Phase 7 — Tutorial & HUD

- [ ] Initial controls HUD.
- [ ] Contextual tutorial tips throughout Level01.
- [ ] Teach pushable boxes, shrimp capture, Mochi, moving Senbei, steam lifts, Wasabi and serving mechanics.

## Phase 8 — Character Animation (future)

The Level01 Wasabi model was approved and integrated on 2026-12-14 (Phase 2: `Hazard_Wasabi_Kitchen`). Level02 keeps its original `Hazard_Wasabi`.

- [x] Import the approved Wasabi FBX (three UV sets) and build the dedicated prefab (done in Phase 2).
- [ ] Built-in face shader (`Assets/Art/Shaders`) reproducing `M_Wasabi_FaceAnim`: base on TEXCOORD0 (`UV_Wasabi`), face layers + masks + lid map on TEXCOORD1 (`UV_Face`). It replaces Standard on `M_Wasabi_Kitchen.mat`.
- [ ] Facial controller driven by the existing `WasabiAnimator` / AI states: blink loop through `face_blink` (no new expressions).
- [ ] Pupil tracking toward the player through `face_look_x/y` (clamped).
- [ ] Verify that the face follows body squash, stretch, hop and yaw without clipping or detaching.
- [ ] Optional LOD (lower body density) if profiling requires it.
- [ ] Deferred from Phase 2 (Wasabi face):
  - Render-check vertical and diagonal gaze.
  - The right eye's flat inset quad shows as a lighter patch while the eye is closed (geometry).
  - The closed eye keeps the outer contour stroke.
  - A small dark outline end at the EyeR lower-right corner shows during gaze.
  - The blocky shading in the EyeR white comes from the mesh, not the texture.
