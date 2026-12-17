# SE417 World Design V2 (future roadmap, not implemented)

Recorded 2026-12-17. **Nothing here is implemented yet.** All ideas, scales and dimensions are provisional and will change during design and playtesting. Each item starts only with the user's approval.

Current state for reference: the arena geometry is Blender v04 (`Desktop/Temari_SE417_Arena_v04.blend`), integrated into Unity on 2026-12-16. See `SE417_ARENA.md`.

## Ground rules

- **Keep v04 as a backup.** Make any V2 world work in a new Blender file (v05 or later), never by overwriting v04.
- **Tool split:**
  - Blender: gameplay geometry and collision.
  - Tripo: selected decorative assets only.
  - Unity: environmental effects (water, particles, wind, light, post).
- **Preserve what was approved:**
  - movement and camera,
  - the rice lattice soft body,
  - Sakura River staining,
  - the player's physical size (radius 0.6).
- **Ownership:** the existing split in `SE417_ARENA.md` still applies. Materials, sky, lighting and VFX belong to the teammate.

## Main menu

- Redesign the main menu as a cinematic Japanese fantasy environment: a live 3D backdrop with a slow camera instead of a flat panel.

## Scale and landmarks

- Rework environmental scale relative to Temari so the ball feels small in a large world.
- Enlarge the shrimp, Wasabi, torii, mochi, buildings and serving plate. Gameplay values such as collider sizes and speeds are rebalanced with them.

## Layout

- Elevated platforms and challenging chopstick bridges.
- Vertical routes and floating sky gardens.
- Keep spacious ground-level movement and interconnected exploration. Verticality adds to the open ground; it does not replace it.
- Replace excessive rock clutter with readable natural boundaries: cliffs, water, hedges and walls.

## Sakura Falls

- Redesign it with coherent cliffs, flowing water and a hidden cave behind or beside the falls.

## Materials and effects

- Improve the mochi materials and flour particles.

## Enemies

- Explore threatening Wasabi variants, bite attacks and defeat animations.

## Hazards and cleansing

- Explore poisonous plants or creatures, and cleansing in the Sakura River.
- Build both on the existing gameplay effect framework (`Arena/Effects`).
- The tutorial already reserves the `poison`, `cleanse` and `special` hint keys (`TutorialHintZone`, `TutorialDirector.Notify`).

## Progression

- Explore ingredient-based visual progression: the Temari visibly gains toppings or changes look as it collects. Its physics size stays the same.
