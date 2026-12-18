# SE417 Phase 3: vegetation restoration plan

Status: **proposal, 2026-12-18. Nothing has been done.** Every step below needs approval. No live arena Apply, no world redesign, no commit or push until approved.

Sources: the reconciled working copy `Temari_SE417_Arena_v09_reconciled.blend`, the fresh Unity export `../Blender/SE417_Arena/unity_baseline_20261218/`, the V08 handoff and `SE417_WORLD_ASSET_CATALOGUE.md` (section 2 retain table, 3.5 VEG). The facts below were read from those files on 2026-12-18 by a read-only headless inventory.

## 1. Goal

Bring the original arena vegetation back into the V5 world layout, using the **real existing assets**: the Level01 sakura, weeping sakura and bamboo meshes already in Unity. The V08 "canopy frame" blockouts are placement guides only. Trees are not rebuilt from them (V08 handoff).

Out of scope for Phase 3 (each needs its own approval later):

- new families: `VEG-PINE-BONSAI`, `VEG-MOSS-CAP`, `VEG-CHABATAKE`, `VEG-LOTUS-DECO`, `VEG-POISON`, hedge terraces (`VEG-HEDGE-KARIKOMI`);
- the clipped boundary shrubs (catalogue: redesign as hedge terraces);
- the perimeter forests, mountains and villages (kept as they are).

## 2. Current state (facts)

| Group | Objects | In V09 (reconciled) | In live Unity |
|---|---|---|---|
| Large sakura, perimeter belt `SakuraFar_01–24` | 24 roots + 72 parts | `Perimeter_SakuraBelt`, visible, **denied** (never exported) | Active, at the V05 positions |
| Large sakura, dressing `SakuraFar_25–29` | 5 roots + 15 parts | `Greybox_Dressing`, hidden (archived) | Active |
| Weeping sakura `SakuraWeeping_20–24` | 5 roots + 15 parts | Hidden (archived) | Active |
| Bamboo groves `BambooGrove_30/31` | 2 roots + culms + leaves | Hidden (archived) | Active |
| Boundary bamboo clumps `Bamboo_*` | 27 roots | `Perimeter_Boundary`, hidden | Active |
| V08 placeholders (`export_policy = DENY_REVIEW_ONLY`) | 63 | `review`; never in Unity | – |

- Every tree is a root empty with three parts: `…_Wood` (bark, the only part with a MeshCollider), `…_Cards` (leaf cards) and `…_Shell` (crown shell). Unity has no collider on cards or shells.
- All vegetation meshes in the reconciled copy still match their Unity signature (`temari_sig`): no tree geometry was changed.
- Vegetation in Unity today: about 912 000 vertices. One large sakura ≈ 12 100 vertices; one weeping sakura ≈ 13 300.
- Untouched source for the trees: `../Blender/backups/Temari_SE417_Arena_v05_WorldDesign_before_v09_20261217_225652.blend` (V05) and the Unity assets themselves. The V05 backup is kept intact.

Placeholder frames by zone:

| Family | Frames | Zones |
|---|---|---|
| `VEG-SAKURA-L` | 13 | BD × 10, LK (60, 0.2, −43), MT summit (55, 24, 48), TW (−56, 0.2, 33) |
| `VEG-SAKURA-WEEP` | 19 | BD × 16, LK (18, 0.2, −39), PL (6, 10.5, 8), SK sky garden (25, 39, 36) |
| `VEG-BAMBOO-GROVE` | 10 | BF west screen × 2 ((−91.8, −16), (−90.5, 16)), BD backdrop × 8 |
| `VEG-BAMBOO-CLUMP` | 7 | BF west screen |

(Unity coordinates, metres.)

## 3. Principles

1. **Reuse before create.** An existing Unity tree is moved to a frame; it keeps its GlobalObjectId, mesh, materials, static flags and collider. New copies are made only where no existing tree is left.
2. New copies use **linked duplicates** of the original Wood/Cards/Shell meshes with a `catalogue_id`. Unity then gets one shared mesh per part (`Shared_…`), not one per tree.
3. **No foliage colliders.** Cards and shells of new copies are `_NOCOL`. A new tree's wood gets `temari_collider = none` and a separate simple trunk `_COL` (capsule-like hull, catalogue rule "trunk capsule").
4. Existing trees keep their current Wood MeshCollider (the bridge never adds or removes colliders).
5. Protected references are never moved. Crown clearance is solved by moving, rotating or swapping the **tree**.
6. Nothing is deleted. A tree that is no longer wanted is retired explicitly (disabled in Unity), never removed. `Arena_River_Surface` and anything with a MonoBehaviour cannot be retired.
7. Exports are partial and staged per family, with an explicit allow list.

## 4. Steps

**3.0 Preparation**

- Back up the reconciled copy. Save the work as a new copy (proposed name `Temari_SE417_Arena_v10_vegetation.blend`).
- Create a `VEG_Restore` working collection. Policy text block `SE417_SyncPolicy.json` with an allow list per batch.

**3.1 Mapping table (decision first)**

- Write `Vegetation_mapping_v10.csv`: frame → source tree, action (`move existing` / `new copy` / `keep` / `retire`), rotation, scale (1.0 unless approved).
- Proposed default:
  - The 5 dressing large sakura → the 3 non-boundary `VEG-SAKURA-L` frames (LK, MT, TW) and 2 BD frames.
  - The 5 weeping sakura → the 3 non-boundary `VEG-SAKURA-WEEP` frames (LK, PL, SK) and 2 BD frames.
  - `BambooGrove_30/31` → the two BF west-screen grove frames (catalogue: "retain, move into BF"; a 1:1 match).
  - 7 of the 27 boundary bamboo clumps → the 7 BF clump frames. The other 20: keep or retire (decision; catalogue: "remove elsewhere").
  - Remaining BD frames: either the 24 perimeter belt trees (move existing) or new copies (decision below).

**3.2 Placement in Blender**

- Move whole roots, never the parts. Snap to the terrain or deck height under the trunk.
- Check every crown against the gameplay routes, the camera space and the eaves:
  - the summit tree (MT) touches the eave area (V08 handoff): rotate, shift or swap it;
  - the PL and SK frames sit on structures (10.5 m and 39 m): check the wood stands on a surface and the crown leaves the sky route free.
- Placeholders go to an archive collection after their tree is placed (Blender only; they were never in Unity).

**3.3 New copies (only where the mapping says so)**

- Linked duplicates of Wood/Cards/Shell; `catalogue_id` set; trunk `_COL` proxy per tree.
- Clear `unity_id` on every copy (otherwise the exporter reports a duplicate and skips both).

**3.4 Checks before export**

- Fingerprint against the reconciled copy: only the approved trees and the new copies differ.
- Collision screen of the routes and landings near each tree (trunk proxies only).
- Count vertices added. No LOD support exists yet (see `SE417_SYNC_PIPELINE.md`): every new tree costs its full 12–13 k vertices.

**3.5 Staged export and sandbox, per batch**

1. Batch A: moved existing trees (dressing sakura, weeping, groves).
2. Batch B: bamboo clumps (moves and any approved retirements).
3. Batch C: new copies.

For each batch: partial export (`--assets` with the batch's names or catalogue IDs), sandbox test (pass 2 = 0), report. Then a separate approval for the live Apply, with a Unity backup first, followed by a baseline refresh.

**3.6 After apply (later approval)**

- Ask the teammate for Art Kit material map entries if any new material name appears (none expected when only existing meshes are reused).
- Bake and light probes stay with the teammate.

## 5. Tests

- Reconciled copy unchanged; new copy differs only in the planned objects (fingerprint).
- Export: only the batch leaves Blender; 0 errors; no duplicate `unity_id`; no collider on any card or shell.
- Sandbox: moved trees keep their GlobalObjectId and components; new copies share meshes; pass 2: 0 changes; the live arena stays clean.
- Protected references and `Arena_River_Surface` (`LiquidSurface`) untouched.
- After a later live Apply: play test with the real controller (routes, camera, the summit and the sky garden), Level01 regression not needed (arena only).

## 6. Decisions needed

1. The BD boundary frames (10 large, 16 weeping, 8 grove backdrops): fill them with the 24 perimeter belt trees, with new copies, or leave them for later?
2. The 20 boundary bamboo clumps outside BF: keep or retire?
3. LOD: add LOD support to the pipeline before new copies (Batch C), or accept the vertex cost for now?
4. Should the 23 `unity_newer` objects (Mochi, chopsticks, Nori; edited in Unity) be pulled into Blender before Phase 3? They are not vegetation, but a later full export must not revert them.
