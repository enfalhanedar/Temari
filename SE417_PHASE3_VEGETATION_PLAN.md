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

## 7. Results (2026-12-18, awaiting approval; nothing applied to the live arena, nothing committed)

**Working copy:** `C:\Users\enfal_3mm7nhb\Downloads\Temari_SE417_Arena_v10_vegetation.blend` (SHA256 `7737020f…`). It was built from `Temari_SE417_Arena_v09_reconciled.blend`, which is unchanged (SHA256 `ea597e39…`). Backup: `../Blender/backups/SE417_before_phase3_vegetation_20261218_033042/`.

**Scripts** (copies in `../Blender/scripts/versions/`, `SHA256SUMS.txt` updated):

| Script | Version | Role |
|---|---|---|
| `temari_se417_phase3_vegetation.py` | 1.0.0 | Placement. Run headless on the reconciled file; saves only a copy. |
| `temari_se417_veg_lod.py` | 1.0.0 | Shared LOD meshes and trunk proxies. |
| `temari_se417_arena.py` | exporter 2.2.0 | Sync format 3. |

**Policy:** `../Blender/SE417_Arena/policies/Phase3_Vegetation_v10.json`.
- Mode `deny_by_default`.
- Allowed: the P3 vegetation collections, `Perimeter_SakuraBelt` and the shrub collider records.
- Retired: 6 shrubs.
- The default policy inside the .blend is unchanged.

### What was placed

- **Original V05 assets only:** `ART_Sakura_Far_0–3`, `ART_Sakura_Weeping`, `DEC_BambooGrove`, perimeter bamboo clumps and shrubs. They keep their original materials: `KM_SakuraBark`, `AM_SakuraCards`/`AM_SakuraShell` (Temari/Foliage), `KM_Bamboo`, `AM_BambooLeaf` and `M_Perimeter_*`. Nothing new was modelled.
- **Moved V05 objects (Unity ids kept, no LOD):**
  - SakuraFar_25–29, SakuraWeeping_20–24 and BambooGrove_30/31.
  - All 27 boundary bamboo clumps: 7 to the BF clump frames, 20 to sloped grove frames, at most 3 per frame.
  - Parents are kept, so the Unity hierarchy is unchanged.
- **New LOD groups:** 21 in total: 8 large sakura, 12 weeping and 1 bamboo grove.
  - Three levels each, screen heights 0.3/0.1/0.012 (grove 0.35/0.12/0.015), fade None.
  - LOD0 reuses the Unity FBX meshes as mesh references. LOD1/LOD2 are shared decimated or thinned meshes.
- **Retained belt:** the 24 perimeter belt trees.
  - 14 were lowered or raised onto V09 ground by −1.03 to +1.24 m.
  - 5 stand outside the V09 terrain and were left as they are.
- **Perimeter shrubs:** 52 retained (outside the 91 m disc, or on non-rolling ground > 12° inside it) and moved onto the ground. 6 on slopes over 32° are retired (disabled in Unity, never deleted).
- **Replaced V08 frames** moved to the hidden collection `P3 | Replaced VEG frames`.
- **Not restored:** superseded perimeter geometry (walls, rocks, boundary meshes). `Perimeter_Forests`, the archived MountainShrine shrubs and the waterfall shrubs were left alone.

### Placement rules (checked for every tree)

- **Trunk footprint:** radius + 1 m stays on V09 ground (terrain, TER massifs, BND ridge spurs), off structures, paths and water, with slope ≤ 32°.
- **Trunk side clearance:** ≥ 1 m from structures.
- **Distances:** pickups ≥ 3 m, reservations ≥ 4 m, trees ≥ 6 m apart.
- **Crown clearance**, tested on every vertex including branches: ≥ 0.5 m from buildings, and ≥ 4 m above traversal, landing, deck and roof tops.
- **Search:** nudges on rings up to 6 m (10 m for the boundary and the summit), with scale fallback ×0.85 and ×0.7.
- **Bamboo groves:** every culm base on valid ground, with a ground range of 3 m or less. Where a grove does not fit, up to 3 V05 clumps are placed instead.
- **Two frames stay uncovered** (reported, not forced):
  - `PL.VEG-SAKURA-WEEP.01`: the palace court plate has no room for a trunk away from its edges and the keep.
  - `SK.VEG-SAKURA-WEEP.01`: the crown would hang over the S08 sky-island landing.

### Catalogue coverage

| Family | Frames | Covered | Moved V05 object | New LOD group | V05 clumps | Uncovered |
|---|---|---|---|---|---|---|
| Bamboo clump | 7 | 7 | 7 | 0 | 0 | 0 |
| Bamboo grove | 10 | 10 | 2 | 1 | 7 frames (20 clumps) | 0 |
| Sakura (large) | 13 | 13 | 5 | 8 | 0 | 0 |
| Weeping sakura | 19 | 17 | 5 | 12 | 0 | 2 |
| **Total** | **49** | **47** | 19 | 21 | 7 | 2 |

MOSS-CAP, CHABATAKE and PINE-BONSAI are out of scope. The per-frame table is in `../Blender/SE417_Arena/reports/phase3_v10_coverage.md`.

### Colliders

- **57 trunk proxies:** 8-sided sakura prisms up to 25 % of the tree height, and one 6-sided prism per bamboo culm, about 3.3 m tall.
  - They are separate `_COL`/`TrunkCOL` objects, independent of the visual meshes and LOD groups.
  - On sakura, at least 90 % of the trunk-slice vertices lie inside the proxy. Proxy radius is 0.77 to 2.58 m.
- **Switched off, not removed (`temari_disable_collider`):**
  - 10 sakura wood MeshColliders, 2 grove culm MeshColliders and 52 shrub (foliage) MeshColliders.
  - The 24 belt woods carry the flag too, but they had no collider in Unity.
- **No collider** on any card, shell, leaf or LOD member. The bamboo clump `Bamboo_COL` boxes are kept (trunk-like).
- **No proxy intersects** any TRV/MOD/path or structure mesh. Minimum distance to a pickup: 9.9 m.
- **Open rolling area** (1 m grid, 91 m disc, dry terrain ≤ 12°): the new proxies cover 123 of 15,800 rolling cells (0.78 %). With the 0.73 m erosion the trunk footprints are at most 2.2 % of the disc area.

### Verification

- **Fingerprint (reconciled → v10):** only vegetation roots and children, the 47 replaced V08 frames (collection only) and new P3 objects differ.
  - No existing mesh changed.
  - The 23 `unity_newer` objects, the 4 cave objects, the terrain (`unresolved_pending`) and every protected reference are unchanged.
- **Export ×2:** identical except `exportedAt`.
  - Format 3, features `colliderOff`, `lod` and `meshReference`; 0 errors, 0 protected changes.
  - 419 existing objects, 223 new, 21 LOD groups, 42 meshes (17 references, no asset written), 6 retired.
  - 2 missing are reported (Arena_Bridge_03/04, pre-existing).
- **Unity sandbox (Unity MCP, 2026-12-18):**
  - Pass 1: 723 changes (409 moved, 223 created, 21 LOD groups, 64 colliders off, 6 retired). Pass 2: **0**. After the bridge's parent-first fix (2026-12-18, `SE417_SYNC_PIPELINE.md` "Sync format 4"): 419 changes (105 moved; children now follow their parents), then 0 and 0.
  - The live `SE417_OpenArena` stayed clean. No console errors.
- **LODGroup check (sandbox):** 21 groups, 166 members.
  - 0 renderers in two levels, 0 renderers outside a LOD and 0 colliders inside groups.
  - Materials are the original assets in `Assets/Art/Materials/Blender/`.

### Statistics (sandbox; memory is the editor's `Profiler.GetRuntimeMemorySizeLong`, unique assets)

| Set | Renderers | Triangles | Meshes | Materials | Colliders | Mesh / texture memory |
|---|---|---|---|---|---|---|
| New LOD trees (21) | 166 (all in LODs) | LOD0 234,176 · LOD1 121,312 · LOD2 34,320 | 36 | 5 | 0 | 10.5 MB / 26.7 MB |
| Trunk proxies | 0 | – | 6 shared | 0 | 57 MeshCollider | 0.14 MB |
| Moved/retained V05 (no LOD) | 235 | 401,354 | 166 | 8 | 27 BoxCollider | 22.1 MB / 26.7 MB |
| Total | 401 | LOD0 635,530 · LOD1 522,666 · LOD2 435,674 | 191 | 8 | 84 | 24.5 MB / 26.7 MB |

Most of the non-LOD cost comes from the moved V05 trees, which keep their Unity objects and so have no LOD. Converting them to LOD groups would mean new objects and would change the stable ids. That needs a separate decision.

### Earlier pipeline test (representative textured asset)

- Test asset: `P3TEST_Weeping` with real V05 textures. No Tripo file was used.
- LOD0 used FBX mesh references; the trunk proxy was separate.
- Textured placeholders: bark 2k Standard; cards cutout, `_ALPHATEST_ON`, queue 2450.
- In-memory ArtKit map override: `P3_Test_BarkTex` → `KM_SakuraBark.mat`. `ArenaMaterialMap.asset` stayed at 0 entries.
- Pass 2: 0.

### Renders

`../Blender/SE417_Arena/previews/phase3_v10/`. Workbench previews: the sakura card materials render white there; judge the look in Unity with the game camera.

- `01_plan_overview` and `02_plan_core_91m`: colour by type. Pink = large sakura, magenta = weeping, dark green = bamboo, light green = shrubs, red = trunk proxies.
- `03`–`06`: perspective views (south, lake/mountain, bamboo forest, town/boundary).

### Open points before a live Apply

- **Terrain dependency:** the live Unity terrain is still V05, and V09 differs by up to 24 m. These placements follow V09, so they must be applied together with, or after, the V09 terrain. Terrain stays `unresolved_pending`.
- Hidden V05 trees (Arena_Dressing) must be active in Unity to be seen. The bridge moves them; it does not change their active state.
- **Belt proxies add trunk collision** to the 24 belt trees, which had none in Unity.
- **Not tested:** play with the real controller (routes, camera through the canopies, the summit tree), light bake and probes (teammate).
