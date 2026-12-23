# Overnight report: 2026-12-23

Branch `se417/arena` at `82ef113`. All remediation changes are **uncommitted**. Nothing was pushed, merged or rebased. The only commit made was the approved topping isolation commit.

All tests ran in Unity 2022.3.49f1 through Unity MCP (Play Mode bots, simulated input via `TemariInput.Simulated`, simulated pointer events). **None of them was a manual keyboard or mouse test.**

## 1. Phase A: repository isolation (done)

- **Backup** of all 45 files, SHA-256 verified: `../Blender/backups/Unity_SE417_before_topping_isolation_<timestamp>/` (`files/`, `SHA256SUMS.txt`, `changes.patch`, `git_status.txt`, `HEAD.txt`).
- **Unused V16 files:** the 14 files (7 + `.meta`, 1.26 MB, unreferenced) were moved to `<that backup>/unused_V16_assets/`, hash-verified.
- **Topping prototype:** local branch `feature/se417-smart-toppings`, commit `6428c0a`.
  - Author: Enfal, existing identity; no git config changed.
  - Message: `feat(se417): add experimental smart topping prototype`, with no trailers.
  - 31 files. The branch has no upstream and was not touched afterwards.
- **se417/arena:** clean at `82ef113` after isolation. Unity reopened and compiled clean; the topping types are gone.
- **Exception:** this branch and commit are a one-time exception to the CLAUDE.md single-branch and manual-commit rules, approved by you.

## 2. Phase B: findings O4–O9

Backup: `../Blender/backups/Unity_before_review_phaseB_O4-O9_20261223_034008/` (11 files + HEAD and git status, SHA-256 verified).

| ID | Result | Reproduced before fixing | Evidence after fix |
|---|---|---|---|
| O4 shadows per quality level | fixed | Yes. Ultra → Medium lost the scene's 60 m / 2; disabling the component wrote 150/4 into Medium. | Scene keeps 60/2 on every level; leaving the scene restores each level's own values; all 6 slots match the originals. |
| O5 river detection | fixed (river) | Yes. 390 dry 1 m samples inside the river's bounds counted as river. | 1840/1840 river samples recognised. 12/12 clearly dry points that the old test called river are now dry. 11/12 river points set `InRiver`; the miss is under an object 2.5 m above the water. |
| O6 HUD canvas | fixed | Partly. The fader was never chosen, but the choice was nondeterministic: HUD vs GameMenus (pause/results canvas). | Menu launch puts the HUD on `HUD` (lowest order). Fader excluded. |
| O7 poison distance | fixed | Yes. Poisoned at 1.76 m; contact is 1.00 m. | 8/8 clusters poisoned at a 0.02–0.04 m gap (actual contact). Bending still uses the trigger. |
| O8 low-quality reflections | **confirmed, not changed** | Yes, at Medium: realtime probe has no texture and the default reflection is `UnityBlackCube`. | Report only (lighting and quality settings belong to the teammate or you). |
| O9 Wasabi last known position | fixed | Yes, at event level: searched toward (0,0,0) and moved 24 m. | Last known = hit position; Search → Wander, 2.2 m. |

New SO fields, both using their code defaults (the assets on disk are unchanged):
- `RiverStainSettings.waterGridCell` = 1 m
- `ArenaInteractivePropSettings.poisonContactPadding` = 0.05 m

Details are in `CODE_REVIEW_TRACKER.md`, "Overnight session 2026-12-23".

## 3. Phase C: World Map Play click

Backup: `../Blender/backups/Unity_before_review_phaseC_worldmap_20261223_040157/`.

- **Ruled out:**
  - Nothing covers the Play button (EventSystem raycast hits `Play` first).
  - The full-game build's scene list includes both chapters.
- **Cause found:** the map nodes had select-on-hover, and selecting a node switches the chapter card.
  - Simulated sequence: click Level01, pass the mouse over Level02, click Play. Result: **Level02 loaded**.
  - With fresh progress (as in a new build), Level02 is locked, so the same hover turns Play into "Locked" (not interactable). Clicks then do nothing.
- **Fix:** one line removed in `WorldMapView.BuildNode`, so nodes no longer select on hover. Clicking a node and keyboard navigation still select.
- **Verified with simulated pointer events:** hover keeps the card, keyboard selection changes it, and Play loaded Level01.
- **Not verified:** a real mouse in the Windows build. That needs computer-use access, which needs your approval. Please click through the map once in the new build.

## 4. Phase D: validation

**Compile and console.** Compile is clean after every change; the console shows 0 errors and 0 warnings at the end. The only warnings during the session were the MCP WebSocket reconnect messages and one asset timestamp notice while a file was being written.

**Regression bot (simulated input):**

| Check | Level01 | Level02 | Arena |
|---|---|---|---|
| Jump | 0.96 m | 0.96 m | 1.90 m |
| Double jump | none (correct) | none (correct) | 2.95 m (2nd press at 0.27 s), 3.45 m (at 0.46 s) |
| Dash peak speed | 13.2 m/s | 13.2 m/s | 25.0 m/s |
| Pause | timeScale 0, 0 m movement | same | same |
| Fall → respawn | hearts 5→4, 0.02 m from respawn point | 5→4, 0.50 m | 0.03 m (no heart lost: editor free roam has damage off, by design) |
| Mochi | 2.00 / 2.00 m above top | — | 2.11 / 2.11 / 2.11 / 3.62 m (earlier: 2.12 / 3.64) |

**Real menu flow, SE417_MainMenu, via pointer events on the real buttons:**
1. Difficulty → Hard: the label became "Difficulty: Hard".
2. Play: the arena was ready in 4.3 s (editor). It showed Hard, 200 s, 4 hearts, target 500, 12 wasabi, `fromMenu` true, return menu `SE417_MainMenu`.
3. HUD was on the `HUD` canvas. Pause worked.
4. Score set to the target, then rolled onto the plate: Won, "Challenge Cleared!".
5. Result screen: Main Menu took me back to `SE417_MainMenu` with timeScale 1 and an unlocked cursor.

**Not re-run:**
- The Skyblock route bot. Earlier sessions showed the bot is only partly reliable on it (0.73 m full, 1.33 m partial), and no Skyblock object or value changed this session.
- The O7 "jump over a cluster" case.

**Full-game build:**
- **Output:** `D:\Temari_Builds\Overnight_20261223\Temari_Full_Windows\Temari.exe`.
- **Configuration:** release x64, same scene list as **Temari > Build > Full Game**, built on D: to keep space free on C:.
- **Result:** Succeeded. 725 MB, 0 errors, 0 warnings. The build took 7 s because the player data cache was reused.

**Build smoke test** (started with a log file, closed again by its process id):
- The player starts on Intel UHD with D3D11.
- The main menu renders (screenshot: `C:\Users\enfal_3mm7nhb\AppData\Local\Temp\claude\s\380452753805\scratchpad\smoke_menu.png`).
- The log has no exceptions or errors.
- Memory at the menu is 550 MB working set and 601 MB private, stable over 30 s.
- No input was sent to the build.

**Baseline performance** (measurement only, no optimizations). These are editor Play Mode numbers, not player numbers:
- **Settings:** Arena at Ultra, 1920×1080, vSync on, Intel UHD, editor not focused.
- **Frame time at spawn:** avg 38.9 ms, p95 41.3 ms.
- **Frame time high over the centre:** avg 31.7 ms, p95 36.7 ms, max 54 ms.
- **Memory:** allocated 1076 MB, graphics driver 1080 MB.
- **Scene:** 3764 renderers, 592 LOD groups.

A proper player profile needs a development build and is a later step (report item 5).

## 5. Changed files (uncommitted)

| File | Finding |
|---|---|
| `Assets/Scripts/Game/GameSettings.cs` | O4 |
| `Assets/Scripts/Atmosphere/SceneShadowRange.cs` | O4 |
| `Assets/Scripts/Arena/TemariRiverStain.cs` | O5 |
| `Assets/Scripts/Arena/RiverStainSettings.cs` | O5 |
| `Assets/Scripts/Arena/Challenge/ChallengeHUD.cs` | O6 |
| `Assets/Scripts/Arena/Interactive/DokukinokoReactor.cs` | O7 |
| `Assets/Scripts/Arena/Interactive/ArenaInteractivePropSettings.cs` | O7 |
| `Assets/Scripts/Enemies/WasabiBrain.cs` | O9 |
| `Assets/Scripts/UI/WorldMap/WorldMapView.cs` | World Map click |
| `CODE_REVIEW_TRACKER.md`, `OVERNIGHT_REPORT.md` | docs |

No scene, prefab, asset, `.meta`, ProjectSettings, lighting, audio, VFX, wind, fog, sky or post-processing file changed. Quality levels and PlayerPrefs used during tests were restored (Ultra 150 m, `temari.quality` 5).

## 6. Recommended commits (summary, one change each)

1. `fix(game): keep scene shadow override across quality changes`: GameSettings.cs, SceneShadowRange.cs
2. `fix(se417): detect river by water mesh coverage`: TemariRiverStain.cs, RiverStainSettings.cs
3. `fix(se417): pick lowest screen canvas for challenge hud`: ChallengeHUD.cs
4. `fix(se417): apply dokukinoko poison only on contact`: DokukinokoReactor.cs, ArenaInteractivePropSettings.cs
5. `fix(enemies): remember hit position as last known target`: WasabiBrain.cs
6. `fix(ui): stop world map nodes selecting on hover`: WorldMapView.cs
7. `docs: track overnight review remediation`: CODE_REVIEW_TRACKER.md, OVERNIGHT_REPORT.md

## 7. Phase E: merge readiness (se417/arena → main; nothing merged)

**Git state** (after a read-only `git fetch`):
- `main` = `origin/main` = merge base `0706a7e`, so main has no new commits.
- `se417/arena` has 36 commits on top of it, 5 of them not pushed. There are no teammate-authored commits on the branch.

**Conflicts.** None are possible today: the merge would be a fast-forward. This changes if anyone commits to main first.

**Size.** 4523 files changed, about 776k lines added (mostly `Assets/Art/Arena`, 4139 files). 32 LFS files.

**Shared and protected files the branch changes:**
- `Assets/Scenes/MainMenu.unity` and `Assets/Prefabs/UI/MainMenu.prefab` (Challenge entry, world map).
- `ProjectSettings/InputManager.asset`, `.gitattributes`, `.gitignore`.
- `Packages/manifest.json`: MCP package pinned to a commit; adds `com.unity.toonshader` 0.12.0-preview.
- Shared scripts in Player, Game, UI, Enemies, Hazards, Orders, Props and Level. These are backward-compatible hooks; Level01 and Level02 regression passes with the bot.

**Unchanged:** `Level01_Kitchen.unity`, `Level02_MomentumArena.unity`, `LevelList`, `EditorBuildSettings`.

**Teammate files.** `Assets/Art/Arena/ArtKit` has 31 changed files, all in your commits (from the setup tools). Any unpushed local work of the teammate is unknown. Ask before merging.

**Open before a merge:**
- Commit the remediation.
- Your manual play test.
- The "awaiting visual approval" items in CLAUDE.md.
- Whether `main` (stable Level01/02) should take SE417 at all; that's your call (CLAUDE.md: "main stays stable").

## 8. Unresolved issues and notes

- **O8:** needs a lighting or quality decision. Options are a baked or custom cubemap for low levels, or enabling realtime probes on Medium.
- **O5 pools:** the 4 pool and lake surfaces are static-batched at runtime and still use the bounds test. A fix needs readable meshes or excluding them from static batching (a scene or import decision).
- **O4 design note:** the arena's 60 m / 2-cascade override also applies on low levels (existing design; related to P1).
- **Pre-existing:** `SE417_ManualDressing/Boundary/BND_088_BambooC` LODGroup points to 2 removed renderers (from manual bamboo thinning). Not changed.
- **Disk:** C: is down to 5.8 GB free (Unity showed a low-disk warning once). Builds went to D:.
- **Not done:**
  - Real keyboard or mouse tests.
  - The Skyblock route bot.
  - Real-mouse World Map in the build.
  - Player profiling.
  - P1–P9 and the remaining T findings (out of scope).
- **Release note:** 2022.3.49f1 builds are affected by CVE-2025-59489. Use 2022.3.62f2 or later for public distribution.
