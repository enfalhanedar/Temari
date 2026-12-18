# SE417 Tripo asset pipeline (Phase 4)

Batch import of Tripo models into an isolated Blender **review library**. The importer never opens or changes
the arena `.blend`, the terrain or Unity. Getting an approved asset into the arena is a separate step
(see "After review"), done only after the first real Tripo asset has been reviewed.

## Folder layout

Everything is under `../Blender/SE417_Arena/tripo/`:

| Path | What it is |
|---|---|
| `inbox/` | Put downloaded Tripo files here (`.glb`, `.gltf`, `.fbx` with its textures, or Tripo's `.zip`). Never modified. |
| `source/<ID>/<VARIANT>/` | Read-only copy of every imported original, full resolution: `r<rev>_<sha8>_<file name>`. Never delete. |
| `review/Temari_SE417_Tripo_Review.blend` | The review library. One collection per asset under `REVIEW \| Tripo`. |
| `review/textures/<asset>/` | Textures saved as files (not packed), named `<asset>_<Slot>.png`. |
| `review/reports/<batch>/` | `report.md`, `report.json` and `previews/` for every run. |
| `review/backups/` | Copy of the library taken before every run that changes it. |
| `manifest.json` | Every imported file (sha256) and asset revision. The importer uses it to skip files already imported. |
| `catalogue_targets.json` | Size, fit axis, collider type, triangle budget and LOD profile per catalogue ID. |
| `tripo_import_config.json` | Pivot, orientation, LOD profiles, collider limits and per-asset overrides. |
| `tripo_import.ps1` | The command you run. |

Script: `../Blender/scripts/temari_se417_tripo_import.py` (versioned copies in `../Blender/scripts/versions/`).

## Naming rule

```
<CATALOGUE-ID>[_<VARIANT>][__<note>].glb
ARC-TORII-L_A.glb
ARC-TORII-L_B__redder.glb
VEG-PINE-BONSAI_A.zip
```

- The ID must exist in `catalogue_targets.json` (the IDs from `SE417_WORLD_ASSET_CATALOGUE.md`). Unknown IDs are
  rejected with the closest matches; IDs marked `tripo:false` (gameplay, water, boundary, existing hazards) are rejected.
- Variant is a letter or short word, default `A`. Everything after `__` is a free note and is ignored.
- Tripo's own names (`tripo_convert_8d1f.glb`) are rejected: rename the file first.

## Steps

1. Download the model from Tripo (GLB recommended; FBX needs its texture folder next to it).
2. Rename it by the rule above and drop it in `inbox/`.
3. Optional check: `.\tripo_import.ps1 -Dry` (names, sizes and budgets; nothing is saved).
4. Import:
   ```powershell
   cd C:\Users\enfal_3mm7nhb\Downloads\Temari\Blender\SE417_Arena\tripo
   .\tripo_import.ps1
   ```
   Options: `-Only ARC-TORII-L`, `-NoRender` (faster, no previews), `-Blender <path to blender.exe>`.
5. Open the printed `report.md`, look at the previews, then open the review library in Blender.
6. Leave files in `inbox/`, or move them anywhere: already imported files are recognised by content and skipped.

## What the importer does

- **Matching:** file name → catalogue ID (exact, then family prefix).
- **Duplicates:** the same file (sha256) is skipped; two files for one ID+variant in one batch are rejected;
  the same geometry under another name or scale is reported ("same geometry as …"); identical parts inside a model are reported.
- **Orientation and size:** Y-up glTF/FBX is converted to Blender Z-up, front faces Blender −Y (Unity +Z),
  all transforms are applied, and the model is scaled uniformly so the catalogue's fit axis matches (`fit`: height,
  width, depth or max; ranges use the middle). The other axes are compared with the catalogue (warning above ±20 %).
- **Pivot:** bottom centre by default (`base_center`; also `center`, `base_min`, `keep`).
- **Preserved:** UVs (all layers), materials (renamed `<asset>_M01…`, original name kept as a property),
  textures (base colour, normal, metal-rough, emission, alpha, occlusion; original bytes), segmented parts
  (`<asset>_LOD0_<Part>`; generic Tripo names become `Part01…`).
- **LODs:** decimated copies per part (`<asset>_LOD1_<Part>`…). Profiles in the config: `default` 100/50/20 %,
  `foliage` 100/45/15 %, `hero` 4 levels, `none`. Parts below `min_part_tris` reuse the LOD0 mesh.
  LOD1+ collections are hidden in the viewport. The root carries `temari_lod_screen` for Unity's LODGroup.
- **Collision:** an independent `<asset>_COL` proxy (wireframe): `box`, `hull`, `part_hulls` (one hull per part),
  `trunk` (low cylinder around parts named trunk/wood/bark/stem) or `manual` (nothing generated; marked to-do).
  LOD meshes never get colliders.
- **Report per asset:** revision, parts, triangles per LOD against the budget, material count, texture count and
  memory (Unity compressed and RGBA32, with mips), collider triangles, scale factor, final size, warnings.
- **Previews:** LOD0 next to the Temari ball (Ø 1.46 m), the LOD strip and the collider in x-ray.

## Revisions

A new file for an ID+variant that is already in the library becomes the next revision: `ARC-TORII-L_A_r2`.
It keeps the asset's `temari_asset_uid`; older revisions stay in the library for comparison. Delete old
revisions by hand in the review library once a revision is chosen.

## Editing targets and overrides

- `catalogue_targets.json`: change `size`, `fit`, `collider.type`, `budget_tris` or `lod` for an ID. 62 IDs have no
  size yet (`fit: none`): their models keep Tripo's scale until a size is entered.
- `tripo_import_config.json` → `overrides`: per catalogue ID (`"ARC-TORII-L": {...}`), any target field plus
  `"yaw_deg": 90`, `"up_axis": "Y"`, `"pivot": "center"`, `"lod": "hero"`, `"collider": {"type": "box"}`,
  `"size": {"h": [13, 13]}`, `"fit": "height"`. The `_example_ARC-TORII-L` entry shows the format
  (remove `_example_` to activate it).
- Re-import after a change: delete the asset's entry from `manifest.json` (or rename the file) and run again;
  it becomes a new revision.

## Unity Standard material conversion (importer 1.1.0, exporter 2.3.0)

Unity's Built-in Standard shader packs PBR data differently from glTF/Tripo (ORM: R occlusion, G roughness,
B metallic). The importer traces the Principled BSDF sockets back to (image, channel) through Separate Color nodes
and writes Unity-ready maps next to the other textures (`review/textures/<asset>/`). The Blender material is not changed.

| Unity property | Written as | Source |
|---|---|---|
| `_MetallicGlossMap` (`_METALLICGLOSSMAP`) | `<asset>_Mxx_MetallicSmoothness.png`: R = metallic, A = 1 − roughness (linear) | Metallic and Roughness sockets (image channel or constant) |
| `_GlossMapScale` / `_SmoothnessTextureChannel` | 1 / 0 (Metallic Alpha) | |
| `_OcclusionMap`, `_OcclusionStrength` | `<asset>_Mxx_Occlusion.png`: grey (linear), strength 1 | glTF settings group, input "Occlusion" |
| `_EmissionMap`, `_EmissionColor` (`_EMISSION`, baked emissive GI) | the stored emission texture (sRGB) × HDR colour = strength | Emission Color image and Emission Strength |

- Material properties `temari_unity_metallic_gloss`, `_occlusion`, `_emission`, `_emission_color`, `_gloss_scale`,
  `_occlusion_strength` name them; exporter 2.3.0 writes `metallicGlossMap`, `occlusionMap`, `emissionMap`,
  `emissionColor`, `glossScale`, `occlusionStrength`. The bridge builds the Standard placeholder with them;
  metallic/smoothness and occlusion are imported without sRGB.
- A socket driven by nodes the importer cannot trace (math, ramps) falls back to its constant with a warning.
- Tested on a synthetic ORM + emission GLB: pixel values checked in Blender; Unity sandbox: Standard with
  `_METALLICGLOSSMAP` and `_EMISSION`, the two data maps linear, values unchanged, second pass 0.
  The live import path (sRGB off in the texture importer) is not tested because nothing was applied live.
- A material-map entry (ArtKit) still wins over the placeholder.

## Limits

- Decimated LODs are automatic; check silhouettes in the strip preview, especially for thin parts.
- Rigged or animated Tripo output is not supported (armatures are ignored with a warning).
- Hull colliders are capped at 250 faces; tall thin objects (lanterns, poles) need a hand-made `_COL`.

## After review (later, with approval)

1. Append the approved asset collection into a copy of the arena working file (`v10_vegetation` or later),
   place it on its catalogue frame and set its export state.
2. Partial export with exporter 2.3.0, **Test Blender Edits In Sandbox** (second pass must be 0), then the live Apply.
3. Visual changes later keep the `_COL` proxy and the Unity object names (see `SE417_SYNC_PIPELINE.md` "Tripo visual replacements").

## LOD for retained V05 vegetation (implemented, exporter 2.3.0 / sync format 4)

The retained V05 trees, bamboo and shrubs get LODs on their **existing anchors** (`SakuraFar_25`, `BambooGrove_30`,
`Bamboo_007`, `Shrub_008` …). Helper: `../Blender/scripts/temari_se417_v05_lod.py` 1.0.0, run on a copy of the
working file, never saved by itself:

    import temari_se417_v05_lod as v
    v.build(retire_policy=r"...\SE417_Arena\policies\Phase3_Vegetation_v10.json")

- Each anchor gets children `<anchor>_LOD<n>_<part>` in collection `P5 | V05 LOD`, placed exactly on the LOD0
  object they replace (`temari_lod_source`). The anchor and its existing children are not changed.
- LOD meshes are shared: one per source geometry and level; the Phase 3 `VEG_*` meshes are reused for sakura,
  and sakura shells reference the original Unity mesh (no copy). Materials are the source materials, so the
  alpha-cutout foliage (`AM_SakuraCards`/`AM_SakuraShell`, Temari/Foliage, cutoff 0.45, queue 2450) is kept.
- Levels and screen heights: sakura 3 (0.3 / 0.1 / culled below 1.2 %), bamboo 3 (0.35 / 0.12 / 1.5 %),
  shrubs 2 (0.25 / culled below 2 %). Policy-retired shrubs are skipped.
- Unity: the bridge adds a `LODGroup` (fade off) to the existing anchor, LOD0 = its existing renderers, and
  creates the new levels as its children. New levels copy the layer, static flags and shadow/probe settings of
  the renderer they replace. The anchor's identity, transform, materials and colliders are untouched.
  Anchored records need format 4, so an older bridge refuses the file instead of building them as new objects.

Sandbox results (V10 copy, policy `collection:P5 | V05 LOD`, live arena unchanged):

| | Before (live) | After (sandbox) |
|---|---|---|
| LOD groups | 0 | 115 on existing anchors (29 SakuraFar, 5 Weeping, 2 groves, 27 bamboo, 52 shrubs) |
| Renderers | 255 | 636 (255 LOD0 + 381 new LOD1/LOD2) |
| Triangles drawn | 490,322 at every distance | LOD0 490,322 · LOD1 251,022 (−49 %) · LOD2 81,128 (−83 %) · beyond: 0 |
| Unique meshes | 218 | 440 (+222 LOD meshes; 5 original meshes reused) |
| Mesh memory (editor) | 26.0 MB | 43.8 MB |
| Materials / textures | 8 / 5 (26.7 MB) | same assets |
| Colliders | 91 | 91 (LOD members have none) |

- Identity: 115 anchors and 255 LOD0 objects: name, world matrix, sibling index, active state, mesh, materials and
  colliders identical to the live objects; no original child added or removed. Members sit on their source
  (max matrix difference 2e-5).
- Pass 1: 496 changes (381 created, 115 LOD groups); passes 2 and 3: **0**. Two exports are byte-identical.
- Duplicate rendering: 0 renderers in more than one level, 0 enabled renderers outside the LOD levels.
- Transitions (rendered at the distance of each band, compared with `ForceLOD`): 291 of 293 bands show exactly
  the expected level; 2 (Shrub_109 LOD0/LOD1) look identical at that distance. The culled band is empty in
  115/115 groups.
- Together with the Phase 3 policy (`policy_combined` test): pass 1 915, passes 2–3 **0**.
- Memory is an editor measurement (sandbox meshes are readable); an imported FBX without Read/Write is smaller.
