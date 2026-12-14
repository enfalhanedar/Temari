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
| 2 | Blender Art | In progress — Mochi (v12) and Wasabi (`Wasabi.blend`) art complete, not exported; Sakura cleanup next |
| 3 | Lighting & Materials | Planned |
| 4 | Soy Sauce | Planned |
| 5 | Interactive Environment | Planned |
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

- [x] Soft, organic Mochi shapes with visible flour/starch textures. **Completed in Blender (approved 2026-12-13); Unity material integration pending.** Shapes saved to v11 at 05:09 (backup `../Blender/backups/Temari_Kitchen_v11_before_phase2_mochi_20261213_041441.blend`); the approved materials and decals are saved as `Temari_Kitchen_recovered_v12.blend`. v11 is unchanged and kept as the backup. Not exported to Unity.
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
    - `KitchenSetupTool.Configure` currently sets only `_MainTex` and `_Glossiness 0.04` for `KM_Mochi*`. Integration must add `_MetallicGlossMap`, `_BumpMap` (+ `_NORMALMAP`, `_METALLICGLOSSMAP` keywords) and the Fade setup for `KM_FlourDust`, or these values are overwritten on the next Build Level.
    - `T_MochiStarch_Rough` is the Blender roughness map (= 1 − smoothness); Unity does not need it.
- [x] Larger, lighter-green and more threatening Wasabi design. **Completed in Blender (approved 2026-12-14); not exported. Remaining animation refinements are deferred to Phase 8.** Approved design: the Tripo mesh `wasabi character 3d model.006` in `C:\Users\enfal_3mm7nhb\OneDrive\Masaüstü\Wasabi.blend`, with the face painted into its texture. The earlier `PROP_Wasabi_Kitchen` / shape-keyed face attempts are superseded. Level02 `Hazard_Wasabi` is unchanged.
  - **Texture face layers (done, saved 2026-12-14 00:24):** `UV_Face` + 4K base, 11 straight-alpha layers (`T_WasabiFace_*`, 2048 px), masks and pivots; geometry, UV0 and the original texture untouched.
  - **2026-12-14 (pack + animation material, saved):**
    - All `T_Wasabi*` images packed into `Wasabi.blend`; the external PNGs in `../Blender/textures/custom/Wasabi` are kept (eye layers and masks rewritten there; previous versions in `../Blender/backups/Wasabi_face_layers_png_before_anim_20261214_003536/`). Blender backup: `Wasabi_before_pack_anim_20261214_002614.blend`.
    - UV order (FBX → Unity): UV0 `…_NewUVMap` (Tripo, original) = TEXCOORD0, `UV_Wasabi` (4K base) = TEXCOORD1, `UV_Face` (face layers) = TEXCOORD2. A Unity face shader must read the face layers from TEXCOORD2 (uv3). TEXCOORD1 would only matter for lightmaps, which a dynamic character does not use.
    - Eye layers rebuilt for animation (same look): the iris is an ellipse fit, separated from the static upper line, with fill behind it. Rest matches the approved face (texture error mean 0.09/255; render diff vs the original material mean 0.09/255, edge pixels max 36/255).
    - `M_Wasabi_FaceAnim` (object-linked slot; mesh material unchanged): object properties `face_blink` 0..1, `face_look_x`/`face_look_y` −1..1. Look shifts pupil + highlight inside the eye clip mask. Blink lowers the upper line using `T_WasabiFace_LidMap` (float EXR, Non-Color: R = lid edge − v, G = lid travel, UV units). CPU reference: scratchpad `wasabi_face_anim_sim.py`.
    - Preview: 72 frames at 24 fps (look right, blink, look left, look up, blink), action `Wasabi_FacePreview` (fake user, not assigned). Output in `Library/ClaudeCaptures/wasabi_face_anim/`.
    - Known: the flat inset quad in the right eye shows as a lighter patch while the eye is closed (geometry, not touched); the closed eye keeps the outer contour stroke; at full look, thin fill slivers can appear at the eye edge (preview uses ±0.6).
  - **Eye cleanup + gaze sync (saved 2026-12-14 02:35, on top of the user's manual white/line/pupil edits):**
    - Backups: blend `../Blender/backups/Wasabi_before_eyefix_gaze_save_20261214_023450.blend` (and `Wasabi_user_white_cleanup_before_test_20261214_015717.blend`); the user's packed textures `Wasabi_user_edited_packed_textures_20261214_021617/`; old external PNGs `Wasabi_external_png_before_sync_20261214_021617/`.
    - Textures (both eyes): line scratch islands and thin hooks under the pupil removed; clip mask (`T_WasabiFace_Masks` R/G) smoothed + anti-aliased with the same shape and limited to the painted eye; eye-white holes filled and the white hidden under the pupil recoloured from the visible white; pupil scraps outside the iris ellipse removed, interior patches smoothed (dark median kept); EyeR pupil alpha ring under the highlight closed. Highlight layers untouched. All 14 `T_WasabiFace_*` packed images match their external PNGs (verified, ≤ 0.5/255).
    - Gaze: the shared UV offset (0.035 / 0.022 per unit) was replaced by per-eye offsets from each eye's surface direction, so both pupils move toward the same world target. Ranges (world cm at ±1): nasal 0.28, temporal 0.45, up 0.15, down 0.40; highlight follows the pupil at 25 % so it never leaves the pupil or the clip. Values are on `M_Wasabi_FaceAnim` as `gaze_*` custom properties (UV vectors per eye/direction) for the Unity shader.
    - Checked: center / left −1 / right +1 renders. Texture-space check: pupil-on-white ≥ 84 % of rest and highlight ≥ 99 % in all 8 directions. Vertical and diagonal gaze were not rendered.
- [x] Inspect and remove unintended geometry inside Sakura foliage. **Done 2026-12-14 (saved as `_v13.blend`, not exported):** `ART_Sakura_Hero_Shell` had been left at x 0 when the hero wood and cards moved +3.862 m in v10; only 42% of it sat under the cards and dark blobs showed over the roof. Shifted +3.862 x (object location only; mesh, UVs, wind colours and materials unchanged), so coverage is now 95%. No stray or embedded geometry was found in the other trees; the root pieces and knot are intentional and kept.
- [ ] New ingredient and appetizing completed sushi models.

## Phase 3 — Lighting & Materials

- [ ] Remove unwanted foggy, dark and washed-out appearance.
- [ ] Improve natural lighting, shadows, shaders and material richness.
- [ ] Reduce the dry appearance of surfaces.
- [ ] Improve collectible ingredient visibility and highlights.

## Phase 4 — Soy Sauce

- [ ] Interactive liquid physics, displacement, splashes and partial immersion instead of simple circular ripples.
- [ ] Soy sauce coating on rice grains, wetness, gloss and dripping.

## Phase 5 — Interactive Environment

- [ ] Scatterable Prep Mochi decorations and boxes on Dansu Steps.
- [ ] Soft collision reactions.
- [ ] Interactive salon furniture and decorations.

## Phase 6 — Ingredients & Recipes

- [ ] Expand ingredient variety and sushi recipes.
- [ ] Improve completed sushi appearance.
- [ ] Integrate additional ingredients into the existing map and order system.

## Phase 7 — Tutorial & HUD

- [ ] Initial controls HUD.
- [ ] Contextual tutorial tips throughout Level01.
- [ ] Teach pushable boxes, shrimp capture, Mochi, moving Senbei, steam lifts, Wasabi and serving mechanics.

## Phase 8 — Character Animation (future)

The Level01 Wasabi model was approved on 2026-12-14 (Phase 2); this phase starts with its export. Level02 keeps its original `Hazard_Wasabi`.

- [ ] Import the approved Wasabi FBX (three UV sets) and build the dedicated prefab.
- [ ] Built-in face shader (`Assets/Art/Shaders`) reproducing `M_Wasabi_FaceAnim`: base on TEXCOORD1, face layers + masks + lid map on TEXCOORD2.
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
