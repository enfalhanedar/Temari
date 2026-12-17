# SE417 Open Arena — Teammate Onboarding

You only need **Unity and Git**. Blender, Tripo and the Blender sync stay on the level owner's machine.

## 1. Setup (once)

1. Install **Unity 2022.3.49f1** (Unity Hub → Installs → Archive). Do not open the project with another version and do not upgrade it.
2. Install **Git for Windows** (git-scm.com) with the default option *"Git from the command line and also from 3rd-party software"*. Then run `git lfs install` once in a terminal.
   - Unity needs `git` on PATH: the Unity MCP package is a Git URL in `Packages/manifest.json`. Without Git on PATH the package fails to resolve and the project opens with errors.
   - GitHub Desktop alone is not enough: its Git is private and not on PATH. You can still use GitHub Desktop for daily work.
   - The package is pinned to one commit, so every machine gets the same version. Do not change it to `#main`.
3. Install **GitHub Desktop** (or use Git directly). Clone the repository and switch to `se417/arena`. This is the only branch you work on (see section 3).
4. Open the project in Unity and let it import. The required packages (Post Processing v2, TextMesh Pro, ProBuilder) come from `Packages/manifest.json`. Do not download any other package.
5. Choose **Temari > SE417 > Role > Art Owner**. Your machine then:
   - does not save the level owner's files (the arena scene, its lighting folder and the arena TerrainData), and says so in the Console;
   - refuses the level-owner tools;
   - cancels a lighting bake started in the arena scene.
6. Run **Temari > SE417 > Check Project Setup**. Every line should be ✓, including *Git on PATH* and *Git LFS installed*.
7. Optional, recommended: Smart Merge for Unity YAML. Add this to your global Git config (`%USERPROFILE%\.gitconfig`) and adjust the Unity path:
   ```
   [merge "unityyamlmerge"]
       name = Unity SmartMerge
       driver = 'C:/Program Files/Unity/Hub/Editor/2022.3.49f1/Editor/Data/Tools/UnityYAMLMerge.exe' merge -h -p --force %O %B %A %A
       recursive = binary
   ```

## 2. Where you work

| You own (art) | Level owner owns (do not edit) |
|---|---|
| `Assets/Art/Arena/ArtKit/**`: materials, textures, terrain layers and surface profiles, lighting, post, VFX, audio, Wasabi visual profiles | `Assets/Scenes/SE417_OpenArena.unity` and its folder `Assets/Scenes/SE417_OpenArena/` (baked lighting) |
| `Assets/Scenes/SE417_ArtSandbox.unity` | `Assets/Art/Arena/Greybox/**`, including `SE417_Arena_TerrainData.asset` (terrain heights **and** paint) |
| The `Arena_Art` prefab (`ArtKit/Prefabs/`) | `Assets/Art/Arena/BlenderEdits/**` (geometry, colliders) |
| | `Assets/Settings/Arena/**`, `Assets/Scripts/**`, `Assets/Prefabs/**`, `Assets/Data/**` |
| | `ProjectSettings/**`, `Packages/**`, `.gitattributes`, `.gitignore`, the shared fonts `Assets/Art/UI/Fonts/**`, `CLAUDE.md` and the `SE417_*.md` docs |
| | Gameplay, enemies, collectibles, difficulty, UI, the arena bake |

Every file has exactly **one owner**. You commit only files in the left column. If you need a change in a file on the right (for example a Project Settings value or a gameplay hook), ask the level owner; they make it.

Shared assets used by Level01/Level02 (for example `Assets/Art/Materials/**`) are **not** changed. Copy them into `ArtKit/Materials` first.

## 3. Daily workflow (shared branch)

Both developers commit directly to **`se417/arena`**. There are no personal or feature branches and no pull requests. Because you share one branch, the order below matters.

1. **Pull first.** Close Unity, or make sure you have no local changes. In GitHub Desktop: **Fetch origin → Pull origin** on `se417/arena`. Then open Unity and let it reimport. The Console should be clean.
2. Open the sandbox: **Temari > SE417 > Art > Open Art Sandbox**.
   - It shows a read-only copy of the whole arena, rebuilt each time it opens and never saved. Its terrain uses an in-memory copy of the TerrainData, so painting it never changes the real terrain.
   - Use **Refresh Arena Preview** after pulling new geometry.
3. Make your changes in **Art Kit assets** and the **Arena_Art prefab** (open it from the sandbox Hierarchy or the Project window). The arena scene uses the same prefab and assets, so it updates automatically.
4. **Commit often.** Commit each small working step, at least every 1–2 hours and before you stop for the day.
   - Review the changed-files list in GitHub Desktop. Tick only files from your area, together with their `.meta` files.
   - **Discard** everything else you did not make on purpose, especially:
     - the font assets in `Assets/Art/UI/Fonts`;
     - the arena scene;
     - the TerrainData;
     - `ProjectSettings`.
   - Write commit messages in English Conventional Commits, for example `feat(art): add stylized grass terrain layers`.
5. **Pull, then push.** Pull again right before pushing. Push soon after committing so the level owner sees your work. If the push is rejected, pull (merge), check Unity, then push again.

## 4. How each art area works

| Area | Where | How |
|---|---|---|
| **Object materials** | `ArtKit/ArenaMaterialMap.asset` | Map a Blender material name (the renderer's material name, e.g. `AM_Roof_Kawara`) to your Unity material. The level owner applies the map to the arena with **Art > Apply Material Map To Arena**; the Blender sync also applies it to objects it touches. A material a level owner assigned by hand that is neither a map source nor a map target is kept. |
| **Terrain look** | `ArtKit/Terrain/` | Make Terrain Layers and surface profiles (`ArenaTerrainSurface`, height/slope rules; `ArenaTerrainSurface.asset` is the default). Select a profile and run **Temari > SE417 > Art > Preview Surface Profile In Sandbox**. When it looks right, ask the level owner to run **Apply Surface Profile To Arena Terrain**. Do not paint the arena terrain by hand. |
| **Sky, ambient, fog** | `ArtKit/Lighting/ArenaEnvironment.asset` | Turn on a group's *override* and set the values. They are applied in both scenes. |
| **Sun** | `Arena_Art/Lighting/Sun` in the prefab | Edit the light in the prefab. |
| **Post-processing** | `ArtKit/Lighting/SE417_Arena_PostProcess.asset` | Add effects to the profile (Post Processing v2). |
| **VFX** | `Arena_Art/VFX` in the prefab | Add particle systems as children. Put particle prefabs and textures in `ArtKit/VFX`. |
| **Reflection probes / light probes** | `Arena_Art/ReflectionProbes` (add a `LightProbes` child for probe groups) | Add them as children of the prefab. |
| **Wasabi looks** | `ArtKit/Wasabi/WasabiVisual_<Variant>.asset` | Each variant (Guard, Hunter, Wanderer) has one profile with a model prefab, a scale, and material overrides per renderer slot. The profiles are applied when the wasabis spawn; gameplay (speed, AI, collider) is not affected. Put models and materials in `ArtKit/Wasabi`. |
| **Audio** | `ArtKit/Audio/ArenaAmbience.asset` | Add looping clips (2D or positioned 3D). Settings › Volume scales everything. |
| **Gameplay sounds and VFX** | `ArtKit/Feedback/FeedbackSettings_Arena.asset`, `ArtKit/Feedback/ChallengeFeedback.asset` | Fill the empty cue slots (clips, volume, pitch, effect prefab). `FeedbackSettings_Arena` = landing, damage, collect, delivery, results (arena copy; Level01 is not affected). `ChallengeFeedback` = air jump, air dash, abilities restored, mochi bounce, collect/first find/rare, full set, score goal, plate opened, river enter/exit/loop, pause open/close. Empty slots are skipped safely. Effect prefabs go in `ArtKit/VFX`. Per-collectible sounds and gameplay-effect VFX are fields on level-owner assets: send the prefab name. |

**Lighting bakes:**

- **In the sandbox:** you can bake freely to test settings. The output (`Assets/Scenes/SE417_ArtSandbox/`) is git-ignored and stays on your machine.
- **In the arena:** the bake is done by the level owner. It needs the final lighting from your Art Kit and prefab, and it is committed through LFS.

## 5. Large files

- **Through Git LFS automatically** (see `.gitattributes`):
  - textures, audio and models inside `Assets/Art/Arena/ArtKit/`;
  - the TerrainData;
  - the arena lighting data.
- Keep source files (`.psd`, `.blend`, raw recordings) outside the repository unless they are needed.
- Keep textures at the size they need (usually 1–2K).

## 6. Preventing and resolving conflicts

**Prevent:**

- Two people never edit the same file. Stay inside your area (section 2).
- Pull before you start and before every push. Small, frequent commits keep each merge small.
- Before you touch any file outside your area, say so in the team chat and wait for an answer.
- Binary files (textures, audio, models, TerrainData, lighting data) cannot be merged. Only their owner changes them.

**Resolve** (if a pull still reports a conflict):

- **Arena scene, TerrainData, font asset, settings or script conflict:** take the level owner's version. These files are not yours.
- **Your prefab or asset conflicts:** use Smart Merge, or take your version and re-check in the sandbox.
- After resolving:
  1. Open Unity and check that the Console is clean.
  2. Run **Check Project Setup**.
  3. Commit the merge, then push.
- If you are unsure, stop and ask before committing.
- Never rebase, amend a pushed commit or force-push. Never rewrite shared history.

## 7. Contacts and rules

- The level owner runs the Blender sync. It never deletes your assets: deleted Blender objects are only disabled, and materials set by hand are kept unless the material map says otherwise.
- No paid services or asset-store downloads without agreeing first.
- Do not change player physics, gameplay settings, `Level01`, `Level02` or `MainMenu`.
