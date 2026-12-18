# SE417 Blender → Unity sync pipeline (format 2)

Status:

- Phase 2 (2026-12-17): implemented and tested; approved on 2026-12-18. Not applied to the live arena.
- Baseline reconciliation (2026-12-18): done in a separate working copy, see below. **Awaiting approval. Not committed.**

Code:

- Exporter: `../Blender/scripts/temari_se417_arena.py` (`export_edits`, format 2, exporter 2.1.0). Versioned snapshots: see "Exporter versioning".
- Baseline reconciliation: `../Blender/scripts/temari_se417_baseline_reconcile.py`. Fingerprint check: `../Blender/scripts/temari_se417_blend_fingerprint.py`.
- Bridge: `Assets/Scripts/Arena/Editor/ArenaBlenderBridge.cs` (reads formats 1 and 2).
- Backup of the previous versions, the old `blender_export` and the sync settings: `../Blender/backups/Unity_SE417_before_sync_v2_20261217_234402/`.

## Workflow

1. Refresh the baseline:
   - Unity export into a **new, dated folder**, never over the default `unity_export`.
   - Then run the baseline reconciliation on a copy of the working .blend (see "Baseline reconciliation").
   - Do **not** rebuild the .blend from the Unity export (`temari_se417_arena.py build`). A rebuild discards all Blender-side work (V08/V09 blockouts, catalogue data, archives).
2. Edit in Blender (the working copy is `Temari_SE417_Arena_v09_reconciled.blend` or later; keep earlier versions).
3. Run the export. Headless, with nothing saved:

   ```
   blender.exe -b <file.blend> --python temari_se417_arena.py -- export <out_dir>
       [--policy policy.json] [--zones SK,PL] [--assets "name,collection:X,catalogue:TRV-SKYISLE"] [--terrain] [--verify]
   ```

   With no `out_dir`, the export goes to `../Blender/SE417_Arena/blender_export`. Read the summary line: states, errors, retire count and terrain.
4. In Unity, **Temari > SE417 > Blender > Test Blender Edits In Sandbox (no changes)**:
   - The export is applied twice to an unsaved copy scene. The live arena is not changed.
   - Pass 1 shows what a live apply would do. Pass 2 must report **0 changes**.
5. **Check Blender Edits (dry run)**, then **Apply Blender Edits**. Only the level owner does this, with a Unity backup first.
   - An apply with nothing to change reports 0 and does not dirty the scene.
   - After a real apply, save the scene and refresh the baseline (step 1), so the Blender baseline matches Unity again.

## Object states (exporter)

Every object gets exactly one state. Only `active` objects and explicit `retire` entries leave Blender.

| State | Meaning | Unity |
|---|---|---|
| `active` | Allowed by the policy | Moved, mesh updated or created |
| `hidden` | In a collection hidden in the viewport, with no allow entry | Untouched (its Unity visibility is not changed) |
| `archived` | Policy `archive` entry, or a collection with `temari_sync_state = "archived"` | Untouched |
| `review` | `export_policy = DENY_*` (V08 review blockouts) with no allow entry | Untouched |
| `excluded` | Policy `exclude` entry | Untouched |
| `denied` | `deny_by_default` policy with no allow entry | Untouched |
| `retire` | Policy `retire` entry, or `temari_sync_state = "retired"` on the object | Disabled (`SetActive(false)`), **never deleted** |
| `protected` | `SE417_Protected_Refs` | Never written; changes are reported |
| `out_of_scope` | Outside the requested zones or assets | Untouched |
| `error` | Duplicate `unity_id`, unresolvable parent chain, hidden object with modifiers, second terrain object | Skipped, listed in `errors` |

An object deleted in Blender appears in `missing` and is **only reported**. Unity disables an object only through an explicit retire entry. (The format 1 bridge disabled missing objects automatically; that no longer happens.)

## Policy

Where the policy comes from:

- `--policy file.json`,
- else a `SE417_SyncPolicy.json` text block in the .blend,
- else automatic:
  - `deny_by_default` when any object carries `export_policy` (V08 and later: **nothing is exported**),
  - otherwise `legacy` (V05: same result as the old exporter).

```json
{
  "mode": "deny_by_default",
  "allow":   ["collection:SE417_Greybox", "zone:PL", "catalogue:TRV-SKYISLE", "Arena_Bridge_*"],
  "exclude": ["Arena_Terrain"],
  "archive": ["collection:V08 | Reservations*"],
  "retire":  ["Arena_Bridge_03"],
  "retire_missing": false
}
```

Selectors:

- A plain name or a glob (`Arena_Bridge_*`).
- `collection:` (any ancestor collection, glob allowed), `zone:`, `catalogue:` (exact `catalogue_id`), `family:` (`catalogue_id` prefix, e.g. `VEG-`), `id:` (`unity_id`).

Rules:

- `exclude` wins over `allow`. An object in both `retire` and `exclude` is an error.
- Terrain follows the same policy. It is written only in a full export, or with `--terrain`.
- `ExportPolicy_v08.json` excludes every V08 object, including the 912 objects with a Unity ID. Used as is, it exports nothing. Staging needs its own policy, approved per asset.

## Transforms

- Blender 5.x does not save `matrix_world` for objects it did not evaluate (hidden collections, `hide_viewport`). Those objects read as identity, which used to teleport them to the origin.
- The exporter now computes every world matrix from the validated parent chain: `parent chain @ matrix_parent_inverse @ matrix_basis`.
- The evaluated matrix is used only when it agrees with the chain (≤ 1e-4).
- An object with constraints, drivers or a non-object parent type is an error if it is hidden. If it is visible, its evaluated matrix is used.

## Colliders

**New objects.** The collider is decided once, at creation:

- `temari_collider` = `mesh` | `none` | `only` | `proxy` (`proxy` = collider only).
- Else the name suffix: `_NOCOL` → none, `_COL` → collider only.
- Else the catalogue family: `VEG-`, `WAT-`, `DEC-`, `FAR-`, `VFX-` → none.
- Else name words for foliage, water surfaces and effects (`leaves`, `cards`, `petal`, `blossom`, `grass`, `water_surface`, `river_surface`, `_curtain`, `mist`, `splash`, `foam`…) → none. Solid words (`cliff`, `rock`, `wall`, `ledge`, `bank`, `stone`, `bridge`, `deck`, `step`, `ramp`) keep the collider.
  - Example: `SakuraRiver_WaterfallCliff_01` keeps its collider.
  - A bare "water" or "pond" name gets a collider. Mark water surfaces with `WAT-`, `_NOCOL` or `temari_collider = none`.
- Otherwise a MeshCollider.

**The bridge never removes a collider.** Later syncs do not add colliders either, so a collider added or removed by hand in Unity stays as it is.

## Tripo visual replacements (verified 2026-12-18)

Batch import and review of Tripo files (naming, scale, pivot, LODs, collision proxies, reports): [`SE417_TRIPO_PIPELINE.md`](SE417_TRIPO_PIPELINE.md). This section covers the later step into the arena.

Verified with a synthetic test: headless Blender on the reconciled copy (unsaved), then the Unity sandbox. Results are in "Tests (2026-12-18)".

**New Tripo asset, repeated:**

1. Import the Tripo model in Blender. Apply its scale and rotation. Put the origin at the base.
2. Give every placement the same mesh datablock (Alt+D linked duplicates) and a `catalogue_id` (e.g. `VEG-PINE-BONSAI`).
   - Every placement then shares one Unity mesh asset, `Shared_<mesh name>`. Verified: same Mesh instance on all copies.
3. Set `temari_collider = "none"` on the visual. Foliage, water and decoration families need nothing: they never get a collider.
4. Model one simplified collider mesh (box, capsule-like hull or low-poly hull). Name its objects `<visual>_COL`, with linked duplicates and the same `catalogue_id`.
   - In Unity each becomes a separate object with only a MeshCollider; its renderer is disabled. They share one `Shared_<collider mesh>` asset.
5. Export with an explicit allow list or a partial export (`--assets "catalogue:VEG-PINE-BONSAI"`). Test in the sandbox; pass 2 must report 0.

**Replacing the visual of an existing Unity object** (keeps its GlobalObjectId, components and prefab link):

- Replace the mesh data in Blender and set `temari_visual_only = 1` (or `temari_collider = keep`).
- Unity: the MeshFilter gets the new mesh. The MeshCollider keeps its old mesh (verified: `Arena_Bridge_01` kept its 1368-vertex collider under a 3059-vertex visual).
- Without the flag, a collider that used the visual mesh follows it (verified on `Arena_Bridge_02`).

**Materials:**

- Only the material name and base colour leave Blender. Tripo textures are not transferred.
- The Art Kit material map (`ArenaMaterialMap`, teammate) is matched by material name and always wins. Ask the teammate for an entry before the first apply; otherwise Unity gets a plain placeholder `.mat` with the base colour.
- Materials belong to the Unity mesh. All copies of a shared mesh get the slots of the first exported copy; per-copy material overrides are not supported.
- Not verified here: a real material map entry (the test used a placeholder).

**Limits found:**

- **No LOD support.** Nothing creates a `LODGroup`. An object named `<visual>_LOD1` is exported as one more visible object on top of LOD0 (verified). Until LOD support exists, export only LOD0 and keep LOD meshes out of the allow list. LOD groups would have to be set up in Unity by hand, and they are not protected by any sync rule yet.
- Created objects are flat children of `Arena_BlenderEdits`. A `_COL` object is not parented to its visual in Unity, so moving one by hand in Unity does not move the other.
- A collider-only object keeps a disabled MeshRenderer.

## Repeated assets

- New objects with a `catalogue_id` (or `temari_shared_mesh`) that share one Blender mesh datablock share one Unity mesh asset: `Shared_<mesh>`.
- Older objects keep one mesh per object (`New_<name>`), matching the assets already in Unity.
- Materials: the Art Kit material map wins. Otherwise a material assigned by hand in Unity is kept. A Blender material without a Unity match gets one placeholder `.mat`, which is reused.

## What the bridge preserves

- Unity objects are found by GlobalObjectId and never recreated. Objects created from Blender are matched by name under `Arena_BlenderEdits`.
- Mesh assets are updated in place (same GUID), and only when their content differs.
- Components, prefab links, static flags, manual material slots and gameplay scripts are never added or removed on existing objects.
- Nothing is ever deleted.
- **Retirement is blocked**, and reported, for:
  - protected references,
  - any object that carries a MonoBehaviour, or whose children do (e.g. `Arena_River_Surface` with `LiquidSurface`: `TemariRiverStain` finds it with `FindObjectsOfType<LiquidSurface>`),
  - objects with protected children.
- **Duplicates:**
  - Two Blender objects with the same `unity_id` (a Blender duplicate copies the properties) are both skipped with an error. Clear `unity_id` on the copy to make it a new object.
  - Two Unity objects with the same created name, or the same created name twice in one export, are left untouched and reported.
- **Partial exports** (`--zones` / `--assets`):
  - No `missing` list and no terrain.
  - Only retire entries inside the scope.
  - The bridge also ignores `missing` for partial exports.

## Tests (2026-12-17)

Exporter tests ran headless in Blender 5.3.1. V05 and V09 were opened read-only and nothing was saved. Bridge tests ran with Unity MCP, only in the unsaved sandbox scene. The live arena stayed clean (`isDirty` false) and no asset was written (172 mesh assets before and after, no Materials folder).

| Test | Result |
|---|---|
| V05 compatibility: new vs old exporter | Identical: 666 objects (world ≤ 1.5e-5), 172 created, 172 mesh files byte-identical, materials, terrain heights and missing list identical |
| V05 format 1 and format 2 in the sandbox | Both: 0 moves (largest difference 0.021 mm), 168/172 created objects unchanged, 4 updated (below); pass 2: 0 changes |
| V09 default (automatic deny) and `ExportPolicy_v08.json` | 0 objects, 0 created, 0 retire, no terrain; pass in sandbox: 0 changes |
| V09 hidden transforms (staging policy allowing everything) | Same 666 objects as V05, max difference 0.0; 412 created, none at the origin |
| Duplicates | Blender copy with the same `unity_id`: both skipped (error); copy of the terrain: terrain not exported (error); Unity: 2 same-named objects left untouched, no third copy |
| Retirement | Explicit and property retire entries exported; protected object not exportable as retire. Sandbox: `Arena_Bridge_01` disabled (not deleted), `Arena_River_Surface` blocked (LiquidSurface), `Temari` blocked (protected); missing objects only reported |
| Partial export | Zone PL: 17 created, all in PL, no retire for other zones, no missing, no terrain. Single asset: only its own retire entry |
| Collider defaults | VEG/WAT/DEC: 76 created without collider, 0 with; `_COL` collider only; `_NOCOL` none; cliffs keep the collider |
| Repeated sync | Two exports byte-identical except the timestamp; every sandbox run's second (and third) pass: 0 changes |

Not tested:

- A live **Apply** on the arena (not allowed in this phase).
- The terrain apply path. It is unchanged, and the sandbox only reports terrain.
- Sandbox runs inside a Role = Art machine.

## Baseline reconciliation (2026-12-18)

The baseline is the Unity state a .blend remembers: `unity_world_b` per object, `temari_sig` per mesh, `temari_orig_height` on the terrain and the `SE417_unity_ids.json` list. The exporter sends an object only when Blender differs from its baseline. A stale baseline makes already-applied changes look pending (the 666 below).

**Steps (as run on 2026-12-18):**

1. Back up the working .blend, the exporter and the sync state: `../Blender/backups/SE417_before_baseline_reconcile_20261218_025130/` (with `SHA256SUMS.txt`; also holds the 2026-12-15 `unity_export`).
2. Unity export into a separate folder, from the Unity MCP or a one-line editor script: `ArenaBlenderBridge.Export("../Blender/SE417_Arena/unity_baseline_20261218")`.
   - The export reads the scene only: the arena stayed clean, the generator lock was already on.
   - It also writes the "last export" time to `UserSettings/Temari_SE417_BlenderSync.json`; that file was restored, so the machine state did not change.
   - Result: 1130 objects (63 protected), 563 meshes, 45 materials, terrain 1025².
3. Dry run, then save a separate copy:

   ```
   blender.exe -b --factory-startup --disable-autoexec Temari_SE417_Arena_v09.blend --python temari_se417_baseline_reconcile.py --
       ../Blender/SE417_Arena/unity_baseline_20261218 <report.json> [--save Temari_SE417_Arena_v09_reconciled.blend]
   ```

4. Fingerprint both files and compare (`temari_se417_blend_fingerprint.py`; `--compare a.json b.json <ignored keys>`).

**Rules of the script.** Matching is by `unity_id` (GlobalObjectId). Per object:

| Case | Action |
|---|---|
| Baseline already equals Unity | nothing |
| Blender equals Unity (≤ 1e-4), baseline stale | `unity_world_b` reset to Blender's matrix (what the original import stored). Not Unity's float32 value: its ~2e-5 noise would exceed the exporter's 1e-5 threshold and re-send the object |
| Blender unchanged since the baseline, Unity moved since | Baseline kept, tagged `temari_baseline_state = unity_newer`. Updating it would make the export revert the Unity edit |
| Blender differs from Unity and from the baseline | Baseline kept, tagged `unresolved_pending`: the change is still exported |
| Created object (no `unity_id`) | Compared by name under `Arena_BlenderEdits` (world matrix and mesh written with the exporter's own `.tmsh` writer). Differences are tagged `unresolved_pending`, nothing else |
| Terrain | Compared, never written; tagged `unresolved_pending` |
| Light, camera | Skipped |

Never written: geometry, terrain heights, `temari_orig_height`, transforms, materials, collections, visibility, catalogue properties, `temari_sig`, `SE417_unity_ids.json`. The full log is in the text block `SE417_BaselineReconcile.json` and in `../Blender/SE417_Arena/reports/baseline_reconcile_20261218.json`.

**Result** (`C:\Users\enfal_3mm7nhb\Downloads\Temari_SE417_Arena_v09_reconciled.blend`; V09 itself unchanged, SHA256 `0384689a…`):

| Count | Meaning |
|---|---|
| 666 | Reconciled. Exactly the 666 records of `V05_pending_666.csv` (same names and roles); Blender vs Unity ≤ 1.7e-5 |
| 220 | Baseline already current |
| 23 | `unity_newer`: moved in Unity after 2026-12-15, unchanged in Blender. `Mochi_01/02` (+ `_COL`, visuals), `Chopsticks_06`, `HZ_Chop_StartEdge_Stick1/2` (+ `_COL`), `Pickup_Nori` and its `PROP_Nori_*` children (11 m). Pull these into Blender later, with approval |
| 4 | `unresolved_pending` created objects (the cave changes, below) |
| 1 | `unresolved_pending` terrain |
| 168 | Created objects identical to Unity |
| 2 | Light and camera, skipped |

**Verification** (fingerprints of V09 and the reconciled copy):

- Differences: `unity_world_b` on 666 objects, `temari_baseline_state`/`_note` on 28 objects (23 + 4 + terrain), the scene property `temari_baseline_source`, and the new text block. Nothing else.
- With those keys ignored, the only difference is the added text block.
- The fingerprint covers transforms, parents, visibility, collections, every custom property, mesh positions, topology, UVs and all attributes (including `temari_orig_height` and custom normals), material node trees, images, collection trees and texts.

## Exporter versioning

`../Blender` is not a git repository. The exporter is versioned by snapshot:

- `EXPORTER_VERSION` in the script (now `2.1.0`), and every `edits.json` records `exporter: {script, version, sha256}`.
- Snapshots: `../Blender/scripts/versions/<script>_<version>_<sha8>.py`, with `SHA256SUMS.txt`:
  - `temari_se417_arena_2.0.0_47ce8867.py` (Phase 2 as approved),
  - `temari_se417_arena_2.1.0_ae0f7ae2.py` (adds only the exporter identity),
  - `temari_se417_baseline_reconcile_1.0.0_5bb6108f.py`, `temari_se417_blend_fingerprint_1.0.0_4ee21a88.py`.
- Rule: every change bumps the version and adds a snapshot before it is used for an export. An export can always be reproduced from the sha256 in its `edits.json`.

## Tests (2026-12-18)

| Test | Result |
|---|---|
| Reconciled copy, allow-all staging policy | Existing objects written: **0** (was 666). 412 created, 0 errors, 2 missing reported (`Arena_Bridge_03/04`). Terrain still changed (24.1 m). The 4 cave objects still exported |
| Same, repeated | `edits.json`, mesh files and terrain heights byte-identical |
| Reconciled copy, default policy | 0 objects, 0 created, 0 retire, terrain not exported |
| `unity_newer` objects | None of the 23 written |
| Sandbox (Unity MCP) with the allow-all export | Pass 1: 0 moves, 0 mesh changes, 240 created, 4 updated (the caves), 168 unchanged. Pass 2: 0 changes. Live arena clean, 172 mesh assets, no Materials folder, Console without errors |
| Live references after all tests | `Arena_River_Surface` with `LiquidSurface` active; `Temari` with `ArenaPlayer` (adds `TemariRiverStain` at runtime); `Pickup_Nori` unchanged |
| Tripo workflow (synthetic, sandbox) | 3 copies share one visual mesh (3840 vertices) and one collider mesh (24); visuals without collider; `_COL` collider only; `temari_visual_only` keeps the old collider; LOD1 becomes an extra visible object (no LOD support). Pass 2: 0 changes |

Not tested: a live Apply, the terrain apply path, a real Art Kit material map entry, a Role = Art machine.

## The 666 pending V05 transform changes (resolved in the reconciled copy)

Full table: `../Blender/SE417_Arena/reports/V05_pending_666.csv`. Reconciled on 2026-12-18 (above); the description below is kept for the record.

- **They are already in the live Unity arena.** The sandbox compares Blender with the live objects: 0 moves above 1 mm, largest difference 0.021 mm.
- They are "pending" only against the Blender baseline (`unity_world_b`) and the Unity export manifest of 2026-12-15. Those were not refreshed after the apply of 2026-12-16.
- Breakdown:
  - 608 render objects and 58 `Shrubs_COL_COL` collider meshes.
  - `Perimeter_Boundary` 457, `Greybox_Dressing` 95, `SE417_Colliders` 58, `Perimeter_SakuraBelt` 56.
- Size of change against the baseline:
  - more than 10 m: 62, all in the greybox dressing (largest: terrace torii set 99.5 m, summit shrine 77.6 m);
  - 1–10 m: 484 (sakura belt and perimeter up to 12.1 m);
  - 5 cm – 1 m: 102;
  - less than 5 cm: 18.
  - 16 rotate more than 0.1°, none scale, none change mesh.
- In V09: 552 are in hidden (archived V08) collections and 114 are denied. Under the default V09 policy, none would be exported.

**Still unresolved** (V09 against the live arena; tagged `unresolved_pending`, deliberately not reconciled):

| Object | Change |
|---|---|
| `SakuraRiver_Cave_WallR` | 0.72 m, mesh 462 → 614 vertices |
| `SakuraRiver_CaveLedge` | 1.12 m, mesh 2688 → 1512 vertices |
| `SakuraRiver_FallShrub_05_NOCOL` | 0.15 m |
| `SakuraRiver_WaterfallCliff_02` | 1.76 m, mesh content (1750 vertices) |

Also pending:

- Terrain: the Blender heights differ from Unity by up to 24.0 m (779 153 cells above 2 mm). The baseline differs from Unity by up to 22.1 m. Both are kept as they are.
- `Arena_Bridge_03/04` are missing in Blender. They are only reported, not disabled.
- The two V08 ledger IDs that did not resolve (`…-865142979-0`, `…-1279482664-0`) are exactly these two bridges.

## Sync format 3: LOD, mesh references, textures and collider off (exporter 2.2.0, 2026-12-18; sandbox only, not applied live)

Format 3 is written only when one of these features is used. Without them the exporter still writes format 2, and the output matches 2.1.0. `ArenaBlenderBridge` accepts formats 1–3 (`SyncFormatMax` 3).

### LOD groups

- A new object is an anchor when it carries `temari_lod_screen` (e.g. `"0.3,0.1,0.012"`). Its children are named `<group>_LOD<n>_<part>`.
- The exporter checks the following, then writes `lodGroups[]` (group id, levels, screen heights, member ids):
  - the levels are contiguous;
  - every level has members;
  - the screen heights decrease;
  - no member is in two levels.
- LOD members are always written with `collider "none"`.
- The bridge creates a `LODGroup` on the anchor with fade mode None. Each renderer is in exactly one level.
- A second run with the same members and heights changes nothing.
- Collision belongs to a separate `_COL` proxy, never to an LOD member.

### Mesh references

- `temari_mesh_ref = "<fbx path>|<mesh name>"`, or a `Ref_` mesh whose name matches an existing Unity FBX mesh, is written as `meshReference`. No asset is written for it.
- The bridge looks up the original mesh (`FindOriginalMesh`). If it cannot find it, it reports an error and does not import a copy.

### Textures

- The exporter copies the image textures of a new material (base colour, normal, alpha) next to the edits. The bridge then builds a Standard placeholder with the right maps and mode: opaque, or cutout `_ALPHATEST_ON` with queue 2450.
- When a material name has an ArtKit map entry (`ArenaMaterialMap`) or an existing Unity material, that one wins. The placeholder is only a fallback.

### Collider off

- `temari_disable_collider` on an existing object writes `colliderEnabled: "off"`.
- The bridge disables (Undo) the colliders on that GameObject only. It never removes them.
- Use it to replace a heavy MeshCollider on a moved V05 tree or shrub with a simple trunk proxy.

### Tests (Unity MCP, sandbox, 2026-12-18)

- **Representative textured asset (`P3TEST_Weeping`):** LOD 3 levels, FBX mesh references, textured placeholders and a map override. Pass 2: 0.
- **Phase 3 vegetation (v10):** 723 changes, then 0 (before the parent-first fix; now 419, then 0, see "Sync format 4"). The live scene was not dirty and the console had no errors. Details: `SE417_PHASE3_VEGETATION_PLAN.md` § 7.
- **`RunSandbox(folder, passes, afterPass, materialMap)`:** the callback receives the sandbox `SyncTarget` (`scene`, `ids`, `createdRoot`). Use `tg.scene`, not `SceneManager.GetActiveScene()`, which is the live scene. `RenderStats(objects, title)` gives renderer, triangle (per LOD), material, collider and memory statistics.

## Sync format 4: LOD on existing anchors and Standard PBR maps (exporter 2.3.0, 2026-12-18; sandbox only, not applied live)

`ArenaBlenderBridge` accepts formats 1–4 (`SyncFormatMax` 4). Format 4 is written only when an anchored LOD group is present, so an older bridge refuses the file instead of building those groups as new objects. Without anchored groups the exporter writes format 2 or 3 as before.

### Anchored LOD groups

- When `<group>` of `<group>_LOD<n>_<part>` is an existing Unity object (unity_id), LOD0 is that anchor's existing render meshes (unity_id, render role, not retired) and only levels 1..n-1 are new objects.
- The exporter checks: levels 1..n-1 are contiguous, the anchor has LOD0 meshes and is not protected, every member is a direct child of the anchor, and `temari_lod_source` (if set) is one of the LOD0 ids.
- Records: `lodGroups[]` gains `anchorId`, `lod0` (ids) and `lod0Names`; members gain `lodSource` and `anchorLocal` (matrix relative to the anchor).
- The bridge adds a `LODGroup` (fade None) to the existing anchor. LOD0 = the existing renderers; the new levels are created as the anchor's children, on the world matrix of their `lodSource` object (fallback: anchor × `anchorLocal`). On creation they copy that renderer's layer, static flags and shadow/probe settings.
- The anchor and its LOD0 objects are never recreated, moved, renamed or re-parented, so their GlobalObjectIds, materials and colliders stay the same.
- Old-member cleanup on an anchored group only looks at `<group>_LOD*` children. The report warns about enabled renderers under the anchor that are in no level (they would draw at every distance).
- Blender helper: `../Blender/scripts/temari_se417_v05_lod.py` (see `SE417_TRIPO_PIPELINE.md` "LOD for retained V05 vegetation").

### Standard PBR maps

- Materials can carry `metallicGlossMap` (R metallic, A smoothness), `occlusionMap`, `emissionMap`, `emissionColor` (HDR), `glossScale` and `occlusionStrength`. They come from the Tripo importer 1.1.0 (`SE417_TRIPO_PIPELINE.md` "Unity Standard material conversion").
- The Standard placeholder gets `_METALLICGLOSSMAP` (smoothness from Metallic Alpha), `_OcclusionMap`, and `_EMISSION` with baked emissive GI. Metallic/smoothness and occlusion textures are imported without sRGB.

### Parent-first moves and a hierarchy-faithful sandbox (fix, 2026-12-18)

- **Problem:** existing objects were moved in file order. When a child's record came before its parent's, moving the parent afterwards displaced the child. The sandbox did not show this because it cloned every id as a separate object, so Phase 3's "723, then 0" did not test the real hierarchy.
- **Fix:** the bridge now moves parents first (sorted by hierarchy depth). The sandbox maps every id below another cloned object to the matching child of that clone, so parents carry their children as in the live scene.
- **After the fix:** Phase 3 pass 1 has 419 changes (105 moves instead of 409, because children now follow their parents), then 0 and 0. The final positions are the same: pass 2 compares every record with its target.

### Tests (Unity MCP, sandbox, 2026-12-18)

| Export | Pass 1 | Pass 2 / 3 |
|---|---|---|
| V05 LOD only (`collection:P5 \| V05 LOD`, 115 anchored groups) | 496 (381 created, 115 LOD groups) | 0 / 0 |
| Phase 3 vegetation (format 3) | 419 (105 moved, 223 created, 6 retired) | 0 / 0 |
| Phase 3 + V05 LOD in one export | 915 | 0 / 0 |
| Synthetic Tripo PBR lantern (3 LODs, ORM + emission) | 5 | 0 |

- V05 LOD details (identity, transitions, before/after statistics): `SE417_TRIPO_PIPELINE.md`.
- The live arena stayed clean (`isDirty` false before and after every run), and the console had no errors.
- Not tested: the live Apply, the live texture import settings, and the anchored LOD groups in a player build.
