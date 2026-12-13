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
| 2 | Blender Art | In progress — Mochi saved to v11 (2026-12-13), not exported to Unity |
| 3 | Lighting & Materials | Planned |
| 4 | Soy Sauce | Planned |
| 5 | Interactive Environment | Planned |
| 6 | Ingredients & Recipes | Planned |
| 7 | Tutorial & HUD | Planned |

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

- [ ] Soft, organic Mochi shapes with visible flour/starch textures. (2026-12-13: saved to `Temari_Kitchen_recovered_v11.blend` 05:09 with user approval; not exported to Unity. Backup `../Blender/backups/Temari_Kitchen_v11_before_phase2_mochi_20261213_041441.blend`.)
- [ ] Larger, lighter-green and more threatening Wasabi design.
- [ ] Inspect and remove unintended geometry inside Sakura foliage.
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
