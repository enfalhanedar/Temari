# SE417 World Asset Catalogue (Arena V5)

Recorded 2026-12-17. **Planning and inventory only.** No geometry has been edited, the Blender scene has not been saved and nothing has been exported to Unity.

- **World design plan (zones, routes, scale): provisionally approved (2026-12-17).**
- **Individual asset designs: not approved.** Every unique asset below is **Proposed** and is reviewed and approved one by one before production. Reference images will be supplied by the team for selected assets (marked **Ref**).
- The complete per-object inventory is in Appendix A; design briefs for the hero assets are in section 3.12.
- **Revision 2 (2026-12-17):**
  - The team's V5 concept image is the primary visual direction (1.5); the world design revision is in 1.6.
  - Eight new asset families are in 3.13, plus torii variants, the larger Wasabi and the Bamboo Forest creatures.
  - Reserved gameplay features are in section 8; conflicts and unverified calculations are in section 9.
  - Everything added is **Proposed**. The inventory, the approved plan and the approval workflow are unchanged.

- Source scene (read-only inspection): `Desktop/Temari_SE417_Arena_v05_WorldDesign.blend` (content identical to v04; `Temari_SE417_Arena_v04.blend` is preserved and untouched).
- Unity cross-check: `Assets/Scenes/SE417_OpenArena.unity` (Unity-only objects listed separately).
- Related: [`SE417_ARENA.md`](SE417_ARENA.md) (v04 layout, ownership), [`SE417_WORLD_DESIGN_V2.md`](SE417_WORLD_DESIGN_V2.md) (direction).
- Coordinates: Unity (x, z), heights are world y. North = +z.

## 0. Rules for this catalogue

- **No arbitrary decoration.** Every asset has a stated purpose: traversal, boundary, landmark, wayfinding, zone identity or a gameplay reservation. Assets without a purpose are not produced.
- **Approval gate:** design approval per unique asset → production → placement approval per zone. Status values: `Proposed`, `Ref pending`, `Design approved`, `In production`, `Placed`.
- **Ownership:** geometry, colliders and placement are the user's (Blender). Materials, textures, shaders, sky, light, post, VFX and audio are the teammate's (`ArtKit`). This catalogue only states the **material intent** and the slot names; final materials are the teammate's.
- **Shared Level01 assets** (`ART_Sakura_*`, `KIT_*`, `DEC_BambooGrove`, `ART_Terrace_Torii`) are reused as they are. They are never edited for the arena; a replacement is always a new arena asset.
- **Protected references** (player, spawn, plate, pickups, mochi, chopsticks, safety wall, camera, light) are not moved or rescaled in this phase. Any change to them is a separate gameplay approval in Unity.
- **Production method:**
  - **Blender:** all playable geometry and every collider (`_COL`), terrain sculpt, modular structural pieces.
  - **Tripo:** visual shells of hero architecture and selected decorative props. Never a collider; each Tripo asset gets a Blender `_COL` proxy.
  - **Unity:** water surfaces' shading, falls, mist, petals, wind, lights (teammate).

## 1. Scale and visual language

### 1.1 Player-derived scale

Temari: diameter **1.46 m** (radius 0.73). Arena movement (current assets; double-jump figures are calculated, not measured):

| Move | Apex | Flat distance 9 / 13 m/s |
|---|---|---|
| Jump | 2.0 m | 9.9 / 14.3 m |
| Double jump | 3.6 m | ≈ 15.7 / 22.8 m |
| Double jump + air dash | — | ≈ 20 / 27 m |
| Mochi (held) | 3.0 m above mochi | — |
| Mochi + double jump | 4.6 m above mochi | — |

**Design limits** (about 70 % of the maximum):

- Ledge: jump ≤ 1.6 m, double jump ≤ 3.0 m, mochi ≤ 2.5 m, mochi + double jump ≤ 4.0 m.
- Gap: running 7 m, boost 10 m, double jump 11 m, boosted double jump 16 m, expert 19 m. Each metre of drop adds about 1.2 m.
- Landings ≥ 8 m deep; islands ≥ 10 m across; beams ≥ 1.2 m flat top.
  - Rev 2: bridges now follow the bridge widths in 1.2. The 1.2 m minimum remains only for non-bridge beams such as ridge beams and accents.
- Walkable surfaces ≤ 24 m high. Non-walkable spires may go higher.
- **Boundaries** must be ≥ 5 m above the playable ground next to them, and no mochi within 15 m of a boundary.

### 1.2 Architectural scale ("Temari scale")

The world is built about **2× human Japanese proportions**, so the ball reads like a small child in a giant's town.

| Measure | Value | Ball ratio |
|---|---|---|
| Base module (ken) | 3.0 m | ≈ 2 balls |
| Storey height | 5.0 m | ≈ 3.4 balls |
| Doorway / gate opening (rollable) | ≥ 4 m wide × 5 m high | camera clearance |
| Ceremonial opening (torii, palace gate) | 10 m wide × 9–11 m high | — |
| Post / pillar thickness | 0.8 m (house) · 1.4 m (torii, palace) | chunky |
| Eave overhang | 2.5–3.0 m | — |
| Railing | 1.2 m (stops the ball) | — |
| Walkable roof slope | ≤ 28°, smooth collider, rounded ridge | — |
| Ramps | ≤ 12° everyone · 12–25° momentum | — |
| Stairs | visual only, always over a smooth ramp collider | — |
| Bridge, normal (rev 2) | 4–6 m wide | ≈ 3–4 balls |
| Bridge, challenging (rev 2) | 2.5–3.5 m wide, **pending traversal tests** | ≈ 1.7–2.4 balls |

### 1.3 Visual language

- Soft, warm, handcrafted Japanese fantasy; monumental but cute. Not photoreal.
- **Shapes:** chunky proportions, generous bevels (≥ 0.15 m on architecture, ≥ 0.3 m on rock), exaggerated sori roof curves, rounded rock forms in layered strata. No needle-thin details, no sharp boxes.
- **Silhouette hierarchy:** one hero per zone; everything else is a supporting family.
- **Colour intent** (teammate finalises): vermilion lacquer (`AM_LacquerRed`) for sacred structures; white plaster + dark timber (`M_Greybox_Plaster`, `KM_DarkWood`) for palace and town; grey-blue tile roofs (`M_Greybox_Roof`); warm ochre stone with moss caps (`KM_Stone`); pink sakura (`AM_SakuraCards`); pastel mochi (`KM_Mochi`, sakura, yomogi).
- **Budgets (guide):** hero Tripo shells ≤ 30k tris; family assets ≤ 8k; props ≤ 3k. Colliders: convex hulls or smooth low-poly surfaces, never the Tripo mesh.

### 1.4 ID scheme

`<CAT>-<FAMILY>[-<VARIANT>]`. Categories: `ARC` architecture, `MOD` modular pieces, `TER` terrain formations, `TRV` traversal, `VEG` vegetation, `DEC` decoration, `WAT` water, `HAZ` hazards, `GPL` gameplay objects, `BND` boundaries, `FAR` background. IDs are stable; if an asset is dropped its ID is retired, never reused.

Zone codes: `SP` Spawn Approach, `PL` Sakura Palace, `MT` Mountain Shrine, `MH` Momentum Hills, `LK` Lake and Falls, `RV` Sakura River, `TW` Machiya Town, `MG` Mochi Garden, `ZG` Zen Garden, `BF` Bamboo Forest, `SK` Sky Gardens, `BD` Boundary, `FAR` background.

### 1.5 Primary visual reference: V5 concept image (rev 2)

The team supplied this image on 2026-12-17. It sets **mood, density, colour and silhouettes**. It is not a spatial blueprint: zone positions, sizes and routes still follow the approved plan (section 5). The image is not stored in the repo (see open decisions).

**What the image establishes (adopted as direction):**

- **Spacious meadows:** large, smooth lawns between zones. Structures sit on stone bases or plinths, not scattered across the grass.
- **Palace:**
  - a stone base with a switchback stair-ramp to a vermilion karahafu gate;
  - an open plate court with a weeping sakura;
  - white corner turrets joined by roofed galleries;
  - a three-tier keep with golden shachihoko.
- **Mountain:**
  - a spiral road with mochi on the bends and red torii along it;
  - a kakezukuri stage on a timber lattice with hanging banners;
  - a summit shrine with sakura.
- **Mochi Garden:**
  - a kagami mochi with daidai and a red-white skirt on a stone drum;
  - a tiled pavilion with lanterns;
  - pastel mochi (pink, white, yomogi) on round stone plinths;
  - a red chopstick bridge rising from the garden toward the palace.
- **Sky:**
  - two floating rock islands with bonsai pines and stone lanterns, joined by **strings of hanging lanterns**;
  - a higher island with sakura and a torii over small clouds;
  - a **pair of giant red chopsticks** descending from it to a long green hill (Momentum Hills).
- **Lake and falls:**
  - a two-tier waterfall with lantern-lit caves;
  - **giant pink lotus pads stepping up the cliff**;
  - an island pavilion with a torii, reached by a red taikobashi.
- **River:**
  - sakura-pink water with petals and round stepping stones;
  - a red arched bridge, and a flat red rail bridge beside stepping stones.
- **Zen garden:** raked gravel circles with moss-capped standing stones.
- **Town:**
  - dark-timber machiya with purple noren (sakura crest);
  - a lattice fire tower and paper lanterns;
  - a tile-capped wall.
- **Edges and background:** bamboo forest along the back edge, rounded mossy boulders in the foreground, and a misty valley with a pagoda town in the far distance.

**Where the image differs from the approved plan (plan prevails until the team decides):**

- **Orientation and zone positions differ.** In the image, the mountain and town share one side and the falls and zen garden the other. The plan keeps the mountain NE, the town NW, the lake SE and the zen garden SW.
- **Fewer, stronger sky elements.** The image shows 3 islands plus lantern strings; rev 2 asks for 5–7 platforms (1.6).
- **None of the eight rev 2 families appears in the image.** They extend the direction rather than copy it: ceramic bowls, seiro, wagasa, poison plants, geta, maneki-neko, wagashi and lacquer trays. Each needs its own reference or design sheet.
- **The image's chopstick bridges look about 1 m wide.** Rev 2 bridge widths (2.5–3.5 m) make them visibly chunkier (section 9).
- **A round basin shows on the plate court.** The protected serving plate stays exactly where it is; the basin is not adopted.

### 1.6 World design revision 2 (Proposed)

The zones, plate position, spawn, boundaries, 24 m walkable limit and design limits (1.1) are unchanged. Every point below is Proposed.

1. **Sky Gardens become a chain of 6 platforms with distinct silhouettes** (target 5–7):

   | # | Platform | Family | Top | Silhouette |
   |---|---|---|---|---|
   | S1 | Lantern Isle | `TRV-SKYISLE` Lantern | 13 | Rock island, stone lanterns (image) |
   | S2 | Bonsai Isle | `TRV-SKYISLE` Bonsai | 12 | Rock island, cloud-pruned pine (image) |
   | S3 | Chawan Garden | `TRV-SKY-CERAMIC-A` | 11.5 | Floating tea bowl with a moss garden inside |
   | S4 | Lacquer Tray | `TRV-LACQUER-TRAY-FLOAT` | 10.5–11 | Flat red-black tray, tassels |
   | S5 | Wagasa Stair | `TRV-WAGASA` × 3 | 14 / 16.5 / 19 | Open parasols rising toward S6 |
   | S6 | Cloud Garden | `TRV-SKYISLE-CLOUD` (hero) | 20 | Cloud rock, sakura, sky torii (image) |

   - **Main line** (Proposed; gaps 8–9 m, each step down ≤ 1.5 m): Stage 14 → S1 → S2 → S3 → S4 → palace north gallery 10.5. It replaces the earlier 2-island line.
   - **Upper branch:** S3 → S5 wagasa stair (rises ≤ 2.5 m per step) → S6.
   - The keep-roof link (21 → 20) and the Sky Chopstick Bridge from S6 to Momentum Hills are kept.
   - **Decoration:** lantern strings (`DEC-LANTERN-FLOAT`, `_NOCOL`) hang between S1–S2–S3 as in the image. They also mark the line.
   - Coordinates are not fixed. The chain needs about 75–90 m of curved path between the Stage and the palace (9.2).
2. **Mochi Garden → "Wagashi Tea Garden"**, a Japanese culinary fantasy around the kagami mochi:
   - **Nodate tea court:** red wagasa shading a red felt mat (hi-mōsen), on lacquer trays used as plaza floors.
   - **Wagashi platforms** (`TRV-WAGASHI`) and **seiro stacks** (`TRV-SEIRO`, the steamers that cook mochi rice).
   - The kagami mochi on its sanbō stand with the red-white skirt (image).
   - The red chopstick bridge to the palace (image; `TRV-HASHI` 30 m).
   - Optional mochitsuki landmark: usu mortar and kine mallet. **Unnumbered candidate**; it gets an ID only if the team wants it.
3. **Torii variants with meaning**, not just scale (3.1):
   - Myōjin L and M: vermilion; avenue and shrine.
   - Small S: path and senbon tunnel.
   - Shinmei: plain cedar; zen garden and bamboo.
   - Ryōbu water torii: lake, with support legs.
   - Sky torii: cloud garden.
4. **Bridge widths:** normal 4–6 m, challenging 2.5–3.5 m, **pending traversal tests**. Rows are updated in 3.1 and 3.4, and conflicts are listed in section 9.
5. **Larger Wasabi** (`HAZ-WASABI-L`, 3.13): about 2.2–3.0 m tall per variant, more threatening but still cute. Resizing is a gameplay change in Unity (section 8). Level01's kitchen Wasabi is not changed.
6. **Organic powdered mochi:**
   - **Geometry:** uneven squash, soft sag over plinth edges, finger dimples, powder gathered at the base.
   - **Flour puff VFX on bounce:** a teammate cue, triggered by the existing `MochiBounce.Bounced` event that `ChallengeFeedback` already listens to, so no new code is needed for bouncing mochi. Static mochi (garden spiral) have no event; a landing puff there needs a hook (section 8).
   - **Look reference:** Level01's starch and flour-dust look (`KM_MochiStarch`, `KM_FlourDust`). Only the look is referenced, never the meshes.
7. **Bamboo Forest creatures:** original visual concepts only (`HAZ-CREATURE-*`, 3.13). Behaviours are reserved.
8. **Spacious rolling areas and natural boundaries are preserved:**
   - New families sit on existing zone footprints or in the air over meadows.
   - Open ground stays at about 55–60 %.
   - No new asset is placed on a boundary. No bouncy asset sits within 15 m of a boundary.
9. **Momentum Hills, distinctive in look and play ("Matcha Hills"):**
   - **Look:** tea-field terraces whose rows follow the contours (`VEG-CHABATAKE`). They read as speed lines from above, and the green differs clearly from the meadow lawn.
   - **Landmark:** an optional giant bamboo tea whisk, `DEC-CHASEN` (candidate).
   - **Play:**
     - the kept halfpipe;
     - a sunken **chawan skate bowl** (`TRV-SKY-CERAMIC-G`);
     - banked berm turns;
     - the existing Rolling Waves as rollers;
     - the Sky Chopstick landing.
   - **Flow-zone rule:** no railings, no ledges over 0.5 m, no hard stops.

## 2. Inventory of the existing scene (v05 = v04)

Counts are root objects (an instance with child parts counts once). Fate: **Retain** (as is), **Redesign** (same role, new shape or scale), **Replace** (new asset in the catalogue), **Remove**.

### 2.1 Arena dressing (`Arena_Dressing`, 48)

| Asset type | Count | Size (W × H) | Source | Fate | Becomes |
|---|---|---|---|---|---|
| Torii (`Torii_02–05, 12–15`) | 8 | 4.5–5.7 × 6 m | Level01 `ART_Terrace_Torii` | Replace | `ARC-TORII-L/M` |
| Paper street lantern (`StoneLantern_*`) | 8 | 2 × 2.5 m | Level01 `KIT_Lantern_Street` | Retain 6 in town; remove 2 (`_10/11`, no purpose) | `DEC-LANTERN-STREET` |
| Garden pavilion (`Pavilion_16/17`) | 2 | 10–12 × 5.6 m | greybox | Replace | `ARC-AZUMAYA` |
| Summit shrine | 1 | 15.8 × 11 m | greybox | Replace | `ARC-HONDEN` |
| Wooden deck / pier (`Deck_18/19`) | 2 | 6–8 × 2.2 m | greybox | Replace | `MOD-DECK` piers |
| Mochi post (`MochiPost_06–09`) | 4 | 3–4 × 0.8–4.3 m | greybox | Remove (v02 leftover) | — |
| Rock (`Rock_41–47`) | 7 | 2–3 × 1.2–1.7 m | default material | Remove | — |
| Stepping stone (spawn, `SteppingStone_38–41`) | 4 | 5–7 × 0.6 m | Level01 `KIT_SteppingStone` | Redesign | `TRV-STEPSTONE-GARDEN` |
| Large sakura (`SakuraFar_25–29`) | 5 | 18–27 × 20–24 m | Level01 `ART_Sakura_Far` | Retain, re-place with purpose | `VEG-SAKURA-L` |
| Weeping sakura (`SakuraWeeping_20–24`) | 5 | 22–25 × 15.5 m | Level01 `ART_Sakura_Weeping` | Retain, re-place | `VEG-SAKURA-WEEP` |
| Bamboo grove (`BambooGrove_30/31`) | 2 | 48 × 31 m | Level01 `DEC_BambooGrove` | Retain, move into BF | `VEG-BAMBOO-GROVE` |

### 2.2 River and bridges

| Asset type | Count | Size | Fate | Becomes |
|---|---|---|---|---|
| River surface (`Arena_River_Surface`) | 1 | 150 m span | Redesign (reshape into lake + river) | `WAT-RIVER`, `WAT-LAKE` |
| River petal emitters (`Arena_RiverPetals`) | 43 | — | Retain (Unity, teammate re-places) | `WAT-PETALS` |
| Arched bridge `Arena_Bridge_01` | 1 | 19 × 3 m | Redesign (scale, style) | `ARC-BRIDGE-ARCH` |
| Log bridge `Arena_Bridge_02` | 1 | 17 × 0.8 m | Redesign | `ARC-BRIDGE-LOG` |
| High-arch bridge `Arena_Bridge_05` | 1 | 17.5 × 2.6 m | Replace (lies in the new lake) | `ARC-TAIKOBASHI` |
| `Arena_Bridge_03/04` | 2 | — | Already disabled (ford, shallows) | — |
| Stepping stones (`SakuraRiver_SteppingStone_01–04`) | 4 | 2.8 m | Redesign (scale ×1.3) | `TRV-STEPSTONE-RIVER` |
| Koi Leap rocks L/R | 2 | 4–5 × 3 m | Remove (lake replaces the crossing) | — |
| Kame / Tsuru rocks | 2 | 3–5 m | Redesign | `TRV-STEPSTONE-SACRED` |

### 2.3 v03/v04 landmarks (`SE417_New_*`)

| Group | Objects | Content | Fate | Becomes |
|---|---|---|---|---|
| Sakura Castle | 12 | Ninomaru + Honmaru ishigaki (7.3 / 10.5 m), keep walls + roofs (to 20.9 m), ramps W/E/inner, Ishigaki Wave, Dash Wave, 3 mochi pads | Replace (reads as a pyramid) | `PL` assets |
| Mountain Shrine | 42 | 11 road-edge rock piles, 5 back-cliff blobs (≈ 25 m), 19 shrubs (`_NOCOL`), 7 mochi pads | Rocks + shrubs: Remove. Cliffs: Replace. Pads: Redesign | `TER-MASSIF-MT`, `TER-CLIFF`, `TRV-MOCHI` |
| Mochi Garden | 17 | Kagami mochi (6.8 m), 6 spiral mochi + plinths, 3 free mochi | Redesign (scale up) | `TRV-MOCHI`, `TRV-PLINTH` |
| Rooftop Village | 18 | 6 houses (walls + sori roofs, ridges 4.5–5.5), roof bridge, back-lane ramp, fire tower (8 m), well + pad | Redesign (keep sori-roof idea, scale ×1.8) | `TW` assets |
| Zen Garden | 11 | Sanzon triad, Hōrai group + peak (7.6), low and tall stones, 2 pads | Redesign (keep layout, rescale ×1.3) | `TER-ROCKGROUP` |
| Waterfall | 13 | 2 cliff arcs (≈ 14 m), curtain (`_NOCOL`), cave walls/roof/back, cave ledge, 5 shrubs | Replace | `TER-FALLS`, `TER-CAVE`, `WAT-FALLS` |
| Boundary rocks (`BND_Rocks_*`) | 51 | 7–13 m rock clusters in a ring at r ≈ 91 | Remove (artificial ring) | `BND` families |
| Mochi pads (`MochiPad_*`) | 13 | 2.9 × 0.9 m placeholders (Unity: `Mochi_Arena` instances) | Redesign | `TRV-MOCHI-S/M` |

### 2.4 Perimeter (`SE417_Perimeter`)

| Asset type | Count | Size | Fate | Becomes |
|---|---|---|---|---|
| Outer ground | 1 | 1800 m | Retain | `FAR-GROUND` |
| Mountain layers | 3 | 940–2040 m, 92–207 m tall | Retain | `FAR-MOUNTAINS` |
| Mid hills (`KIT_Hill`) | 8 | 80–118 × 27–48 m | Retain | `FAR-HILLS` |
| Village silhouettes (incl. 5-tier pagoda) | 3 (22 parts) | 110–123 × 20–33 m | Retain | `FAR-VILLAGE` |
| Forest bands (green, pink, trunks) | 3 | 615 m ring | Retain | `FAR-FOREST` |
| Sakura belt (`ART_Sakura_Far`) | 24 | 14–29 × 13–23 m | Retain | `FAR-SAKURA` |
| Boundary bamboo clumps | 27 | 6–12 × 11–13 m | Retain on the BF side; remove elsewhere | `VEG-BAMBOO-CLUMP` |
| Tsuiji garden walls | 4 | 9–13 × 3.8 m | Redesign (taller, NW only) | `BND-TSUIJI` |
| Boundary rock clusters | 55 | 5–14 × 3–6 m | Remove (artificial ring) | — |
| Clipped shrubs (green / pink) + `Shrubs_COL` | 58 + 58 | 6.5–14.6 × 2.7–4.2 m | Redesign as hedge terraces | `BND-HEDGE-TERRACE`, `VEG-HEDGE-KARIKOMI` |

### 2.5 Gameplay and protected references (not changed in this phase)

| Object | Count | Fate |
|---|---|---|
| `ServingPlate` (Ø 4.5 m at (0, 10.56, 0)) | 1 | Retain position. Enlargement to Ø 9 m is a separate Unity approval (`GPL-PLATE`). |
| `Mochi_01–05` + `Mochi_COL` | 5 | Retain logic; re-placed later in Unity |
| `Chopsticks_06/07` (`Hazard_ChopstickPair`) | 2 | Retain; re-placed later onto `TRV-HASHI` routes |
| Pickups Nori / Avocado / Shrimp | 3 | Retain; re-placed later |
| `SpawnPoint`, `Temari`, `Arena_SafetyWall` (40 m bounding box), camera, light | 5 | Retain |
| Plan overlays (`SE417_Layout_Plan` 23, `SE417_Themed_Plan` 92) | 115 | Replace with a V5 plan overlay (never exported) |

### 2.6 Unity-only arena objects (for reference)

`Mochi_Arena` instances (13), collectibles (46: petals, golden senbei, star mochi, Kin-Temari), `ChallengeWasabiSpawn` (8), terrain kickers and halfpipe (heightmap features, no meshes). These keep working; their positions are re-snapped after the new geometry is approved.

## 3. Proposed asset catalogue

Columns: **ID** · **Asset** · **Purpose** · **Dimensions** (W × D × H, metres) · **Visual direction** · **Method** · **Collider** · **Placement** (zone × count). All statuses are `Proposed`.

### 3.1 Architecture (ARC)

| ID | Asset | Purpose | Dimensions | Visual direction | Method | Collider | Placement |
|---|---|---|---|---|---|---|---|
| `ARC-KEEP` **Ref** | Palace keep (tenshu) | Arena hero landmark; walkable roof bands | 22 × 18, ridge 34; eaves 16 / 21 / 27 | Three tiers, white plaster, dark timber, grey-blue tiles, chunky shachihoko, karahafu and chidori gables | Tripo shell + Blender roof bands | Box walls; smooth roof-band surfaces at 16 and 21 (walkable); top tier not walkable | PL × 1 |
| `ARC-YAGURA` **Ref** | Corner turret | Flank the plate court; roof as a ramp | 10 × 10, deck +7, ridge 16 | Two-storey, curved hip roof, white walls | Tripo shell + Blender roof | Box + smooth roof | PL × 2 (SW, SE) |
| `ARC-YAGURA-FIRE` | Fire tower | Town vertical goal and lookout | 7 × 7 × 16, deck 12 | Open timber lattice, small bell roof | Tripo + Blender deck | Deck + 4 posts | TW × 1 |
| `ARC-WATARI` | Covered gallery bridge | High link between turrets over the gate | 26 × 6, deck 14 | Roofed corridor with lattice windows | Blender deck + Tripo shell | Deck + side rails 1.2 m | PL × 1 |
| `ARC-GATE-KARA` **Ref** | Karahafu gate | South entrance; curved roof is a launch lip | 16 wide, opening 10 × 9 | Cusped roof, vermilion beams, brass caps | Tripo + Blender roof lip | Pillars + smooth roof | PL × 1 |
| `ARC-TORII-L` **Ref** | Grand torii | Ceremonial avenue, route marking | 13 h, 10 clear span, pillars Ø 1.4 | Myōjin style, vermilion, black kasagi, plump proportions | Tripo | 2 capsules (pillars only) | SP × 4, MT × 1 |
| `ARC-TORII-M` | Shrine torii | Shelf gates on the pilgrim road | 8 h, 6 span, Ø 0.9 | Same family, simpler | Tripo (variant) | 2 capsules | MT × 2 (rev 2: the LK and SK torii become `-WATER` and `-SKY`) |
| `ARC-TORII-S` (rev 2) | Path torii | Senbon tunnel from spawn to the mountain steps; small path gates | 6 h, 4.5 span (rollable ≥ 4 × 5), Ø 0.7 | Myōjin, vermilion, slimmer kasagi, close spacing (2–3 m) so a row reads as a tunnel | Tripo (variant) | 2 capsules | SP/MT tunnel × 8–10 |
| `ARC-TORII-SHINMEI` **Ref** (rev 2) | Plain cedar torii | Marks the natural and sacred zones: calm, unpainted | 9 h, 7 span, Ø 1.0 | Straight kasagi, round unpainted cedar posts, shimenawa rope | Tripo | 2 capsules | ZG × 1, BF × 1 |
| `ARC-TORII-WATER` **Ref** (rev 2) | Ryōbu water torii | Lake landmark standing in the shallows; frames the island shrine | 12 h, 9 span, main Ø 1.3 + 4 support legs | Vermilion, ryōbu style with braced support legs, reflection in the lake | Tripo | Main pillars + legs (capsules) | LK × 1 (in the 0.4 m rim shallows) |
| `ARC-TORII-SKY` (rev 2) | Sky torii | Marks the cloud garden and its special ingredient | 7 h, 5 span, Ø 0.8 | Myōjin, gold-capped, slightly weathered; small cloud puffs at the feet (image) | Tripo (variant) | 2 capsules | SK × 1 (on S6) |
| `ARC-HONDEN` **Ref** | Summit shrine hall | Mountain landmark | 18 × 14 × 12 | Nagare-zukuri roof, vermilion frame, gold trims | Tripo | Box + walkable roof (eave 3 m above summit) | MT × 1 |
| `ARC-STAGE` **Ref** | Kakezukuri wooden stage | Sky route launch, view over palace | Deck 18 × 12 at 14 m; stilts down to the 8 m shelf | Massive timber lattice, warm honey wood, hanging lanterns | Blender deck + `MOD-STILT`; Tripo railing detail | Deck + rail 1.2 m (open front edge as launch) | MT × 1 |
| `ARC-MACHIYA` **Ref** | Town house | Rooftop route | 14 × 12, eaves 6, ridge 9.5 | Two storeys, lattice front, noren, sori roof | Tripo facade + Blender `MOD-ROOF-SORI` | Box walls + smooth roof | TW × 4 (variants A, B) |
| `ARC-RYOKAN` **Ref** | Three-storey inn | Town anchor and highest roof | 18 × 14 × 14 | Stacked balconies, lanterns, curved roofs | Tripo + Blender roofs | Box + smooth roofs | TW × 1 |
| `ARC-AZUMAYA` | Garden pavilion | Rest point, roof hop (eave 3 m) | 8 × 8 × 7 | Thatched or tiled square roof | Tripo | 4 posts + roof | MG × 1, LK × 1 |
| `ARC-BENTENDO` **Ref** | Island shrine | Lake focal point, special-ingredient spot | 8 × 6 × 7 | Small vermilion hall on a stone base | Tripo | Box + base | LK × 1 |
| `ARC-TAIKOBASHI` | Red arch bridge | Shore-to-island crossing | 24 × 4, rise 3.5, ends ≤ 18° | Lacquered drum bridge, brass caps | Blender deck + Tripo rails | Smooth deck + rails | LK × 1 |
| `ARC-BRIDGE-ARCH` | Arched river bridge | River crossing (replaces Bridge_01 visuals) | 22 × 5, rise 2.5 | Timber, stone abutments | Blender | Deck + rails | RV × 1 |
| `ARC-BRIDGE-LOG` | Log bridge | Challenging crossing | 18 × **2.5–3.5** flat top (rev 2; was 1.6), pending traversal tests | Single giant log, adzed flat top, moss on the sides | Blender | Smooth log top | RV × 1 |
| `ARC-ROOFBRIDGE` | Covered roof bridge | Link between town roofs | 14 × 4, deck 10 | Lacquered, small roof | Blender + Tripo rails | Deck + rails | TW × 1 |

### 3.2 Modular structural pieces (MOD, Blender)

| ID | Piece | Purpose | Dimensions | Visual direction | Collider | Used in |
|---|---|---|---|---|---|---|
| `MOD-ISHI-WALL` | Battered stone wall | Palace base, terraces | Modules 8 m; heights 3.5 / 7 m; concave batter | Large fitted stones (texture), rounded top coping | Smooth face | PL, MT, TW |
| `MOD-ISHI-CORNER` | Corner | Same | 7 m tall, sangi-zumi corner | Same | Smooth | PL |
| `MOD-ISHI-CURVE` | Musha-gaeshi quarter pipe | Momentum wall to the 7 m deck | 12 wide, 7 high, radius 6 | Same stones | Smooth curve | PL × 1 (E) |
| `MOD-RAMP-STONE` | Stair-ramp | Accessible climb | 6 / 12 wide, ≤ 12° | Visual steps, kerb stones | Smooth ramp | PL, MT |
| `MOD-ROOF-SORI` | Sori roof | Walkable, accelerating roofs | Widths 12 / 14 / 18; ridge rounded; 0.3 m eave lip at ≈ 28° | Tile pattern by texture, up-turned eaves | The roof surface itself | TW, PL, ARC |
| `MOD-DECK` | Plank deck module | Piers, landings | 3 × 3, thickness 0.4 | Warm timber | Box | RV, LK, MT |
| `MOD-STILT` | Kakezukuri lattice post | Stage support | 1.2 × 1.2, sections 6 m | Honey wood, cross beams | Box per post | MT |
| `MOD-RAIL` | Railing | Edge guard | 3 m modules × 1.2 m | Timber or lacquer | Box | All decks |

### 3.3 Terrain formations (TER, Blender)

| ID | Formation | Purpose | Dimensions | Visual direction | Collider | Placement |
|---|---|---|---|---|---|---|
| `TER-MASSIF-MT` | Mountain massif (heightmap) | Mountain Shrine body | 70 × 60; shelves 8 / 14 / summit 24 | Layered, organic, spiral road carved in | Terrain | MT |
| `TER-CLIFF` **Ref** | Cliff face family | Readable vertical walls and boundaries | Variants A straight, B concave, C corner; heights 5 / 10 / 20; 12–20 wide | Horizontal strata, rounded edges, moss caps | Simplified mesh | MT, LK, BD |
| `TER-SHELF` | Ledge shelf | Walkable steps in cliffs | 6–10 deep | Flat mossy tops | Mesh | MT, LK |
| `TER-FALLS` **Ref** | Two-tier falls shelf | Waterfall backdrop | Upper lip 18, pool 8, lower lip 8 → lake | Cliff horseshoe, stepped pools | Mesh | LK |
| `TER-CAVE` | Cave shell | Hidden areas | Lower 10 × 8 × 5 (lake level); upper 8 × 6 × 4 (behind upper fall) | Smooth rounded rock, glowing ferns (VFX later) | Mesh (inside) | LK × 2 |
| `TER-LAKE-BASIN` | Lake bed (heightmap) | Cleansing Lake | 45 × 30; rim shallows 6 wide at −0.4; centre −1.5 | Soft sand rim | Terrain | LK |
| `TER-ROCKGROUP` | Sacred rock groups | Zen garden traversal | Existing tops ×1.3 (peak ≈ 9) | Flat-topped, rounded | Mesh | ZG |
| `TER-HILLS-S` | Southern sakura hills | Natural boundary | 6–10 high | Rolling, planted | Terrain | BD (S) |
| `TER-BAMBOO-SLOPE` | Bamboo slope | Natural boundary | Rises 6 m over 20 m | — | Terrain | BF |

### 3.4 Traversal structures (TRV)

| ID | Asset | Purpose | Dimensions | Visual direction | Method | Collider | Placement |
|---|---|---|---|---|---|---|---|
| `TRV-MOCHI-S` | Mochi pad | Bounce step | Ø 3.5 × 1.2 | Rev 2: organic, uneven squash, finger dimples, soft sag over plinth edges, powder gathered at the base; flour puff VFX on bounce (teammate cue) | Blender | Hull (bounce via `Mochi_Arena`) | MT 7, PL 2, TW 1, ZG 2 |
| `TRV-MOCHI-M` | Large mochi | Garden spiral, chains | Ø 5 × 1.6; colours white / sakura / yomogi | Same organic, powdered family (rev 2). Spiral mochi are static: a landing puff there needs a hook (section 8) | Blender | Hull | MG 6 + 3 free |
| `TRV-MOCHI-KAGAMI` **Ref** | Giant kagami mochi | Mochi Garden hero, launch to the West Chopstick Bridge | Ø 14, two tiers, top 8, daidai Ø 3 (`_NOCOL`) | Glossy stacked mochi, paper skirt | Blender body + Tripo daidai and skirt | Hull per tier | MG × 1 |
| `TRV-PLINTH` | Stone plinth | Raises mochi | Ø 4.5; heights 1–6 | Round stone drum | Blender | Hull | MG, MT |
| `TRV-HASHI` **Ref** | Giant chopstick beam | Challenging bridges | Lengths 18 / 30 / 40; walk lane **2.5–3.5** (rev 2; was 1.2–1.6), pending traversal tests. Either one oversized stick or two sticks laid touching (no gap a ball can enter); tapered tip | Lacquered, gold bands, chunky | Blender | One smooth lane surface across both sticks | PL–MG (30 m), SK–MH (40 m, 17°), RV (18 m) |
| `TRV-HASHIOKI` | Chopstick rest | Mid-route rest and landing | 4 × 2 × 1.5 | Ceramic, sakura motif | Tripo | Hull | On `TRV-HASHI` routes × 3 |
| `TRV-SKYISLE` **Ref** | Floating island | Sky route | Tops Ø 10–14; underside 6–10 deep; variants Lantern, Bonsai | Mossy top, rock underside with roots, soft silhouette (image) | Blender | Top surface + underside hull | SK × 2 (rev 2: S1 top 13, S2 top 12) |
| `TRV-SKYISLE-CLOUD` | High cloud garden | Expert reward, special ingredient | Ø 16, top 20 | Cloud-shaped rock with sakura | Blender | Same | SK × 1 |
| `TRV-LOTUS` **Ref** | Giant lotus pad on stem | Lake climb to the upper cave | Ø 4–6, tops 0.5–6 | Pink lotus pads | Blender | Hull top | LK × 6 |
| `TRV-STEPSTONE-RIVER` | River stepping stone | Shallow crossing | Ø 3.5, flat top | Mossy | Blender | Hull | RV × 4 |
| `TRV-STEPSTONE-GARDEN` | Garden stepping stone | Spawn path | 5 × 3 × 0.5 | Flat cut stone | Blender | Hull | SP × 4 |
| `TRV-STEPSTONE-SACRED` | Kame / Tsuru rocks | River hop | Tops +1 / +2.7 | Turtle and crane shapes | Blender | Hull | RV × 2 |
| `TRV-RAMP-GRAND` | Palace switchback ramp | Accessible palace climb | 12 wide, 12°, to 7 then 10.5 | Stone with kerbs | Blender (`MOD-RAMP-STONE`) | Smooth | PL × 1 |
| `TRV-KICKER` | Launch lip | Momentum jumps | Existing terrain kickers; restyle as stone/timber lips | — | Terrain/Blender | Smooth | MH, RV (existing) |

### 3.5 Vegetation (VEG)

| ID | Asset | Purpose | Dimensions | Method | Collider | Placement |
|---|---|---|---|---|---|---|
| `VEG-SAKURA-L` | Large sakura (existing) | Zone framing, landmarks | 18–27 × 20–24 | Level01 asset | Trunk capsule | MT, LK, SP (≤ 6) |
| `VEG-SAKURA-WEEP` | Weeping sakura (existing) | Focal trees | 22–25 × 15.5 | Level01 asset | Trunk capsule | LK shore, PL court, TW (≤ 5) |
| `VEG-BAMBOO-GROVE` / `-CLUMP` | Bamboo (existing) | W boundary, creature reserve | 48 × 31 / 6–12 × 12 | Level01 / perimeter assets | Culm hulls | BF |
| `VEG-HEDGE-KARIKOMI` | Clipped hedge | Route edges, boundary terraces | Modules 6 × 3 × 2.5–5 | Blender | Box | BD (NW), TW |
| `VEG-PINE-BONSAI` **Ref** | Giant bonsai pine | Sky island identity | 10 × 8 | Tripo | `_NOCOL` (or trunk hull) | SK × 2 |
| `VEG-MOSS-CAP` | Moss cushions | Cliff readability | 2–4 m | Blender | `_NOCOL` | TER-CLIFF tops |
| `VEG-LOTUS-DECO` | Floating lotus leaves | Lake surface detail | 1–2 m | Tripo | `_NOCOL` | LK |
| `VEG-POISON` **Ref** | Poisonous plant family | Rev 2: visual design proposed (3.13); poison mechanics still reserved | Area 25 × 20 at (60, −25) | Blender cards + Tripo | `_NOCOL` | Marsh |

### 3.6 Decoration (DEC, purpose-bound only)

| ID | Asset | Purpose | Dimensions | Method | Collider | Placement |
|---|---|---|---|---|---|---|
| `DEC-TORO-L` **Ref** | Stone lantern (tōrō) | Wayfinding at route forks | 1.8 × 3.5 | Tripo | Capsule | Junctions × 10 |
| `DEC-LANTERN-STREET` | Paper street lantern (existing) | Town street | 2 × 2.5 | Level01 asset | Capsule | TW × 6 |
| `DEC-LANTERN-FLOAT` | Floating paper lanterns | Mark the sky route line | 1.2 × 1.6 | Tripo | `_NOCOL` | SK × 8 |
| `DEC-SHIMENAWA` | Sacred rope + shide | Mark secret / special-ingredient spots | 3–6 long | Tripo | `_NOCOL` | Caves, cloud garden, summit, island |
| `DEC-CHOCHIN` | Hanging lanterns | Part of `ARC-STAGE`, `ARC-RYOKAN` | 0.8 × 1.2 | Tripo (inside the ARC asset) | — | — |

### 3.7 Water (WAT)

| ID | Asset | Purpose | Method | Collider / trigger | Placement |
|---|---|---|---|---|---|
| `WAT-RIVER` | Sakura River surface (reshaped) | Existing river, staining | Blender mesh; material retained (`M_Arena_SakuraRiver`) | Existing trigger behaviour | RV |
| `WAT-LAKE` | Cleansing Lake surface | Lake, future cleanse | Blender mesh, same material family | Reserved cleanse trigger zone (not built) | LK |
| `WAT-FALLS-UPPER` / `-LOWER` | Falls curtains | Backdrop; hides caves | Blender `_NOCOL` mesh; VFX by teammate | None | LK |
| `WAT-POOL` | Falls pool | Mid-level basin at 8 m | Blender | Floor mesh | LK |
| `WAT-PETALS`, `WAT-MIST` | Petals, spray | Atmosphere | Unity (teammate) | — | RV, LK |

### 3.8 Hazards (HAZ)

| ID | Asset | Status |
|---|---|---|
| `HAZ-CHOPSTICK-PAIR` | Existing `Hazard_ChopstickPair` | Retain; placed on hashi routes later (Unity) |
| `HAZ-WASABI` | Existing `Hazard_Wasabi_Kitchen` + variants | Retain in Level01 unchanged. Rev 2: arena enlargement proposed as `HAZ-WASABI-L` (3.13); a separate gameplay decision |
| `HAZ-POISON-PLANT` | — | Reserved area only (marsh, 60, −25) |
| `HAZ-CREATURE` | — | Reserved area (Bamboo Forest edge). Rev 2: visual concepts proposed (3.13); behaviours reserved |

### 3.9 Gameplay objects (GPL)

| ID | Object | Note |
|---|---|---|
| `GPL-PLATE` | Serving plate | Position kept (0, 10.56, 0) in the plate court; proposed Ø 9 m needs Unity approval |
| `GPL-MOCHI` | `Mochi_Arena` prefab | Behaviour kept; visual swaps to `TRV-MOCHI-*`; scale change needs approval |
| `GPL-PICKUP` | Nori, Avocado, Shrimp | Re-placed after geometry approval |
| `GPL-COLLECT` | 46 collectible spots | Re-snapped; special-ingredient spots reserved (caves, cloud garden, summit, island) |
| `GPL-SPAWN` | Spawn (8, 62) | Kept |

### 3.10 Boundaries (BND)

| ID | Asset | Dimensions | Method | Placement |
|---|---|---|---|---|
| `BND-CLIFF` | `TER-CLIFF` used as a wall | ≥ 8 high | Blender | N, NE |
| `BND-FALLS` | Falls cliffs | 14–20 | Blender | SE |
| `BND-HILLS` | Sakura hills | 6–10 | Terrain | S |
| `BND-BAMBOO` | Bamboo forest on a slope | 12–31 | Existing assets + slope | W |
| `BND-HEDGE-TERRACE` | Two-step hedge terrace | 5–6 total | Blender (`VEG-HEDGE-KARIKOMI`) | NW, SW |
| `BND-TSUIJI` | Tile-capped earth wall | 8 m modules × 5 high | Blender + Tripo cap | NW (town edge) |

Boundaries alternate between 88 and 100 m radius so the edge never reads as a ring. The invisible safety wall (r 118) stays the last line.

### 3.11 Background (FAR)

All retained as they are: `FAR-GROUND`, `FAR-MOUNTAINS`, `FAR-HILLS`, `FAR-VILLAGE` (incl. pagoda), `FAR-FOREST`, `FAR-SAKURA`.

### 3.12 Design briefs (hero and Ref assets; all Proposed)

Each brief is the starting point for a design sheet. Reference images from the team override these descriptions where they differ.

- **`ARC-KEEP` Palace keep.** Three stacked tiers, each about 20 % narrower than the one below, standing on the north half of the palace base (not centred, so the compound does not read as a pyramid). Wide, low proportions; each tier has a deep flared eave, one karahafu gable on the south face and chidori gables on the sides. Plump golden shachihoko on the ridge. Walkable collider bands follow the 16 m and 21 m eaves (≥ 4 m deep, ≤ 28°, rounded edge lip); the upper tier and ridge are not walkable. Variant: none.
- **`ARC-YAGURA` Corner turret.** Two storeys on the palace base corners, square plan, one big hip roof with a soft sori curve that runs down toward the plate court as a ramp (≤ 25°). White walls with a dark lower band and small arrow windows. Mirrored pair (SW, SE).
- **`ARC-GATE-KARA` Karahafu gate.** A massive gate in the south face of the base: 10 m opening, cusped karahafu roof whose front lip is shaped as a smooth launch ramp toward the plate court. Vermilion beams, brass end caps, dark tile.
- **`ARC-TORII-L` Grand torii.** Myōjin profile with upward-curving black kasagi, vermilion pillars Ø 1.4 m slightly tapered, black base caps, small plaque. Chunky, toy-like proportions. Only the pillars collide. `ARC-TORII-M` is the same mesh at 8 m with Ø 0.9 pillars. Rev 2 variants (`-S`, `-SHINMEI`, `-WATER`, `-SKY`) are in 3.1.
- **`ARC-HONDEN` Summit shrine hall.** Nagare-zukuri roof with a long front sweep over a veranda; raised floor on posts; vermilion frame, white panels, gold ridge ornaments. A walkable low roof edge at 3 m above the summit floor.
- **`ARC-STAGE` Kakezukuri stage.** A broad timber platform cantilevered off the cliff toward the palace, carried by a dense grid of thick posts with cross beams (the Kiyomizu idea at Temari scale). Front edge open (the launch toward the sky route); side railings 1.2 m. Hanging lanterns under the eaves of a small roofed hall at the back.
- **`ARC-MACHIYA` Town house.** Narrow-front town house: lattice ground floor, low mushiko upper storey with plaster windows, deep sori roof with a rounded ridge. Variant A: plain lattice; variant B: shop front with noren and a small roof sign. Roof is the playable surface.
- **`ARC-RYOKAN` Inn.** Three storeys with wooden balconies, each storey with its own curved eave (stepped roofs act as a climb), lanterns along the balconies. Town anchor and highest town roof (14 m).
- **`ARC-BENTENDO` Island shrine.** Small hexagonal or square vermilion hall on a rounded stone base in the lake; reached by `ARC-TAIKOBASHI`. Marks a special-ingredient spot.
- **`TER-CLIFF` Cliff family.** Warm ochre rock in thick horizontal strata with rounded edges, slightly overhanging tops and moss cushions on every ledge. No separate boulders: each module reads as one formation. Variants A straight, B concave, C outer corner; heights 5 / 10 / 20 m.
- **`TER-FALLS` Falls shelf.** A horseshoe of `TER-CLIFF` strata with two lips: the upper lip at 18 m drops into a round pool at 8 m, the lower lip drops into the lake. Caves sit behind both curtains. Plants only on ledges.
- **`TRV-MOCHI-KAGAMI` Giant kagami mochi.** Two soft, glossy tiers (Ø 14 and Ø 10), a folded paper skirt (shihōbeni) on a low stand, and a daidai orange on top (`_NOCOL`). The top tier is a bounce or landing surface; the lower tier lip is a single-jump ledge from its plinth.
- **`TRV-HASHI` Giant chopsticks.** A pair of lacquered chopsticks laid as a bridge, with square profiles softened into a flat walk lane (rev 2: 2.5–3.5 m, one oversized stick or two touching sticks), gold bands every 6 m and tapered tips. Variants by length (18 / 30 / 40 m) and slope (0–17°). Only the walked stick has a collider; the second stick is visual or a separate lane.
- **`TRV-SKYISLE` Floating island.** A rounded moss-and-grass top with a rocky underside that tapers to a point, hanging roots and a few vines. Lantern variant: stone lantern cluster on top; Bonsai variant: one `VEG-PINE-BONSAI`. Top surface collider, underside hull.
- **`VEG-PINE-BONSAI` Bonsai pine.** A giant black pine with layered cloud-pruned foliage pads and a twisting trunk, sized for an island top.
- **`DEC-TORO-L` Stone lantern.** Kasuga-style stone lantern at Temari scale, rounded and slightly squat, with a warm glow window (light by the teammate). Wayfinding at route forks only.

### 3.13 Revision 2 asset families (all Proposed)

Columns are as in section 3. Every family below needs a design sheet and its own approval before production. Colour and material intent is a request to the teammate; final materials, VFX and audio are theirs.

#### `TRV-SKY-CERAMIC` **Ref**: floating ceramic bowl gardens

- **Purpose:** distinct sky silhouettes (not rocks), concave landings that catch the ball, and small gardens with special-ingredient spots. A sunken ground variant is the Momentum Hills skate bowl.
- **Design brief:** hand-thrown Japanese ceramics at giant scale:
  - uneven rims, visible throwing rings, glaze drips over the foot;
  - each bowl holds a moss garden: small stones, bonsai and a lantern.
  - The underside is unglazed clay with a foot ring, sitting on a small cloud of rock and roots so it reads as floating, not falling.

| Variant | Form | Dimensions | Interior | Collider | Placement × qty |
|---|---|---|---|---|---|
| `-A` Chawan | Tea bowl | Ø 12 outer, inner floor Ø 7, depth 2.5 | Moss garden, bonsai | Smooth concave inner surface (≤ 25° near the rim so the ball rolls out), rounded rim lip; underside hull | SK S3 × 1 |
| `-B` Donburi | Deep bowl, outer band | Ø 14, depth 3.5 | Sakura sapling, stepping stones | Same; one rim notch 4 m wide at floor level as the exit | SK × 0–1 (7th platform, optional) |
| `-C` Sakazuki | Shallow sake cup | Ø 10, depth 0.8 | Raked sand | Near-flat landing; rim ≤ 0.3 | SK or LK × 0–1 (optional) |
| `-G` Ground chawan | Sunken skate bowl | Ø 18, depth 4, rim flush with the hill on the uphill side | Bare glaze (matcha green inside) | Smooth bowl; entry and exit lips flush with terrain | MH × 1 |

- **Method:** Blender. Lathe body, collider from a simplified profile. Garden dressing from Tripo, `_NOCOL`.
- **Quantity:** 2–4 (A and G required; B and C optional).

#### `TRV-SEIRO` **Ref**: giant stackable bamboo steamer platforms

- **Purpose:**
  - modular round platforms that stack into stepped towers (Mochi Garden identity: steamers cook mochi rice);
  - the future steam lift carrier (reserved, section 8).
- **Design brief:**
  - woven bamboo walls with dark binding bands, a slatted floor showing through the lid gap and a flat woven lid;
  - stacks offset like a casual pile;
  - a light steam wisp from the lid gap (teammate VFX, decorative only).

| Variant | Dimensions | Use | Collider |
|---|---|---|---|
| Tier S / M / L | Ø 6 / 8 / 10, tier height 1.4 (≤ 1.6 jump ledge) | Single steps | Hull per tier; flat lid top |
| Stepped stack 2–4 | Smaller tiers on top, offset ≥ 2.5 m so each lid is a ledge | Climb to 4–5.6 m | Hull per tier |
| Tilted lid | Lid at ≤ 12° | Ramp | Smooth lid plane |

- **Method:** Blender (cylinders, weave by texture).
- **Placement:** MG × 2 stacks + 2 singles; TW food stall × 1 single.
- **Note:** Level01 has seiro baskets with `SteamVent`. These are new arena assets; Level01 meshes and SteamVent values are not touched.

#### `TRV-WAGASA` **Ref**: giant Japanese parasol platforms

- **Purpose:**
  - canopy platforms that build a rising stair in the sky (S5);
  - shade for the nodate tea court in the Mochi Garden.
- **Design brief:**
  - oiled-paper canopy with visible bamboo ribs and a coloured ring band (red with a white ring, as on nodate-gasa);
  - a lacquered shaft, a small crown cap;
  - the canopy is **stylised flatter than a real wagasa** so it can be walked on (section 9).

| Variant | Dimensions | Use | Collider |
|---|---|---|---|
| Open | Canopy Ø 8 / 10 / 12, slope ≤ 15°, crown cap Ø 2 | Landing platform | Smooth low-poly cone surface + 0.2 m rounded rim lip; shaft capsule Ø 1.0 |
| Tilted | Canopy tipped 10–15° | Slide-off launch | Same |
| Stair cluster | 3 opens at 14 / 16.5 / 19, gaps 7–8 | S5 | Same |
| Closed | Furled, 1.2 wide × 8–10 tall | Pillar / decoration at the tea court | Capsule |

- **Ribs and paper detail:** `_NOCOL`.
- **Method:** Blender (simple geometry; ribs by mesh, print by texture).
- **Quantity:** 6. SK × 3, MG × 2 (open, ground level, decorative shade, `_NOCOL` canopy above 5 m), MG × 1 closed.

#### `VEG-POISON` **Ref**: distinctive poisonous plant family

- **Purpose:** a visual language for "danger" that players learn, used **only** in the poison marsh so it never becomes background. Poison effects are reserved (section 8).
- **Design brief:**
  - cute but clearly wrong: curling, glossy, over-saturated;
  - a colour pair kept exclusive to this family (proposal: deep plum with acid-lime tips, final colour by the teammate);
  - silhouettes are readable at 30 m.
  - Based on real Japanese toxic plants, stylised.

| Variant | Inspiration | Dimensions | Notes |
|---|---|---|---|
| `-HIGANBANA` | Red spider lily | Clusters 2–4 wide × 1.5 h | Spidery curled petals; the iconic marsh edge plant |
| `-TORIKABUTO` | Aconite (monkshood) | Spikes 3–5 h | Hooded flower spires; marsh centre landmarks |
| `-DOKUKINOKO` | Toxic mushrooms | 1–3 h | Bulbous caps with spots; soft "breathing" shape for future VFX |
| `-DOKUZERI` | Water hemlock reeds | Patches 3–6 wide × 1.2 h | Grows in the marsh water; frames the reserved trigger areas |

- **Method:** Blender foliage cards (as the sakura cards), Tripo for the mushrooms and spires.
- **Collider:** all `_NOCOL`. Future trigger volumes are reserved, not built.
- **Quantity:** marsh 12–20 clusters. Nowhere else until poison is approved.

#### `TRV-GETA` **Ref**: giant wooden sandal stepping platforms

- **Purpose:** a stepping line across open meadow (from the Town edge toward the Mochi Garden). It is a playful path that does not cut the rolling space.
- **Design brief:**
  - paulownia wood with worn grain;
  - two square teeth (ha), a dark velvet hanao strap knotted at the toe;
  - pairs set slightly askew as if just stepped out of.

| Variant | Dimensions | Top | Collider |
|---|---|---|---|
| Standard (pair) | Sole 7 × 3.0 × 0.6 on teeth → top 1.6 | Single jump | Box hull **filling the space under the sole**, so the ball can never wedge between the teeth |
| Wide | Sole 7 × 4.0 | 1.6 | Same |
| Tengu (ippon-ba) | One tall tooth, top 3.0, sole 6 × 3 | Double jump | Same, plus a tooth box |
| Tilted | One end resting on the ground | Ramp ≤ 12° | Smooth sole plane |

- **Hanao strap:** `_NOCOL`, kept at the toe outside the walk lane.
- **Method:** Blender.
- **Quantity:** 8 standard (4 pairs) + 2 wide + 1 tengu.
- **Note:** Level01's `GP_Geta` was removed by the user. This is a new arena asset with no link to it.

#### `DEC-MANEKINEKO` **Ref**: handcrafted ceramic lucky cat landmark

- **Purpose:** Town hero landmark and wayfinding (the shop street). Optional climb via the koban coin ledge (proposed).
- **Design brief:**
  - a seated beckoning cat at 10–12 m with its **left paw raised** (beckons customers: fits a street of shops);
  - holds a koban coin; red collar with a bell; hand-painted features with slight asymmetry and a crackle glaze;
  - cute, round, chunky.

| Item | Value |
|---|---|
| Size | 7 × 6 base × 11 h |
| Collider | Simplified body hull. Koban ledge flat at 3 m (proposed climb). Raised paw `_NOCOL` or hull, decided at design sheet |
| Method | Tripo shell + Blender `_COL` |
| Placement | TW × 1 at the west end of the street, facing the palace. Must stay outside the spawn → keep sightline |
| Variant | None. Small shop cats only if separately requested |

#### `TRV-WAGASHI` **Ref**: Japanese confectionery traversal platforms

- **Purpose:** gives the Mochi Garden its culinary identity; a playful course of steps, rollers and ramps.
- **Bounce:** static by default. Any bounce uses the existing `Mochi_Arena` behaviour and needs gameplay approval.
- **Design brief:** soft, glossy or powdered surfaces with seasonal colours (sakura pink, matcha, azuki, white), and generous rounded edges.

| Variant | Form | Dimensions | Use | Collider |
|---|---|---|---|---|
| `-DANGO` | Hanami dango (pink / white / green) on a skewer, lying down, tops flattened | 12 long, balls Ø 3, flat tops 1.8 | Bumpy roller lane | Hull per ball + flat tops |
| `-YOKAN` | Translucent azuki or matcha jelly blocks | 4 × 4 × 1.5 steps | Stairs | Boxes, bevelled |
| `-DORAYAKI` | Pancake stacks | Ø 5, 0.8 per layer | Steps | Hull per layer |
| `-NERIKIRI` | Sakura-blossom-shaped sweet | Ø 5 × 1.2 | Landing pad (bounce candidate) | Hull |
| `-SAKURAMOCHI` | Pink mochi in a salted leaf | 6 × 4 × 2; leaf edge as a ramp | Ramp + step | Hull + leaf ramp plane |

- **Method:** Blender. Tripo only for surface sculpting if needed.
- **Quantity:** 10–14 in MG.

#### `TRV-LACQUER-TRAY` **Ref**: giant lacquered serving tray platforms

- **Purpose:**
  - flat, generous plazas and decks (tea court, kagami base);
  - a normal-width alternative bridge;
  - one floating sky platform (S4).
- **Design brief:**
  - red and black urushi lacquer, gold maki-e sakura motifs at the corners;
  - a soft rolled rim; silk tassels (`_NOCOL`) on the floating variant.

| Variant | Form | Dimensions | Collider |
|---|---|---|---|
| `-OSHIKI` | Square tray, low rim | 10 × 10, rim 0.3 rounded | Flat deck + rim lip (rollable at speed) |
| `-BON` | Round tray | Ø 12, rim 0.3 | Same |
| `-KAKEBAN` | Legged tray | 8 × 8, deck at 2.5–4, chunky legs 1.2 | Deck + leg boxes; ramp or mochi access |
| `-NAGABON` | Long tray as a bridge | 20 × **5** (normal bridge), rails 1.2 with ends open | Deck + rails |
| `-FLOAT` | Sky tray | 12 × 12 at 10.5–11 | Deck + underside hull |

- **Method:** Blender.
- **Quantity:** MG × 2 (oshiki + bon) + 1 kakeban; MG → PL normal bridge × 1 nagabon (optional, beside the challenging chopstick bridge); SK × 1 float.

#### `HAZ-WASABI-L` **Ref**: larger Wasabi (arena only)

- **Purpose:** more presence and threat at the new world scale. They stay cute.
- **Current size:** the Kitchen model is ≈ 1.49 × 1.28 m, SphereCollider r 0.62 (Level01 record), nav agent height 1.3 in all three arena settings. Check the arena prefab's scale before resizing.
- **Design brief:**
  - a bigger, chunkier grated-root body with leaf crown, heavy brows and a pouting mouth;
  - variant cues: Guard = broad and stocky, Hunter = taller with a forward lean, Wanderer = rounder and sleepy;
  - the look stays the teammate's (`WasabiVisualProfile`). Size, collider and navigation are the user's (gameplay).

| Variant | Proposed height | Body width | Collider (proposal) |
|---|---|---|---|
| Wanderer | 2.2 | 1.9 | Sphere r ≈ 0.95 |
| Hunter | 2.6 | 2.0 | Sphere r ≈ 1.0 |
| Guard | 3.0 | 2.6 | Sphere r ≈ 1.25 |

- **Placement:** existing `ChallengeWasabiSpawn` points (8). Never on challenging bridges (section 9).
- Level01's `Hazard_Wasabi_Kitchen` and Level02 are not changed.

#### `HAZ-CREATURE-*` **Ref**: Bamboo Forest creatures (visual concepts only)

- **Purpose:** gives the Bamboo Forest its own life and identity. Every behaviour is reserved (section 8).
- **Originality:** designs must be original and must not resemble existing franchise characters. They draw only on general Japanese folklore and nature.

| ID | Concept | Size | Notes |
|---|---|---|---|
| `HAZ-CREATURE-TAKENOKO` | Bamboo-shoot sprites with leaf hoods | 1.0–1.5 | Could pop up from the ground (behaviour reserved) |
| `HAZ-CREATURE-TANUKI` | Round tanuki carrying a paper lantern | 2.0 | Guide or trickster (behaviour reserved) |
| `HAZ-CREATURE-SUZUME` | Fat sparrow flocks | 0.5 each | Ambient; scatter when the ball passes (reserved) |
| `HAZ-CREATURE-CHOCHIN` | Paper-lantern spirit (chōchin-obake folklore), stylised friendly | 1.5 | Hangs from bamboo culms (reserved) |

- **Method:** Tripo, plus animation later (Phase 8-style work, not scheduled).
- **Collider:** none until behaviours are approved.
- **Placement:** BF (−82, 10), 30 × 40.

#### Matcha Hills supporting assets (Momentum Hills, rev 2)

| ID | Asset | Purpose | Dimensions | Method | Collider | Placement |
|---|---|---|---|---|---|---|
| `VEG-CHABATAKE` | Tea-field rows | MH identity; rows along contours read as speed lines | Rows 1.2 wide × 0.8 h, lengths 10–40 | Blender | Low hull on the **outside edge of lanes only**, never across a run line | MH |
| `TRV-BERM` | Banked berm turn | Flow turns between rollers and the bowl | 8 wide, bank ≤ 25° | Terrain | Terrain | MH × 2–3 |
| `DEC-CHASEN` (candidate) | Giant bamboo tea whisk | Crest landmark | Ø 5 × 9 | Tripo | `_COL` capsule | MH crest × 1, only if requested |

## 4. Asset families and variants

| Family | Members | Shared language |
|---|---|---|
| Torii | `ARC-TORII-L`, `-M`, `-S` (Myōjin); `-SHINMEI`; `-WATER` (Ryōbu); `-SKY` | Myōjin vermilion + black for the palace and shrine routes; plain cedar for natural zones; ryōbu for water; gold-capped for the sky. Variants differ by meaning, not only by scale |
| Palace | `ARC-KEEP`, `ARC-YAGURA`, `ARC-WATARI`, `ARC-GATE-KARA`, `MOD-ISHI-*` | White plaster, dark timber, grey-blue tile, stone base |
| Shrine | `ARC-HONDEN`, `ARC-BENTENDO`, `ARC-STAGE`, `DEC-SHIMENAWA` | Vermilion frame, gold trims, honey wood |
| Town | `ARC-MACHIYA` A/B, `ARC-RYOKAN`, `ARC-YAGURA-FIRE`, `ARC-ROOFBRIDGE`, `MOD-ROOF-SORI` | Lattice fronts, sori roofs, paper lanterns |
| Mochi | `TRV-MOCHI-S/M/KAGAMI`, `TRV-PLINTH` | White / sakura / yomogi; rev 2: organic squash, dimples, powder at the base, flour puff VFX on bounce |
| Wagashi tea garden (rev 2) | `TRV-WAGASHI` (5 variants), `TRV-SEIRO`, `TRV-LACQUER-TRAY`, `TRV-WAGASA`, `TRV-GETA` | Food and tea-ceremony objects at giant scale: lacquer, bamboo weave, oiled paper, paulownia wood, glossy sweets |
| Chopstick | `TRV-HASHI` (3 lengths), `TRV-HASHIOKI` | Lacquer + gold bands |
| Rock | `TER-CLIFF` A/B/C, `TER-SHELF`, `TER-ROCKGROUP`, `TRV-STEPSTONE-*` | Warm ochre strata, rounded, moss caps |
| Sky | `TRV-SKYISLE` (Lantern, Bonsai, Cloud), `TRV-SKY-CERAMIC` A/B/C, `TRV-LACQUER-TRAY-FLOAT`, `TRV-WAGASA` stair, `VEG-PINE-BONSAI`, `DEC-LANTERN-FLOAT`, `ARC-TORII-SKY` | Rev 2: mixed silhouettes (rock, ceramic, lacquer, paper) tied together by moss, roots and lantern strings |
| Ceramic (rev 2) | `TRV-SKY-CERAMIC` A/B/C/G, `DEC-MANEKINEKO`, `TRV-HASHIOKI` | Hand-thrown, uneven rims, drip glazes, crackle, hand-painted motifs |
| Poison (rev 2) | `VEG-POISON` (4 variants) | Exclusive plum + acid-lime colour pair, curling glossy forms; marsh only |
| Creatures (rev 2) | `HAZ-WASABI-L` (3 variants), `HAZ-CREATURE-*` (4) | Big, round, cute-but-threatening; original designs |
| Matcha Hills (rev 2) | `VEG-CHABATAKE`, `TRV-BERM`, `TRV-SKY-CERAMIC-G`, `DEC-CHASEN` (candidate) | Tea-field green rows, matcha glaze |
| Water | `WAT-*`, `TRV-LOTUS`, `ARC-TAIKOBASHI` | Sakura-pink water, lotus |

## 5. Zone placement summary

| Zone | Hero | Supporting assets |
|---|---|---|
| SP | `ARC-TORII-L` × 4 avenue | `TRV-STEPSTONE-GARDEN`, `DEC-TORO-L`, `VEG-SAKURA-L`, `ARC-TORII-S` senbon tunnel toward MT (rev 2) |
| PL | `ARC-KEEP` | `ARC-YAGURA` × 2, `ARC-WATARI`, `ARC-GATE-KARA`, `MOD-ISHI-*`, `TRV-RAMP-GRAND`, `TRV-MOCHI-S` × 2, `GPL-PLATE` |
| MT | `ARC-HONDEN` + `ARC-STAGE` | `TER-MASSIF-MT`, `TER-CLIFF`, `TER-SHELF`, `ARC-TORII-L/M/S`, `TRV-MOCHI-S` × 7, `DEC-TORO-L` |
| SK | `TRV-SKYISLE-CLOUD` (S6) + `ARC-TORII-SKY` | Rev 2 chain of 6: `TRV-SKYISLE` S1/S2, `TRV-SKY-CERAMIC-A` S3, `TRV-LACQUER-TRAY-FLOAT` S4, `TRV-WAGASA` × 3 S5; `VEG-PINE-BONSAI`, `DEC-LANTERN-FLOAT` strings, `TRV-HASHI` 40 m. Optional 7th: `TRV-SKY-CERAMIC-B` |
| MH | existing halfpipe + rev 2 `TRV-SKY-CERAMIC-G` chawan bowl | `TRV-KICKER`, landing of the Sky Chopstick Bridge, `VEG-CHABATAKE`, `TRV-BERM` × 2–3, `DEC-CHASEN` (candidate). Flow-zone rule (1.6) |
| LK | `TER-FALLS` + `ARC-BENTENDO` | `TER-CAVE` × 2, `ARC-TAIKOBASHI`, `TRV-LOTUS`, `ARC-AZUMAYA`, `WAT-*`, `ARC-TORII-WATER` (rev 2). Cleansing reserved (section 8) |
| RV | — | `ARC-BRIDGE-ARCH` (normal), `ARC-BRIDGE-LOG` and `TRV-HASHI` 18 m (challenging, rev 2 widths), `TRV-STEPSTONE-*` |
| TW | `ARC-RYOKAN` + rev 2 `DEC-MANEKINEKO` (street landmark) | `ARC-MACHIYA` × 4, `ARC-YAGURA-FIRE`, `ARC-ROOFBRIDGE`, `DEC-LANTERN-STREET`, `BND-TSUIJI`, `TRV-SEIRO` × 1 (stall), `TRV-GETA` path toward MG |
| MG "Wagashi Tea Garden" (rev 2) | `TRV-MOCHI-KAGAMI` | `TRV-MOCHI-M`, `TRV-PLINTH`, `ARC-AZUMAYA` (tea house), `TRV-HASHI` 30 m, `TRV-WAGASHI` × 10–14, `TRV-SEIRO` × 2 stacks + 2, `TRV-LACQUER-TRAY` (oshiki, bon, kakeban, optional nagabon), `TRV-WAGASA` × 3 (nodate court) |
| ZG | `TER-ROCKGROUP` (Hōrai) | `TRV-MOCHI-S` × 2, `ARC-TORII-SHINMEI` × 1 (rev 2) |
| BF | `VEG-BAMBOO-GROVE` | `TER-BAMBOO-SLOPE`, `ARC-TORII-SHINMEI` × 1, `HAZ-CREATURE-*` (visual concepts; behaviours reserved) |
| Marsh (reserved) | `VEG-POISON-TORIKABUTO` spires | `VEG-POISON` × 12–20 clusters; poison reserved (section 8) |
| BD | — | `BND-*` families |

## 6. Approval and reference workflow

1. The team reviews this catalogue: zone list, families, IDs and fates.
2. For each **Ref** asset the team supplies reference images. Claude prepares a one-page design sheet (silhouette, dimensions, collider proxy, material slots) for approval.
3. Only `Design approved` assets go into production (Blender or Tripo).
4. Placement is approved per zone in the v05 file, with a backup before each step.
5. No export to Unity until the zone is approved; then the normal sync (Check → Apply Blender Edits).

**Ref requested (16):** `ARC-KEEP`, `ARC-YAGURA`, `ARC-GATE-KARA`, `ARC-TORII-L`, `ARC-HONDEN`, `ARC-STAGE`, `ARC-MACHIYA`, `ARC-RYOKAN`, `ARC-BENTENDO`, `TER-CLIFF`, `TER-FALLS`, `TRV-MOCHI-KAGAMI`, `TRV-HASHI`, `TRV-SKYISLE`, `VEG-PINE-BONSAI`, `DEC-TORO-L`. The team may add or drop any.

**Rev 2, primary visual reference:** the V5 concept image (1.5) covers mood, density and colour for every zone. It counts as a reference only for the assets it actually shows: palace, torii, stage, town, kagami mochi, sky islands, chopsticks, falls, lotus, taikobashi and zen garden.

**Rev 2, Ref requested (13 more, 29 in total):** `TRV-SKY-CERAMIC`, `TRV-SEIRO`, `TRV-WAGASA`, `VEG-POISON`, `TRV-GETA`, `DEC-MANEKINEKO`, `TRV-WAGASHI`, `TRV-LACQUER-TRAY`, `ARC-TORII-SHINMEI`, `ARC-TORII-WATER`, `HAZ-WASABI-L`, `HAZ-CREATURE-*` (one sheet for the set), `TRV-LOTUS` (the image shows it; a close-up is still needed for the pad shape and stem). None of the eight new families appears in the concept image.

## 7. Open decisions

- Enlarging the plate (Ø 9 m) and the mochi (`Mochi_Arena` scale) is a gameplay change in Unity; approve separately.
- Checkpoints: the larger vertical world may need respawn points closer than spawn. This is gameplay; decide later.
- Keep top: the 34 m ridge is above the 24 m walkable limit; only the 16 m and 21 m roof bands are walkable.
- **Rev 2:**
  - Store the V5 concept image in the repo (for example `Docs/LevelDesign/`) so the reference survives? It is not stored now.
  - Image or plan: keep the approved zone positions, or move any zone toward the image's arrangement?
  - Sky: 6 platforms or 7 (optional `TRV-SKY-CERAMIC-B`)? Does S4 stay on the main line or become a branch?
  - Chopstick bridges: one oversized stick or two touching sticks? Is a normal-width `TRV-LACQUER-TRAY-NAGABON` wanted beside the MG → PL chopstick bridge?
  - Final bridge widths after traversal tests (normal 4–6, challenging 2.5–3.5).
  - Wasabi sizes per variant (2.2 / 2.6 / 3.0 proposed), and whether the arena uses a new prefab variant.
  - Bamboo Forest: which creature concepts to develop (2 or 4), and whether BF grows.
  - Maneki-neko: climbable koban ledge, yes or no.
  - Candidates without IDs or approval: `DEC-CHASEN` (tea whisk), mochitsuki usu and kine.
  - Poison marsh: shrink or shift for the halfpipe buffer (9.2).

## 8. Reserved gameplay features (rev 2; each needs a separate approval)

Nothing below is built, placed or scripted. The catalogue reserves only space, carrier assets and names. Each item is a gameplay change in Unity, owned by the user, with a Level01 regression after any shared-component hook.

| Feature | Carrier asset / place | Existing code to build on | Notes |
|---|---|---|---|
| **Steam lifts** | `TRV-SEIRO` stacks (MG, TW) | Level01 `SteamVent` (lift, maxRise, drag, centring) | Arena would need its own settings asset; Level01 `PropSettings` and `STEAM_Vent_*` values stay untouched. Air jump and air dash are disabled inside steam today; decide whether that stays |
| **Poison** | `VEG-POISON` marsh (60, −25) | Tutorial key `poison` is reserved (`TutorialHintZone`, `TutorialDirector.Notify`) | Effect type undecided (e.g. timed debuff via `GameplayEffectDefinition`) |
| **Cleansing** | `WAT-LAKE` reserved trigger zone; Sakura River | `TemariRiverStain` (river tint); tutorial key `cleanse` | Interaction with river staining undecided |
| **Creature behaviours** | `HAZ-CREATURE-*` in BF | — | Pop-up, guide, scatter and lantern behaviours are all ideas only |
| **Larger Wasabi** | `HAZ-WASABI-L` | `WasabiSettings_Arena_*`, `WasabiVariant`, visual profiles (teammate) | Collider, nav agent height and radius, knockback balance; arena prefab variant only |
| **Bounce on new shapes** | `TRV-WAGASHI-NERIKIRI`, mochi visual swap | `Mochi_Arena` / `MochiBounce` | Default static; bounce only with approval |
| **Flour puff on static mochi** | Garden spiral `TRV-MOCHI-M` | `MochiBounce.Bounced` → `ChallengeFeedback` covers bouncing mochi only | Static mochi need a small landing hook |

## 9. Conflicts, spatial constraints and unverified calculations (rev 2)

### 9.1 Conflicts

1. **Bridge widths against the existing plan.** The approved plan has the River Chopstick Bridge at 1.2 m, the Sky Chopstick Bridge at 1.4 m and the log bridge at 1.6 m. Rev 2 makes challenging bridges 2.5–3.5 m, so all three become easier, and the chopsticks become visibly chunky (≈ 10:1 length to width, against ≈ 30:1 for real chopsticks and roughly the thin look in the image).
   - Options: one oversized stick, or two touching sticks forming one lane. **Decision needed.**
   - The spinning `Hazard_ChopstickPair` on the river bridge must still sweep the wider lane (Unity check later).
2. **The 1.2 m beam minimum (1.1)** stays for non-bridge beams only. Bridges follow the new widths. Recorded as a note; the approved limit itself was not changed.
3. **Larger Wasabi against challenging bridges.** A 2.6–3.0 m wide Guard fills a 2.5–3.5 m lane. Wasabi must not patrol or chase onto challenging bridges.
   - The nav agent height is 1.3 in all three arena settings. The agent radius is set in the navigator code and must be checked before resizing.
4. **Small-step assets against the "landings ≥ 8 m deep" limit.** Seiro tiers (Ø 6–10, offset ledges ≈ 2.5 m), geta tops (7 × 3), yokan and dorayaki steps are smaller than the jump-landing rule.
   - Mitigation: place them only as climb steps ≤ 1.6 m above meadow, where a miss costs nothing. They are never gap landings.
5. **Wagasa canopy slope.** A real wagasa is steeper than the 28° walkable limit; the design stylises it to ≤ 15°. The flat landing zone on a Ø 8 canopy is about Ø 8 only if the whole canopy is walkable.
   - Ø 8 meets the 8 m landing limit exactly. Prefer Ø 10–12 on the S5 stair.
6. **Concept image against the plan.** The image's zone arrangement differs (1.5). The approved plan prevails; the team decides whether to move any zone.
7. **Mochi Garden crowding.** The kagami, spiral, 3 free mochi, pavilion, 10–14 wagashi, 4 seiro, 3 trays and 3 wagasa share the MG footprint.
   - Budget: keep ≥ 50 % of MG open for rolling; cut wagashi to about 8 first if needed.

### 9.2 Spatial constraints

- **Sky chain length.** Stage → S1 → S2 → S3 → S4 → gallery is 5 gaps × 8–9 m plus 4 platforms × 10–12 m: about **75–90 m of path**, more than the old 2-island line (≈ 50 m).
  - It must curve around the keep's north side over open lawn (recovery), not run straight.
  - Fallback: move S4 to a side branch.
- **Poison marsh against Momentum Hills.** The reserved marsh (x 47.5–72.5, z −35…−15) starts about 2 m south of the halfpipe end (x ≈ 54, z −13) and about 5 m north of the lake rim (z ≈ −40).
  - Keep an ≥ 8 m buffer from the halfpipe exit and the run-out line. Shrink the marsh to z ≤ −21, or shift it east.
  - The marsh is never on a required route.
- **Bamboo Forest size.** 30 × 40 m at the boundary must hold the grove, slope, a shinmei torii and up to 4 creature types. Consider 2 creature types, or growing BF inward (not past the 88–100 m boundary band).
- **Matcha Hills.** The chawan bowl (Ø 18) and berms must not overlap the kept halfpipe, Lookout Ridge or Rolling Waves. Tea rows never cross a run line.
- **Town.** The 11 m maneki-neko stands at the street's west end, inside the 14 m street width. It must stay out of the spawn → keep sightline.
- **Geta path (TW → MG).** It crosses the western meadow. Check it against the river line and the bridge approaches before placement.
- **Unchanged limits:**
  - walkable ≤ 24 m (S6 at 20 + 4.6 m reach = 24.6, under the 32 m safety wall);
  - boundaries ≥ 5 m above play;
  - no bouncy asset within 15 m of a boundary;
  - open ground about 55–60 %.

### 9.3 Unverified traversal calculations (all need Unity tests)

- Double jump, double jump + air dash and boosted distances in 1.1 are calculated, not measured.
- Sky main line: 8–9 m gaps with ≤ 1.5 m drops (requires double jump).
- Wagasa stair: rising gaps (+2.5 m over 7–8 m), and landing on a ≤ 15° canopy without sliding off.
- Tilted wagasa and tilted seiro lids used as launches.
- Bridge widths 2.5–3.5 m at 9 m/s and 13 m/s boost, including smooth-steering arcs and the 40 m / 17° Sky Chopstick.
- Exits from the chawan bowls (A and G) and the sake cup.
- Tengu geta top 3.0 m (the double jump design limit exactly).
- Any bounce height on wagashi or new mochi shapes.
- Larger Wasabi contact and knockback at the new collider sizes.

## Appendix A. Full object inventory (v05 = v04, read 2026-12-17)

Every root object per Blender collection, grouped by asset type; numbers in brackets are the object suffixes. Child parts (for example roof, walls, `_COL` sub-meshes) belong to their root. Collider proxies in `SE417_Colliders` mirror gameplay objects and shrubs.

| Collection | Roots | Objects |
|---|---|---|
| `SE417_Terrain` | 1 | `Arena_Terrain` ×1 |
| `Greybox_Bridges` | 3 | `Arena_Bridge` ×3 (01–02, 05) |
| `Greybox_River` | 2 | `Arena_RiverPetals` ×1; `Arena_River_Surface` ×1 |
| `Greybox_Dressing` | 48 | `BambooGrove` ×2 (30–31); `Deck` ×2 (18–19); `MochiPost` ×4 (06–09); `Pavilion` ×2 (16–17); `Rock` ×7 (41–47); `SakuraFar` ×5 (25–29); `SakuraWeeping` ×5 (20–24); `SteppingStone` ×4 (38–41); `StoneLantern` ×8 (10–11, 32–37); `SummitShrine` ×1; `Torii` ×8 (02–05, 12–15) |
| `Perimeter_Ground` | 1 | `Ground` ×1 |
| `Perimeter_Mountains` | 3 | `Perimeter_Mountains` ×3 (01–03) |
| `Perimeter_Hills` | 8 | `Hill` ×8 (01–08) |
| `Perimeter_Villages` | 3 | `Village` ×3 (01–03) |
| `Perimeter_Forests` | 3 | `Perimeter_ForestGreen` ×1; `Perimeter_ForestPink` ×1; `Perimeter_ForestTrunks` ×1 |
| `Perimeter_SakuraBelt` | 24 | `SakuraFar` ×24 (01–24) |
| `Perimeter_Boundary` | 144 | `Bamboo` ×27 (07, 11, 14–15, 17, 22, 24, 27, 33, 36, 38, 40–41, 44, 47, 51, 64, 68, 71, 84–85, 94, 104, 110, 112, 114–115); `GardenWall` ×4 (01–04); `Rock` ×55 (05–06, 12, 18–21, 23, 25, 28, 30, 32, 34–35, 37, 42–43, 45, 48, 52, 55, 57, 59–60, 62–63, 69–70, 73, 80–81, 83, 86–88, 92–93, 96–97, 99, 101, 103, 105–106, 111, 122, 124, 127, 129, 133, 135, 138, 140, 143–144); `Shrub` ×58 (08–10, 13, 16, 26, 29, 31, 39, 46, 49–50, 53–54, 56, 58, 61, 65–67, 72, 74–79, 82, 89–91, 95, 98, 100, 102, 107–109, 113, 116–121, 123, 125–126, 128, 130–132, 134, 136–137, 139, 141–142) |
| `SE417_New_BoundaryRocks` | 51 | `BND_Rocks` ×51 (01–51) |
| `SE417_New_SakuraCastle` | 12 | `MochiPad_Castle_EastRing` ×1; `MochiPad_Castle_Honmaru` ×1; `MochiPad_Castle_Ledge` ×1; `SakuraCastle_DashWave` ×1; `SakuraCastle_Honmaru_Ishigaki` ×1; `SakuraCastle_IshigakiWave` ×1; `SakuraCastle_Keep_Roofs` ×1; `SakuraCastle_Keep_Walls` ×1; `SakuraCastle_Ninomaru_Ishigaki` ×1; `SakuraCastle_Ramp_E` ×1; `SakuraCastle_Ramp_Inner` ×1; `SakuraCastle_Ramp_W` ×1 |
| `SE417_New_MountainShrine` | 42 | `MochiPad_Mtn_R1` ×1; `MochiPad_Mtn_R2` ×1; `MochiPad_Mtn_R3` ×1; `MochiPad_Mtn_Steps0` ×1; `MochiPad_Mtn_T2` ×1; `MochiPad_Mtn_T3` ×1; `MochiPad_Mtn_ToriiTerrace` ×1; `MountainShrine_BackCliff` ×5 (01–05); `MountainShrine_CliffFootShrub_NOCOL` ×12 (01–12); `MountainShrine_CliffLedgeShrub_NOCOL` ×7 (13–19); `MountainShrine_RoadRocks` ×11 (01–11) |
| `SE417_New_MochiGarden` | 17 | `MochiGarden_FreeMochi` ×3 (01–03); `MochiGarden_Kagami_Daidai_NOCOL` ×1; `MochiGarden_Kagami_Mochi` ×1; `MochiGarden_Kagami_Plinth` ×1; `MochiGarden_Mochi` ×6 (01–06); `MochiGarden_Plinth` ×5 (02–06) |
| `SE417_New_RooftopVillage` | 18 | `MochiPad_Village_Well` ×1; `RooftopVillage_BackLaneRamp` ×1; `RooftopVillage_FireTower` ×1; `RooftopVillage_FireTower_Roof` ×1; `RooftopVillage_In1_Roof` ×1; `RooftopVillage_In1_Walls` ×1; `RooftopVillage_In2_Roof` ×1; `RooftopVillage_In2_Walls` ×1; `RooftopVillage_In3_Roof` ×1; `RooftopVillage_In3_Walls` ×1; `RooftopVillage_Out1_Roof` ×1; `RooftopVillage_Out1_Walls` ×1; `RooftopVillage_Out2_Roof` ×1; `RooftopVillage_Out2_Walls` ×1; `RooftopVillage_Out3_Roof` ×1; `RooftopVillage_Out3_Walls` ×1; `RooftopVillage_RoofBridge` ×1; `RooftopVillage_Well` ×1 |
| `SE417_New_SakuraRiver` | 8 | `SakuraRiver_KameIshi` ×1; `SakuraRiver_KoiLeap_Rock_L` ×1; `SakuraRiver_KoiLeap_Rock_R` ×1; `SakuraRiver_SteppingStone` ×4 (01–04); `SakuraRiver_TsuruIshi` ×1 |
| `SE417_New_ZenGarden` | 11 | `MochiPad_Zen_Horai` ×1; `MochiPad_Zen_Ishi` ×1; `ZenGarden_Horai` ×3 (01–03); `ZenGarden_Horai_Peak` ×1; `ZenGarden_Ishi_Low` ×1; `ZenGarden_Ishi_Tall` ×1; `ZenGarden_Sanzon` ×3 (01–03) |
| `SE417_New_Waterfall` | 13 | `SakuraRiver_CaveLedge` ×1; `SakuraRiver_Cave_Back` ×1; `SakuraRiver_Cave_Roof` ×1; `SakuraRiver_Cave_WallL` ×1; `SakuraRiver_Cave_WallR` ×1; `SakuraRiver_FallShrub_NOCOL` ×5 (01–05); `SakuraRiver_WaterfallCliff` ×2 (01–02); `SakuraRiver_Waterfall_Curtain_NOCOL` ×1 |
| `Scene` | 2 | `Directional Light` ×1; `Main Camera` ×1 |
| `Player` | 2 | `SpawnPoint` ×1; `Temari` ×1 |
| `Gameplay` | 2 | `Arena_Gameplay` ×1; `ServingPlate` ×1 |
| `Ingredients` | 3 | `Pickup_Avocado` ×1; `Pickup_Nori` ×1; `Pickup_Shrimp` ×1 |
| `Boundary` | 1 | `Arena_SafetyWall` ×1 |
| `SE417_Colliders` | 69 | `Arena_SafetyWall_COL_COL` ×1; `HZ_Chop_StartEdge_Stick1_COL_COL` ×2 (HZ_Chop_StartEdge_Stick1_COL_COL, HZ_Chop_StartEdge_Stick1_COL_COL.001); `HZ_Chop_StartEdge_Stick2_COL_COL` ×2 (HZ_Chop_StartEdge_Stick2_COL_COL, HZ_Chop_StartEdge_Stick2_COL_COL.001); `Mochi_COL_COL` ×5 (Mochi_COL_COL, Mochi_COL_COL.001, Mochi_COL_COL.002, Mochi_COL_COL.003, Mochi_COL_COL.004); `PROP_ServingPlate_COL_COL` ×1; `Shrubs_COL_COL` ×58 (Shrubs_COL_COL, Shrubs_COL_COL.001, Shrubs_COL_COL.002, Shrubs_COL_COL.003, Shrubs_COL_COL.004, Shrubs_COL_COL.005, Shrubs_COL_COL.006, Shrubs_COL_COL.007, Shrubs_COL_COL.008, Shrubs_COL_COL.009, Shrubs_COL_COL.010, Shrubs_COL_COL.011, Shrubs_COL_COL.012, Shrubs_COL_COL.013, Shrubs_COL_COL.014, Shrubs_COL_COL.015, Shrubs_COL_COL.016, Shrubs_COL_COL.017, Shrubs_COL_COL.018, Shrubs_COL_COL.019, Shrubs_COL_COL.020, Shrubs_COL_COL.021, Shrubs_COL_COL.022, Shrubs_COL_COL.023, Shrubs_COL_COL.024, Shrubs_COL_COL.025, Shrubs_COL_COL.026, Shrubs_COL_COL.027, Shrubs_COL_COL.028, Shrubs_COL_COL.029, Shrubs_COL_COL.030, Shrubs_COL_COL.031, Shrubs_COL_COL.032, Shrubs_COL_COL.033, Shrubs_COL_COL.034, Shrubs_COL_COL.035, Shrubs_COL_COL.036, Shrubs_COL_COL.037, Shrubs_COL_COL.038, Shrubs_COL_COL.039, Shrubs_COL_COL.040, Shrubs_COL_COL.041, Shrubs_COL_COL.042, Shrubs_COL_COL.043, Shrubs_COL_COL.044, Shrubs_COL_COL.045, Shrubs_COL_COL.046, Shrubs_COL_COL.047, Shrubs_COL_COL.048, Shrubs_COL_COL.049, Shrubs_COL_COL.050, Shrubs_COL_COL.051, Shrubs_COL_COL.052, Shrubs_COL_COL.053, Shrubs_COL_COL.054, Shrubs_COL_COL.055, Shrubs_COL_COL.056, Shrubs_COL_COL.057) |
| `SE417_Layout_Plan`, `SE417_Themed_Plan` | 23 + 92 | Plan overlays (curves and text, never exported) |
