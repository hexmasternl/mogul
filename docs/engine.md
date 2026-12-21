# Engine: Unity 6.6

> How Mogul is built with Unity: the editor version, project setup, packages, architecture, how each game system maps onto Unity, and how to build and ship.
> Answers the engine question in §16 of the [game plan](game-plan.md). All other documents in `docs/` describe *what* the game does; this one describes *how* it is built.

## 1. Decision

Mogul is built with **Unity 6.6** (editor version `6000.6.x`, always the latest patch).

Why Unity:

- **Desktop now, mobile later** from one project: Windows, macOS and Linux first, Android and iOS without a rewrite (game plan §2).
- **Terrain, trees, splines and cameras** are built in, which covers most of what a mountain builder needs.
- **Universal Render Pipeline (URP)** scales from laptops to phones, which fits the "believable, not photoreal" art direction ([design system](../design-system/mogul-design.md)).
- **C# with the Jobs system and the Burst compiler** gives the speed needed to simulate thousands of visitors ([simulator.md](simulator.md) §9).
- **Touch input and scalable UI** are supported out of the box.

### About the version

Unity 6.6 is a **supported release**: Unity gives it LTS-level support until the next release, **Unity 6.7 LTS**, arrives. The plan:

- Develop on **6.6** now.
- Move to **6.7 LTS** when it is released and stable, and stay on LTS versions for shipping.
- Write code that is ready for **Unity 7**, which is expected to remove domain reloads (§6).

Always use the newest `6000.6` patch. Record the exact version in `ProjectSettings/ProjectVersion.txt`, which Unity writes for you, and update it on purpose, never by accident.

## 2. Setting up the project

### Install

1. Install **Unity Hub**.
2. Install **Unity 6.6** (`6000.6.x`, latest patch) with these modules:
   - Windows Build Support (IL2CPP)
   - Mac Build Support (IL2CPP)
   - Linux Build Support (IL2CPP)
   - Later: Android Build Support and iOS Build Support
   - Documentation (optional)
3. Use an IDE with Unity support: JetBrains Rider or Visual Studio (Code) with the Unity extension.

### Create the project

1. In Unity Hub, create a new project from the **Universal 3D** template, named `Mogul`.
2. Place it in this repository under `game/` (the Unity project root), so `docs/`, `design-system/` and `openspec/` stay next to it.
3. Apply the project settings in §3 and install the packages in §4 before writing code.

### Version control

The repository uses **Git with Git LFS**:

- `.gitignore`: the standard Unity ignore list (`Library/`, `Temp/`, `Obj/`, `Build/`, `Builds/`, `Logs/`, `UserSettings/`, `*.csproj`, `*.sln`).
- **Git LFS** for binary assets: `*.psd`, `*.png`, `*.tga`, `*.exr`, `*.fbx`, `*.blend`, `*.wav`, `*.ogg`, `*.ttf`, `*.otf`, `*.asset` files above a few MB (terrain data), and the like. Set this up before the first asset is committed.
- **Editor settings:** Asset Serialization set to **Force Text**, and **Visible Meta Files**. Commit every `.meta` file.
- **Merging:** configure Unity's **Smart Merge** (UnityYAMLMerge) as the merge tool for `.unity` and `.prefab` files.
- Keep scenes small and split work into prefabs, so two people rarely edit the same file.

## 3. Project settings

| Setting | Value | Why |
| --- | --- | --- |
| Render pipeline | URP, with quality tiers Low / Medium / High | One pipeline for desktop and mobile |
| Colour space | Linear | Correct lighting for snow and golden hour |
| Scripting backend | IL2CPP for builds, Mono in the editor | Faster player code; required on iOS |
| API compatibility | .NET Standard 2.1 | Portable across platforms |
| Active input handling | Input System package only | One input path for mouse, keyboard and touch |
| Enter Play Mode | Fast play mode (no domain reload), the default for new projects in 6.6 | Quick iteration, and ready for Unity 7 (§6) |
| Asset serialization | Force Text | Readable diffs and merges |
| Graphics APIs | Direct3D 12 / Vulkan (Windows), Metal (macOS, iOS), Vulkan (Linux, Android) | Modern APIs; keep fallbacks enabled while testing hardware |
| Fixed timestep | Not used by the simulation | The simulation has its own clock (§6). Physics is barely used. |
| Default resolution | Resizable window, any aspect ratio | UI must scale ([design system](../design-system/mogul-design.md)) |

## 4. Packages

Use the package versions that come with Unity 6.6 (the "verified" or "release" version in the Package Manager). Pin them in `Packages/manifest.json` and update them on purpose.

| Package | Pinned (6000.6.10f1) | Used for |
| --- | --- | --- |
| **Universal RP** | 17.6.0 | Rendering |
| **Input System** | 1.20.1 | Mouse, keyboard, touch, gestures (Enhanced Touch) |
| **Cinemachine** (a core package in 6.6) | 6.6.0 | The orbit, pan, zoom and tilt camera rig, smooth camera moves for "Show me" |
| **Splines** | 2.9.2 | Lift lines, cables, piste centre lines, paths |
| **Burst**, **Collections**, **Mathematics**, **Jobs** | 2.0.0, 6.6.0, 1.4.0, built in | The fast parts of the simulation |
| **UI Toolkit** (built in) | — | All game UI |
| **Unity Test Framework** | 1.8.0 | Edit-mode and play-mode tests |
| **Newtonsoft Json** (`com.unity.nuget.newtonsoft-json`) | 3.2.2 | Save games and data files |
| **Timeline**, **Animation Rigging** (core packages in 6.6) | later | Skier and tutorial animations, later |
| **Localization** | later | Later, when there is more than one language |
| **Profile Analyzer**, **Memory Profiler** | later | Performance work |

The IDE integration packages (Rider, Visual Studio) are also kept, for §2 step 3.

Avoid adding third-party plugins unless they solve something real. Every package must work on desktop and mobile.

## 5. Project structure

```
game/
  Assets/
    Mogul/
      Simulation/          Pure game logic: no MonoBehaviours, no rendering (§6)
        Calendar/          seasons.md
        Weather/           weather.md
        Snow/
        Network/           slopes, lifts, zones as a graph (simulator.md §4)
        Visitors/          visitors.md
        Lifts/             lifts.md
        Economy/           financial.md
        Accommodation/     accomodations.md
        Services/          emergency-services.md
        Validation/        network checks (simulator.md §8)
        Milestones/        milestones.md: catalogue, metrics, MilestoneSystem
        Mogul.Simulation.asmdef
      Presentation/        MonoBehaviours that show the simulation in 3D
        Terrain/
        Lifts/
        Visitors/          Instanced skier rendering
        Weather/           Sky, sun, particles, fog
        Camera/
        Mogul.Presentation.asmdef
      UI/                  UI Toolkit documents, styles, controllers
        Tokens/            USS variables generated from the design system
        Mogul.UI.asmdef
      Tools/               Build tools: slope creator, lift builder, previews
        Mogul.Tools.asmdef
      Content/             Models, materials, textures, prefabs, scenes
      Editor/              Editor scripts, build scripts, importers
        Mogul.Editor.asmdef
    Tests/
      Simulation.Tests/    Edit-mode tests (most tests live here)
      PlayMode.Tests/      Play-mode tests
  Packages/
  ProjectSettings/
```

**Assembly definitions** keep the layers apart and speed up compiling:

| Assembly | May reference | Must not reference |
| --- | --- | --- |
| `Mogul.Simulation` | Unity.Mathematics, Unity.Collections, Unity.Burst | UnityEngine rendering, UI, MonoBehaviours |
| `Mogul.Presentation` | Simulation, URP, Splines, Cinemachine | UI |
| `Mogul.UI` | Simulation (read-only views and commands) | Presentation internals |
| `Mogul.Tools` | Simulation, Presentation, UI | — |
| `Mogul.Editor` | Everything | Is never in a build |

## 6. Architecture

### Simulation and presentation are separate

The most important rule: **the simulation does not know Unity's scene exists.** This follows directly from [simulator.md](simulator.md) §1, where the renderer only draws the state:

```
   Player input ──► Commands ──► ┌──────────────────────┐
   (UI, tools, camera)           │      Simulation       │  plain C#, fixed time step,
                                 │  state + systems      │  deterministic, saveable
                                 └──────────┬───────────┘
                                            │ read-only state, events
                         ┌──────────────────┼──────────────────┐
                         ▼                  ▼                  ▼
                   Presentation            UI              Audio
                   (3D world)       (panels, HUD,      (ambience,
                                    notifications)      lifts, wind)
```

- **Simulation:** plain C# classes and Burst jobs in `Mogul.Simulation`. It owns the clock, all state and all rules. It can run without a scene: in tests, in headless balancing runs, and faster than real time ([simulator.md](simulator.md) §13–14).
- **Commands:** the only way the player changes the simulation. "Build lift", "confirm slope", "set day pass price", "groom tonight". Commands are recorded, which gives replays and makes undo in the build tools simple.
- **Presentation and UI:** read the state each frame, interpolate between simulation steps for smooth movement, and listen to simulation events (lift opened, visitor injured, notification raised).

### The simulation loop

- A **SimulationRunner** MonoBehaviour is the only bridge. In `Update`, it asks the simulation to advance by the game time that passed (real time × game speed, [seasons.md](seasons.md) §2), in whole fixed steps.
- Steps run in the order from [simulator.md](simulator.md) §3.
- Heavy work (moving thousands of visitors, route-table updates, snow per segment) runs as **Burst-compiled jobs** over `NativeArray` data.
- If a frame's work is too large at high speed, the runner spreads steps over the following frames, and more visitors switch to the simple simulation ([simulator.md](simulator.md) §9).

### Data layout

- Visitors, segments and carriers are stored as **arrays of plain structs** (struct-of-arrays where it helps), not as GameObjects. A visitor is a row of data, not a scene object.
- Systems that run every step use `NativeArray`, `NativeList` and `NativeParallelHashMap` so they can run in Burst jobs.
- Rarely-changing data (the network graph, lift definitions, accommodation) can use normal C# classes.
- Full Unity ECS (Entities) is not used at the start. The data-oriented layout keeps the door open if large resorts need it later.

### Determinism

[simulator.md](simulator.md) §12 asks for the same result from the same inputs:

- **No `UnityEngine.Random`, no `Time.deltaTime` inside the simulation.** Each subsystem has its own seeded random stream (`Unity.Mathematics.Random`), and the simulation only knows its own fixed step.
- **Ordered iteration:** never depend on dictionary or hash-set order in game logic.
- **Jobs write to their own slots** and are combined in a fixed order.
- Floating-point results can differ between CPU types, so **save games store the full state** rather than relying on replaying from the start. Replays for testing are run on the same machine.

### Ready for Unity 7: no domain reload

New Unity 6.6 projects use fast play mode, which does not reload scripts when entering Play mode. Unity 7 is expected to remove domain reloads completely. So:

- Avoid static state. Where it is needed, reset it in a method marked `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
- Unsubscribe static events when leaving Play mode.
- The simulation is an object created per game session, never a static singleton.

## 7. Game systems in Unity

| System | Document | Unity implementation |
| --- | --- | --- |
| Calendar, clock, speed | [seasons.md](seasons.md) | Simulation `Clock`; UI time controls |
| Sun position and lighting | [seasons.md](seasons.md) §3 | Solar calculation in the simulation drives one directional light; URP shadows with cascades; a sky shader with a golden-hour gradient; Adaptive Probe Volumes for ambient light |
| Weather | [weather.md](weather.md) | Simulation `WeatherService`; presentation uses particle systems near the camera, URP volumetric-style fog through fog settings and cloud layers, wind zones for trees |
| Snow on the ground | [weather.md](weather.md) §6, [slopes.md](slopes.md) §6 | Per-segment snow data in the simulation. One coverage formula in `MogulSnow.hlsl`, shared by the `Mogul/Terrain` and `Mogul/SnowLit` shaders and mirrored by `SnowCoverage` in the simulation. It reads a map-wide snow mask (`SnowMask.png`: R = susceptibility, G = standing base cover, B = ground steepness, 30°–70° linear) and the global `_MogulNewSnowCm`, so new snow builds up on the ground, trees, roofs, boulders and outcrops without touching the terrain data. Ground steeper than the bare limit shows rock; the limit is 40° with no new snow and rises linearly to 55.5° at 10 cm (1° soft edge), so heavy snow buries the mountain except near-vertical faces. Boulders and outcrops use `Mogul/SnowLit` with no standing snow (one material per palette swatch). Corduroy, ice and mogul detail via terrain layers and decals later |
| Terrain | [slopes.md](slopes.md) §2 | Unity Terrain in **2 × 2 tiles** of 2,048 m (4 × 4 km maps, 2 m height grid), with four terrain layers (snow, rock, meadow, packed). **Map catalogue** (`Content/Maps/MapCatalogue.asset`, `MapCatalogue` in `Mogul.Presentation.Terrain`): one `MapEntry` per shipped map with its id (stored in saves), name, description, preview, difficulty hint, committed map, generator settings (which carry its `MapProfile`: valley, treeline, summit band, summit, weather heights and climate preset), play areas and start view. Three maps ship: `base` Mogul Valley (1,200–2,800 m, neutral climate), `low-range` Pinewood Hills (800–1,950 m, +1.5 °C, × 1.15) and `glacier-range` Glacier Crown (1,600–3,400 m, −2 °C, × 1.1). Every map is generated in the editor (**Mogul ▸ Generate map…**, pure C# in `Mogul.Simulation`, checked by `MapAudit`; batch: `BaseMapGeneratorWindow.GenerateMapFromCommandLine -mapId <id>`), which also renders its card preview, and is committed in its own folder `Content/Maps/<Folder>/` (`Base`, `LowRange`, `GlacierRange`: tiles, `BaseHeights.bytes`, small cover, snow mask and backdrop in Git LFS). `BaseHeights.bytes` is the simulation's exact height field; `BaseMapLoader` clones the tiles for every game, so play never changes the committed assets. The New game screen (`NewGamePanel`) hands the chosen id to the Game scene through `MapChoice.Pending`; `BaseMapLoader` resolves it (or a continued save's header map id) in the catalogue before it loads, and the session takes that map's profile. The main menu shows the maps from a copy of their card facts in the MainMenu scene (`MapCardSource`, written by **Mogul ▸ Refresh main menu map cards**), so the menu never loads terrain. |
| Trees and rocks | [slopes.md](slopes.md) §2 | Both are **terrain tree instances** (removable by index) of LODGroup prefabs modelled in Blender: trees with a crossed-quad impostor as their last LOD, rocks (boulders and outcrops) with two LODs. The terrain holds them but does not draw them: `TerrainTreeRenderer` culls them in 256 m cells, picks each one's LOD from its LODGroup and draws them with `Graphics.RenderMeshInstanced`. Unity's own terrain tree drawing cost about 20 ms of CPU per frame for 54,000 LODGroup instances. Shacks are ordinary prefab instances. Since game-art-detail-nature, trees, shrubs and logs use one alpha-clipped material (`MogulNatureDetail`, `Mogul/SnowLitDetail` with `_MOGUL_ALPHA_CLIP`, both faces, clip in every pass) and rocks use `MogulRockDetail`. The import merges each LOD into one submesh, so each LOD is a single draw. **Small cover** (shrubs and fallen logs) comes from `ObjectPasses.SmallCover` and is committed as `SmallCover.bytes` with the base map. It is not a terrain tree and is not saved: the renderer draws it as extra prototypes, tints it with its host's clearing highlight and hides it when its host tree or rock is removed (`SmallCoverVisibility`, matched by position). It never blocks placement and never appears in a quote. Shrubs sink with new snow (vertex colour B, gone at 30 cm). Measured with `ForestBenchmarkTests` (Medium, 56,740 trees and rocks plus 24,828 small-cover items): GPU-synced frame 6.07 ms at 40 m by day (5.21 ms before), at or below the old numbers elsewhere, 268 to 545 draw calls. Tree LOD0 hands over at 0.2 and only LOD0 casts shadows (design Decision 7, levers 1 and 2). |
| Terrain editor | [slopes.md](slopes.md) §5, below | `TerrainEditorTool` in `Mogul.Tools.Terrain`, the build menu's Slopes tool. Flatten surface is its first option. Edits go through `GameSession.Flatten` and `TerrainEditPresenter` writes them into the cloned tiles. See "The terrain editor" below. |
| Slope creator | [slopes.md](slopes.md) §5 | A tool in `Mogul.Tools`. The preview uses a projected decal and a shader overlay plus marked trees, and **does not touch `TerrainData`**. On Confirm, the command applies `TerrainData.SetHeights` in the outline, removes tree instances and updates the network. |
| Lifts | [lifts.md](lifts.md) | Splines for the line; pole and station prefabs; carriers drawn with GPU instancing; cable sag from a catenary curve |
| Lift and slope placement | [lifts.md](lifts.md) §4, [slopes.md](slopes.md) §5 | Raycasts on the terrain for placement; validity checks in the simulation; preview with Confirm and Cancel buttons in UI Toolkit |
| Visitors | [visitors.md](visitors.md), [Visitor rendering](#visitor-rendering) | Simulation data. 20 catalogue characters share one rig, are animated from a baked bone texture, and are drawn with `Graphics.RenderMeshIndirect` once per character, gear mesh and LOD. Clothing colours come from palette indices in a shared texture ([visitors.md](visitors.md) §2). See "Visitor rendering" below for the bone texture, the clip table and the content paths. |
| Routing and validation | [simulator.md](simulator.md) §7–8 | Graph algorithms in the simulation, Burst where it pays off |
| Milestones | [milestones.md](milestones.md) | `Mogul.Simulation.Milestones`: `MilestoneCatalogue` (a code-side table), `MilestoneMetrics`, `MilestoneSystem` on `GameSession` (evaluated each night and after builds, rewards claimed once, saved since format 31); Goals pill and Milestones panel in UI Toolkit |
| Resort value and reputation | [resort-value.md](resort-value.md) | `Mogul.Simulation.Economy.ResortValue`: plain C# factor scores, segment appeals, value, stars, reasons and reputation; `ResortValueService` on `GameSession`; tuning in `Content/Settings/ResortValueSettings.asset`; Resort ▸ Resort value panel in UI Toolkit |
| Accommodation, services, economy | [accomodations.md](accomodations.md), [emergency-services.md](emergency-services.md), [financial.md](financial.md) | Simulation only; buildings are prefabs placed by the presentation |
| UI | [design system](../design-system/mogul-design.md) | UI Toolkit (§8) |
| Camera | Game plan §14 | Cinemachine orbit rig; Input System gestures (§9) |
| Saving | [simulator.md](simulator.md) §12, game-save-game | `GameSession.Capture` copies the whole state into plain `SaveSnapshot` records (`Mogul.Simulation.Saving`); `GameSession.Restore` rebuilds it through the normal build paths, so presenters draw a loaded game from the usual events. **File:** `<slug>.mgl` in the per-user data folder + `Mogul/SaveGames` (Windows `%APPDATA%`, macOS `~/Library/Application Support`, Linux `$XDG_DATA_HOME` or `~/.local/share`; `SavePaths`). **Format:** `"MOGL"`, uint16 format version, header JSON (name, slug, game version, saved-at, game time, map id, codec), body length, body CRC32, then the compressed snapshot JSON (Newtonsoft, fixed order, invariant culture, round-trip floats, packed int/short arrays as base64). **Codec:** Brotli when a start-up trial round trip works, otherwise Deflate; the codec id is in the header. **Terrain:** only the 64 × 64-sample blocks that differ from the base map, as int16 centimetre differences; edits are rounded to whole cm from the base map when applied, so a reload gives the same field. **Writing:** `SaveService` snapshots on the main thread and writes on a worker: `.mgl.tmp`, flush, then `File.Replace` keeping the previous save as `.mgl.bak`; one save at a time, later requests coalesce. **When:** Resort ▸ Save, Home ▸ Main menu (save, then leave), quit (`Application.wantsToQuit`), and every 5 minutes of real time (waits while a build tool is open). Renaming moves the files (`ResortRenamed`). **Continue** loads the newest save (`FileSaveCatalog`), falls back to `.bak`, and refuses damaged or newer-version saves with a message. **Maps:** the header's map id (a catalogue id; saves from before the catalogue say `BaseMap`, which means `base`) picks the map the Game scene loads; a save whose id is not in the catalogue is refused with "This save's map is not available", and one whose heights checksum differs from that map's shipped `BaseHeights.bytes` with "it was made for a different map". The file is never changed. **Setup** (format 49, game-play-new-game-setup): `SaveSnapshot.Setup` holds the mode (Career, Scenario, Sandbox), the difficulty preset, the level of each of the five values and the numbers they resolved to (so tuning `difficulty.json` later does not change a running game) and, in a scenario, its id, name, deadline, the goals' last values and the outcome; the header carries the mode and scenario name for a save list. Older saves migrate to Career, Normal. A scenario's prebuilt start is a normal save stored as `Content/Scenarios/Resources/Scenarios/<id>.bytes` (rebuilt by **Mogul ▸ Scenarios ▸ Rebuild start saves**), restored through the same load path and then given the player's setup and resort name. A reflection test fails on game state that is neither saved nor marked `[NotSaved("reason")]`. |
| Audio | — | Ambient wind and village sounds, lift machinery, groomers at night; Unity's audio mixer with weather-driven snapshots |

### The terrain editor

The terrain editor (game-play-terrain-editor) shapes the ground outside any slope. It is the build menu's **Slopes** tool, because the HUD's build categories are fixed (Slopes, Lifts, Accommodation).

**Tool and options.** `TerrainEditorTool` (id `terrain`, label "Terrain") shows three things:
- an options bar
- the size control: Smaller, "16 × 16 m", Larger
- Close

The step bar appears once the mask is pinned. Each option implements `ITerrainEditOption`. There is one so far, **Flatten surface** (`FlattenSurfaceOption`); the next option is a new class plus an options-bar entry. The selected option is marked by a ring and a check mark.

The tool has two states:
- **Following:** the mask follows the pointer. Following needs no plan.
- **Pinned:** entered with a tap or click. The flatten is planned, previewed and checked.

While pinned:
- A tap elsewhere moves the pin.
- A drag that starts on the square moves it; `BuildPointer.Claimed` keeps the camera off it. Any other drag moves the camera.
- Confirm (or Enter) applies the flatten and the editor stays open, following again.
- Cancel or Escape unpins.

Escape while following closes the editor, and so does Close in any state.

**Mask sizes and blend band** (`FlattenLimits`, all tunable):

| Value | Default | Meaning |
| --- | --- | --- |
| Sizes | 4–20 m in 2 m steps, then 24–80 m in 4 m steps (24 sizes) | The square's side. The wheel, `[` / `]` and Smaller / Larger move one entry and clamp at both ends. |
| `DefaultSide` | 16 m | The side when the editor opens |
| `BandMin` | 6 m | The blend band is at least this wide, and at least half the side |
| `BandPerDepth` | 2.5 | The band is at least this many times the deepest change in the square |
| `MaxBandSteepnessDegrees` | 30° | The band widens until no point in it is steeper than this, or than the original ground |
| `BandMax` | 30 m | The band never gets wider than this |
| `MaxDepth` | 8 m | A flatten that raises or lowers any ground point by more than this is refused |

The square is set to one flat height: the average of the untouched ground inside it. Across the band, a smoothstep eases the ground back to the original. Ground beyond the band never changes. The largest flatten (80 m square, 30 m band) touches 71 × 71 samples.

**Validity** (`FlattenCheck`, the reasons the step bar shows, in this priority):

| Issue | Text |
| --- | --- |
| The square or band reaches outside the play area or the map | "Outside the area you can build in." |
| It covers a lift: a station, a tower or the line between them | "A lift is in the way." |
| It covers a shack or an apartment | "A building is in the way." |
| It moves ground by more than `MaxDepth` | "Too steep to flatten this much. Try a smaller square." |

An invalid mask has a dashed outline and a hatched square, in red; a valid one has a solid dark-blue outline. Validity never rests on colour alone.

**Preview.** `FlattenMaskView` drapes the square and band outlines on the current ground. `FlattenPreview` is a translucent mesh built from the planned heights, raised 0.05 m. `TerrainTreeRenderer`'s highlight hook tints the trees and rocks that would go, using `GameSession.CoverToClear`, the same set that `Flatten` removes, and puts an amber ring under each. None of this touches the session, the tiles or the cover.

**Apply path.** `GameSession.Flatten(plan)` plans again on the current ground and checks the result. If it is valid it:
1. writes the height field
2. removes the trees and rocks in the square and band
3. records the operation
4. raises `TerrainEdited(region)`, `TreesCleared` and `RocksCleared`

`TerrainEditPresenter` then copies the region into every tile it overlaps with `SetHeightsDelayLOD`, writing shared border samples in each tile, and takes the cover instances off the terrain. It syncs one tile per frame (§10, "Terrain edits"). The camera and the simulation read the height field, so they see the new ground at once.

**The wheel claim.** While Flatten surface is active it sets `BuildPointer.ScrollClaimed`, which forwards to `CameraInput.ScrollClaimed`. The camera then skips its wheel zoom, while pinch and the on-screen zoom buttons still work. The tool reads the wheel through the camera's own `Zoom` action and `CameraInput.ScrollNotches`, so ±1 and ±120 deltas are handled in one place. Partial notches add up until they make a full step. The claim is released when the option ends.

**Edits in saves.** A save stores the ground as height differences, not as operations (game-save-game design §4): before an edit first touches a 64 × 64-sample block, the session keeps a copy of that block's base heights, and after each flatten it rounds the edited samples to whole centimetres from the base map. A save writes only the blocks that still differ, as int16 cm. `GameSession.Flattens` (centre, side of every applied `FlattenOperation`) is saved too, for the record, but loading applies the blocks; it does not replay the list.

### Visitor rendering

Visitors are drawn without GameObjects, Animators or `SkinnedMeshRenderer`s (assets-visitor-characters design §3–§6).

**Content** (`Assets/Mogul/Content/Models/Characters/Visitors/`, FBX in Git LFS, authored in `art/blender/characters/visitors/`):

| File | Holds |
| --- | --- |
| `Visitor_{sex}_{sport}_{nn}.fbx` | One catalogue character (`ModelImport.VisitorModelPath(id)`): the rig and three skinned meshes `_LOD0`, `_LOD1`, `_LOD2` |
| `VisitorGear.fbx` | `Skis_OnFeet`, `Skis_Carried`, `Poles_InHands`, `Board_OnFeet`, `Board_Carried`, each with three LODs, skinned only to the four `Gear_*` bones |
| `VisitorClips.fbx` | Both rigs with 40 takes, `VisitorRig_Male\|M_<Clip>` and `VisitorRig_Female\|F_<Clip>`, 30 fps |
| `VisitorBones.asset` | Baked: the bone texture (sub-asset) and the clip table |
| `VisitorCharacterSet.asset` | Baked: catalogue id → sex, sport and LOD meshes, plus the gear meshes |

All the FBX files are imported as Generic and readable (`ModelImport`). After re-exporting from Blender, re-bake with **Mogul ▸ Content ▸ Bake Visitor Characters** or `-executeMethod Mogul.Editor.Import.VisitorBaker.Bake`, and commit both assets. `VisitorBakeTests` checks the result.

**The bone texture** (`VisitorBones`, in `Mogul.Presentation.Visitors`):
- `VisitorBaker` samples every clip with `AnimationClip.SampleAnimation` on an instance of `VisitorClips.fbx`, once per frame and once per rig (female and male proportions). The closing frame of a loop equals frame 0 and is not stored.
- One RGBAHalf texture, point filtered, no mips. One row per frame: the female block first, then the male block, each in the order of `VisitorBaker.Clips`, so 2 × 1,140 = 2,280 rows.
- Each of the 28 bones takes two texels. Texel 0 is the rotation quaternion (xyzw). Texel 1 holds the translation (xyz) and a uniform scale (w). Three texels for a full 3×4 matrix would have been 1.5 MB; two texels make 56 × 2,280 texels, 0.97 MB.
- A texel pair is the whole skin transform, bone × bind pose. It maps a raw mesh vertex (FBX mesh space) straight to character space (Y up, metres, pivot between the feet): `p' = s · rotate(q, p) + t`. Body bones use their own proportion's bind pose. The gear bones always use the male one, because the gear is modelled at male rest. The half-precision error is at most 2.4 mm.
- Bone index *i* is `VisitorBones.BoneNames[i]`, and every character and gear mesh uses that order. Each mesh is referenced straight from its FBX; the baker only makes a remapped copy when a mesh's bone order differs.
- Neighbouring frames keep their quaternions in the same hemisphere, so the shader can blend two frames, or two clips, safely.
- `VisitorBones.ReadSkinMatrices(row, matrices)` is the CPU reference decode. The texture stays readable for it.

**The clip table** (`VisitorBoneClip`) gives, for each clip:
- the name without its prefix, e.g. `Run_Left_Ski`
- the proportion (`VisitorSex`)
- the start row and the frame count
- the loop flag (all 20 clips loop)
- the gear meshes it shows (none for the rest clips)

Frame *f* of a clip at time *t* is row `StartRow + (floor(t · 30) mod FrameCount)`.

**Drawing.** `Mogul/Visitor` and `VisitorRenderer` read `VisitorCharacterSet`. The renderer culls instances and picks a LOD in a compute pass, then calls `Graphics.RenderMeshIndirect` once per character, gear mesh and LOD (design §6). A visitor's sex selects its proportion's clip rows, and its height scale is a uniform per-instance scale.

## 8. UI with UI Toolkit

All game UI is built with **UI Toolkit** (UXML layouts, USS styles):

- **Design tokens become USS variables.** An editor script (**Mogul ▸ Generate UI tokens**) generates `UI/Tokens/mogul-tokens.uss` from `design-system/tokens.json`, which an edit-mode test keeps equal to the tables in `design-system/mogul-design.md`: `--color-ink`, `--color-surface-200`, `--space-4`, `--radius-md`, `--size-hit-target` and so on. Day values sit on `:root`, Night overrides under `.theme-night`, which the theme service toggles on each document root. UI styles only use these variables, never hard-coded colours (also checked by a test).
- **No `box-shadow` in UI Toolkit (6.6).** `shadow-panel` is drawn as a soft 9-slice sprite behind each panel, tinted with the generated `--shadow-panel-color`.
- **Theme stylesheet:** `MogulTheme.tss` imports the tokens and `mogul-base.uss` only, not Unity's default runtime theme, so the base styles also stretch each `UIDocument` root over the panel.
- **Fonts:** Barlow and Barlow Condensed are imported as font assets (SIL Open Font License) and bundled with the game ([design system](../design-system/mogul-design.md), Typography).
- **Scaling:** Panel Settings use "Scale with screen size", so the UI keeps its proportions from small laptops to large monitors and later tablets.
- **Touch rules** from the design constraints: hit targets at least 44 × 44 px at mobile scale, no hover-only information, no right-click, Confirm and Cancel for every placement.
- **Safe areas:** the root layout respects `Screen.safeArea`, ready for phones with notches.
- In-world labels (lift names, wait times, piste names) are drawn as world-space UI or screen-space labels that follow objects, limited to what is near the camera.

### Build cards and their thumbnails

Every build picker (the lift type choice, the accommodation choice, the Services picker, and every picker added later) shows each element as a **build card** ([build-cards spec](../openspec/changes/game-ui-build-cards/specs/build-cards/spec.md)): `UI/Build/BuildCard.cs` with the `.build-card` styles in `UI/Build/Build.uss`. A card is one button of a fixed 200 × 280 reference pixels: the name (cut with an ellipsis), a square picture with up to three fact lines on a `dusk` band (a list that doesn't fit ends in "+N more"), and the price row ("Tl 120,000" for a building, "from Tl 85,000" for a lift's shortest line, from the same price list as placement). A price the balance can't pay turns `invalid` with "Not enough money" and follows the ledger while the picker is open (`BuildCardBalance`); disabled and research-locked cards are dimmed with a caption, locked ones with a lock icon and **Open Research**. Cards sit in wrapping rows (`.build-card-row`); `BuildCardGrid` moves keyboard and controller focus between them in grid order and down to Cancel. A new picker only builds `BuildCardData` (key, name, picture id, facts, price) and adds its catalogue to `UI/Build/BuildPickerElements.cs`.

The pictures are rendered in the editor, never at runtime: **Mogul ▸ Render build thumbnails** (`Editor/Thumbnails/BuildThumbnailBaker.cs`, or `-executeMethod Mogul.Editor.Thumbnails.BuildThumbnailBaker.RenderAll` in batch mode) instantiates every element of `BuildPickerElements` from its prefab at LOD0 with snow off, frames it from a fixed three-quarter view and writes `Content/UI/Thumbnails/<catalogue id>.png` (512 × 512 on a sky gradient), then fills the `BuildThumbnailSet` at `UI/Resources/UI/BuildThumbnails.asset` that the game loads. An element without a picture shows its category placeholder, and the edit-mode test `BuildThumbnailCoverageTests` fails naming it.

**Re-render thumbnails after changing a model**: run **Mogul ▸ Render build thumbnails** after any change to a lift, building or service prefab (and after adding a catalogue entry), and commit the changed PNGs. The coverage test catches a missing picture, not a stale one.

## 9. Input and camera

The camera is a focus-point orbit rig. It looks at a point on the ground from a heading, a pitch and a distance. Its maths is in `Mogul.Simulation.Viewing` (`CameraRigMath`, `CameraView`, `PlayArea`). The scene side is in `Mogul.Presentation.Viewing`: `CameraRig` poses a Cinemachine camera that has no body or aim components, `CameraInput` reads mouse and keyboard, and `TouchGestures` reads touch. The UI drives the rig only through `ICameraControls` (`CameraControls.Current`). The camera asks the UI whether a point is over the HUD through `IPointerOverUi` (`PointerOverUi.Current`). A press or scroll that starts over a HUD button or panel never moves the camera. Neither does a drag that a build tool claims (`BuildPointer.Claimed`).

### Mouse and keyboard (the `Camera` action map)

The `Camera` map is in `Assets/InputSystem_Actions.inputactions`. It generates the `MogulInputActions` wrapper. The other maps are `Player` and `UI`.

| Action | Binding | What it does |
|---|---|---|
| `Point` | `<Pointer>/position` | The pointer position used by every mouse action |
| `Drag` | `<Mouse>/leftButton` | Drag the map to pan. The ground point you grabbed stays under the pointer. A press that moves less than the drag threshold (8 px) is a click and does not pan. |
| `Orbit` | `<Mouse>/rightButton`, `<Mouse>/middleButton` | Drag sideways to rotate about the focus |
| `TiltModifier` | `<Keyboard>/ctrl` | Held with `Orbit`: drag up or down to tilt |
| `Zoom` | `<Mouse>/scroll/y` | Zoom about the point under the pointer, one notch per wheel step |
| `Move` | `W` `A` `S` `D` and the arrow keys (2D vector) | Pan relative to the view |
| `Rotate` | `Q` (left) / `E` (right) | Rotate about the focus |
| `Tilt` | `F` (flatter) / `R` (steeper) | Tilt |

The keys and the right and middle buttons are extras. Every camera action can also be done with the left button and the on-screen controls (see `LeftButtonOnlyTests`).

### Touch gestures (Enhanced Touch)

- **One finger:** drag to pan, with the grabbed ground point staying under the finger.
- **Two fingers:** pinch to zoom and twist to rotate about the midpoint, while the midpoint pans. The dead zones are 2 % for pinch and 2° for twist.
- **Two fingers moving vertically together** (12 px, spacing within 10 %, twist under 5°): this locks the gesture into tilt until the fingers lift.
- **Lifting one of two fingers** carries on as a one-finger pan from where that finger is. Fingers that land on the HUD are ignored.

### On-screen controls

`CameraControlsPanel` (`Mogul.UI/Game/CameraControls.uxml` and `.uss`) is a round **compass button** at the right edge of the HUD. Its needle follows the camera heading. A tap or click on it shows or hides the camera panel, which opens to its left while the compass button stays where it is. The panel starts hidden in every game, new or continued, and holds these buttons:

- Turn to north, which turns the view back to north
- zoom in and zoom out
- rotate left and right
- tilt up (flatter) and tilt down (steeper)

The compass button shows a brand ring while the panel is open. Each button is 48 × 48 reference px. A tap is one step: one zoom notch, 15° of rotation or 5° of tilt. Holding repeats after 0.3 s at 5 notches/s, 90°/s or 40°/s. These steps are fixed in the panel. The UI assembly cannot read the camera settings asset, so the asset's `ButtonRotateStep` and `ButtonTiltStep` only document the same values.

### Limits and the play area

- The zoom runs from 40 m to 1800 m from the focus.
- The pitch runs from 15° to 80°, and by default it follows the zoom: 25° when close in, 55° when far out, plus the player's tilt.
- The camera keeps 12 m clear of the terrain. Where it would not be clear, it raises the pitch.
- The focus stays inside the revealed areas of the play area (`PlayArea.Current`). Panning against an edge stops at the edge, and a diagonal drag slides along it. The camera itself and the scenery may lie outside.
- On top of that, the rig's `Bounds` (`CameraBounds`) keep the focus in a rectangle and the heading on an arc. A new game starts with the settings' **start bounds**: focus x 1800–2200 m and z 800–1350 m, heading 340°–20° (north ± 20°). The start area (`foot`) it sits in covers x 1448–2648 m, z 150–1350 m. Progression can set wider bounds on the rig. Turning past an end of the arc stops at that end. **Ignore limits** lifts the bounds as well.
- The play area is game state (game-play-area-unlocks). `GameSession` owns it: `PlayAreaHost` loads the settings asset and calls `session.UsePlayArea(definition)`, and `PlayArea.Current` only forwards the running session's play area to the camera and the debug panel. The revealed areas are saved (`SaveSnapshot.Progression`, format 16); a save is restored before the camera view, so a view inside a bought area is not clamped back. A save from before format 16 loads with only the start area.
- Every build tool asks the session's `InPlayArea`: slope planning, flattening, tow lift stations and poles, apartments, service buildings, ski gardens and schools, and parking lots (every footprint corner). Ground outside gets "Outside your land." A newly revealed area is accepted at once, and a footprint across two touching revealed areas is valid. Hotels, venues, chair lifts and detachable lifts have no player build flow yet; they get the check when they do.
- Areas are unlocked by buying them: `Assets/Mogul/Content/Settings/AreaUnlockSettings.asset` (`AreaUnlockSettingsAsset`, values in `AreaUnlockSettings.Default`) gives every area in the reveal order requirements (lifts, optionally of one family; slopes; best daily skiers; reputation; buildings of a kind; research) plus the six level titles; the land and permit prices come from the balance file (`areas` in `balance.json`). Only the first unrevealed area in the reveal order is offered. `AreaUnlockService` re-evaluates it after builds, reveals and every simulation step, raises "<area> is ready to buy" once per area, and `GameSession.BuyNextArea(expectedAreaId)` charges the price through `Ledger.Charge` and reveals the area in the same step. The resort level (`GameSession.Level`) is the number of revealed areas. The Expansion panel (Resort menu ▸ Land, or the lock marker on the map) shows the offer; `ExpansionLinks` connects it to the dashed outline, Show on map and the reveal fly-over in `AreaUnlockPresenter`.

### Settings assets

- **`Assets/Mogul/Content/Settings/CameraSettings.asset`** (`CameraSettingsAsset`) holds:
  - the limits
  - the easing time
  - the scroll step
  - the key pan, rotate and tilt speeds
  - the orbit and tilt degrees per pixel
  - the drag threshold
  - the **start view**
  - the **start bounds**
- **`Assets/Mogul/Content/Settings/PlayAreaSettings.asset`** (`PlayAreaSettingsAsset`) holds the area outlines in map metres, the start area and the reveal order. It starts with placeholder rectangles.
- **`Assets/Mogul/Content/Resources/Economy/balance.json`** (the economy data file, game-economy-balance-parameters) holds every economic number: the starting balance, the price rounding steps, lift, building, option and terrain prices with running costs, land prices, research budgets, wages, inspection fees, visitor money and the player price ranges. `BalanceCatalogue.Shipped` loads it with Newtonsoft Json (`BalanceFile.Parse`) and `BalanceValidator` checks it: every catalogue id priced, positive values, tier order, round one-off prices and sane ranges. In the editor and development builds the problems are logged as one error. A test or a later difficulty can merge an override document over it (`BalanceFile.Load(base, overrides)`); an unknown key is an error. `GameSession` takes its `Balance` (not saved), so changing the file changes new and loaded games alike.
- **Mogul ▸ Create camera and play-area settings** creates both assets if they are missing. **Mogul ▸ Set up Game scene world** builds these objects in the Game scene: the main camera with its `CinemachineBrain`, the `Game Camera` (rig and input) and the `Play area` host.

### Finding a start view with the read-out

In the editor and in development builds, the HUD's bottom-right debug stack has a **Camera (debug)** toggle (`CameraDebugPanel`). It is not in release builds. It shows:

- the focus and camera positions, with map altitudes
- the heading, pitch and distance
- the zoom %
- the revealed areas

Its buttons are **Copy view**, **Ignore limits**, **Reveal next area** and **Reset areas**. To set a new start view:

1. Play a new game.
2. Open **Camera (debug)**. Turn on **Ignore limits** if the view you want lies outside the current limits or areas.
3. Frame the view and press **Copy view**. The clipboard now holds a line such as `view focus=2048.00,700.00 heading=0.00 pitch=42.10 distance=350.00`.
4. Select `CameraSettings.asset` and press **Paste start view** in its inspector. While playing, you can use **Use current view** instead.

Use the same read-out to check area outlines and the reveal order: **Reveal next area** opens the next area and **Reset areas** goes back to the start area.

While **Camera (debug)** is open, the performance overlay is shown in the top-left (see §10, "Performance overlay").

## 10. Performance budgets

Target: **60 fps** on a mid-range laptop with integrated graphics (2022 or newer) at 1080p on Medium, and 30 fps on low settings later on mobile.

| Area | Budget per frame (60 fps) |
| --- | --- |
| Simulation (at 1× speed) | 3 ms |
| Visitor and carrier rendering | 2 ms |
| Terrain, trees, buildings | 4 ms |
| Weather effects, sky | 1 ms |
| UI | 1 ms |
| Everything else and headroom | Remaining time |

How to stay within it:

- GPU instancing for skiers, carriers, trees and rocks; LODs and impostors in the distance.
- One directional light with shadows; few other real-time lights (village lights and floodlights at night are emissive and baked where possible).
- Particles only near the camera.
- Few texture atlases, shared materials, and the palette texture for clothing. Converted models add exactly one more pair: the detail atlas (a 16-slice texture array, colour and normal) behind the shared `MogulPaletteDetail` material (see [Detail material](#detail-material)).
- The detail level of [look-and-feel.md](look-and-feel.md) is paid for close to the camera only: models carry their extra triangles, bevels and props in LOD0, colour still comes from the palette atlas, and surface detail from one shared detail atlas (UV set 1, real-world metres) multiplied in the same shared material, with ambient occlusion baked into vertex colour. Lit interiors at night are a lookup in a small shared interior atlas, not geometry or lights. If a model breaks a frame budget, its LOD0 switch distance moves closer before the model gets simpler.
- Profile with the Unity Profiler, Profile Analyzer and Memory Profiler for every milestone. Use 6.6's **Build Analysis** window to keep build size in check.

### Performance overlay

For a quick check while playing, open **Camera (debug)** (§9) in the editor or a development build. While the camera read-out is open, a black, semi-transparent **performance overlay** (`PerformanceOverlay`) sits top-left below the HUD top bar. It refreshes four times a second and shows:

- the frame rate, and the average and worst frame time over the last second (amber above 16.7 ms, red above 33.3 ms)
- the CPU main thread, render thread and GPU frame time, from `FrameTimingManager` (**Frame Timing Stats** is on in Player settings)
- the game's CPU load as a share of all cores
- total memory, the managed heap in use and reserved, graphics memory and the managed allocation in the last frame
- draw calls and batches, set-pass calls and triangles
- the resolution, quality level, VSync and target frame rate

A figure the platform does not report shows "n/a": GPU time often does, depending on the graphics API. The overlay ignores taps and clicks, and measures nothing while it is hidden. Editor numbers include the editor's own overhead, so take budget readings in a development build. Release builds do not contain the overlay.

### Terrain edits (flatten)

The largest flatten in the terrain editor (80 m square, 30 m band, 71 × 71 samples) placed over the four-tile corner writes all four tiles. `TerrainEditProfilingTests` measures it and writes the numbers to `Builds/TestResults/flatten-profile.txt`. Measured in the editor in batch mode, December 2026:

| Step | First edit | Second edit |
| --- | --- | --- |
| Plan (runs while the mask is pinned, not on the apply frame) | 1.07 ms | 0.99 ms |
| Apply to the height field and write four tiles (`SetHeightsDelayLOD`) | 0.43 ms | 0.40 ms |
| `SyncHeightmap`, per tile | 1.9–2.0 ms | 2.1–2.4 ms |

Writing and syncing all four tiles in one frame cost 10–14 ms, which is over the 8 ms limit in the design. `TerrainEditPresenter` therefore writes every tile on the edit frame and syncs **one tile per frame** in the frames after it. Height sampling (the camera, `SampleHeight`) reads the new heights straight away. Only the drawn LOD lags, and only for up to four frames.

### Night lights

Lit windows after dark (game-play-building-night-lights, with the look of game-art-detail-night-look) are emissive and decided per fragment in the shared shaders: `Mogul/Palette`, `Mogul/PaletteDetail` (both through `MogulNightLights.hlsl`) and `Mogul/BuildingImpostor` (the impostor window masks). The building's light class and seed sit in the renderer user value, set once when it is spawned; `NightLightPresenter` sets three shader globals per frame (sun elevation, game hour, on) and, only when the settings change, the look globals (`NightLightGlobals.PushLook`: warm and neutral window colours, the parts vector, the interior atlas). No real-time lights, no material instances, no property blocks, no extra pass, no per-building work per frame. Without the presenter (previews, thumbnails, the gallery, the editor) and on class None nothing lights.

**Channels.** Every lit part of a model carries `NightLight` (x = the part's seed in (0, 1], y = kind + 0.5 + warmth lean) and `NightPane` (u, v across the pane or pool disc, 0.5, 0.5 at its centre). `mogul_blender.export_fbx` appends them after the existing UV sets, so:

| Model | `NightLight` | `NightPane` |
| --- | --- | --- |
| Converted (`Mogul/PaletteDetail`; UV1 is `Detail`) | UV2, `TEXCOORD2` | UV3, `TEXCOORD3` |
| Unconverted (`Mogul/Palette`) | UV1, `TEXCOORD1` | UV2 (pane centre only) |

Older unconverted exports carry `(seed, 0)` on their glazing; the shader reads that as a window with no lean, so they were not re-exported. The detail kit writes the night data as face attributes (`mogul_night`, `mogul_night_seed`): `dk.window` and `dk.door` tag their glass, `dk.lantern` its lit glass (every LOD, returns the seed), `dk.light_pool` adds the pool disc (LOD0) and `dk.night(bm, faces, kind, seed)` tags anything else. The export derives each part's pane from its extent and takes the model's lean (`export_fbx(..., night_lean=mb.NIGHT_LEAN[...])`).

**Kinds** (`NightPartKind`, mirrored by `NightLightRules`; `NightLightShaderParityTests` compares the GPU):

| Kind | Part | Level | Emission |
| --- | --- | --- | --- |
| 1 window | glazing | the window rule (switch band, accommodation share, venue closing) | warm-to-neutral colour (2,700–3,500 K, seeded, plus the model lean: −0.3 Luxurious and venues, +0.3 hostels) × brightness 80–100 % × pane falloff × interior cell (converted models; not on the Low tier) |
| 2 entrance / facade | lanterns, canopy lamps, name boards, string lights | accommodation: on with its first window, all night; venues: until closing | warm colour at 100 %, `EntranceIntensity` |
| 3 light pool | flat disc 2 cm above the ground snow, snow albedo, the lantern's seed | as its lantern | warm × `PoolStrength` × (1 − r²)², faded out between 40 m (the closest game camera) and 54 m, before the Small apartment's LOD0 → LOD1 switch at about 55 m; while unlit or beyond the band its vertices collapse in every pass, so the disc never shows by day or in previews |
| 4 neon | neon strips | valley dancings only, as kind 2 | the part's own swatch colour |

The impostor mask bake keeps kind 1 only. **Interior atlas:** `Content/Textures/InteriorAtlas.png`, 512 × 512, 4 × 2 cells of 128 × 256, generated by `art/blender/interior_atlas.py` (rooms in the top row: curtains, ceiling lamp over a table, picture, shelf with lamp; busy cells below: bar, silhouettes, crowded table, and the dance floor only on dancings), imported linear and clamped (`InteriorAtlasImport`), sampled with the mip capped at 4 so cells don't bleed, and referenced by `NightLightSettings`.

`NightLightVillageTests` renders 200 lit converted apartments under the daylight and night-light presenters on the shared `ModelVillageBenchmark` harness and writes the numbers to `Builds/TestResults/night-lights-village.txt` and the pictures to `Builds/Review/night-lights/`. Measured in the editor in batch mode, December 2026 (RTX 1000 Ada laptop, Medium; GPU time is noisy):

| Time | Sun | Real-time lights | Draw calls | Set-pass | GPU-synced ms | Lit pixels (1280 × 720) |
| --- | --- | --- | --- | --- | --- | --- |
| 12:00, 21 December | 20.3° | 1 | 1287 | 19 | 14.77 | 3 |
| 17:30, 21 December | −7.3° | 1 | 535 | 15 | 8.26 | 5567 |
| 20:30, 1 November | −33.7° | 1 | 535 | 15 | 5.65 | 5567 |
| 01:00, 2 November | −56.9° | 1 | 535 | 15 | 7.30 | 1457 |
| 20:30 with the lights forced off | −33.7° | 1 | 535 | 15 | 6.07 | 0 |

Night draws fewer calls than noon only because the sun stops casting shadows after dark; lit and unlit frames at 20:30 draw the same calls, and the night look costs no measurable GPU time at 20:30. The presenter update costs well under a microsecond with 0 or 200 lit buildings (`NightLightPresenterTests`). Over a night fast-forward each window only fades out, by at most 0.21 per 30-second step (`NightLightRulesTests`). The night review renders of the converted apartments are `docs/look-and-feel/apartment_night_*.png` (`ApartmentNightReviewRenders`, Slow).

### Detail material

Models converted to the detail recipe of [look-and-feel.md](look-and-feel.md) §8 (game-art-detail-foundation) render with one shared material, `Content/Materials/MogulPaletteDetail.mat` on the shader `Mogul/PaletteDetail`; their roofs use `BuildingRoofDetail_<None|Light|Moderate|Heavy>.mat` on `Mogul/SnowLitDetail` (the snow-roof shader with the same detail surface under the snow). Unconverted models keep `Mogul/Palette` and the `BuildingRoof_<level>` materials until they are converted.

Channel layout of a converted mesh (design D1):

| Channel | Holds | Written by |
| --- | --- | --- |
| UV set 0 (`TEXCOORD0`, `UVMap`) | Palette swatch, as before | `finish` |
| UV set 1 (`TEXCOORD1`, `Detail`) | Detail coordinates in metres, planar on the face's dominant axis | `finish` (`detail_uv`) |
| UV set 2 (`TEXCOORD2`, `NightLight`) and UV set 3 (`TEXCOORD3`, `NightPane`) | Night data: `.x` the part seed (0 = never lit), `.y` kind + 0.5 + warmth lean; the pane (u, v) of windows and light pools ([Night lights](#night-lights)) | `tag_glazing` from the kit's night face attributes |
| Vertex colour `AO`, R | Baked ambient occlusion, linear float (1 = open) | `bake_ao` |
| Vertex colour `AO`, G | Detail kind, `kind / 255` (0 = plain, 9 = snow; 16 and up read as plain) | `finish` |

All of these live in `art/blender/mogul_blender.py`; `art/blender/test/detail_sample.py` is the worked example of a converted model script (kit → `finish` → `split_snow` → `bake_ao` → `review_kit.review` → `export_fbx`).

The detail atlas is a Texture2DArray of 16 slices, one per kind (`Content/Textures/DetailAtlas.png`: tint in R, smoothness in G; `DetailAtlasNormal.png`: tangent-space normal), both imported as 4 × 4 flipbooks with mipmaps. The tile size per kind lives in a constant table in `MogulDetail.hlsl`, kept equal to `DetailKinds.asset` by `DetailShaderTests`. The tangent frame for the normal map is built in the shader from the same planar rule as the Detail coordinates, so meshes import without tangents. Blender's axes map to Unity's mesh axes as (x, y, z) → (x, z, y); do not turn a mesh after `finish` or its Detail coordinates no longer match the frame.

On import, `ModelImport` scans the FBX for the Blender material names `MogulDetail_<kind>` and `MogulDetailRoof`. Only models that use them get remapped (every `MogulDetail_<kind>` to `MogulPaletteDetail`, `MogulDetailRoof` to `BuildingRoofDetail_Moderate`) and import without tangents; every other model keeps its materials, tangents and `.meta` unchanged. Models in `Content/Models/Test/` import readable for the tests.

The Low quality level sets the global keyword `_MOGUL_DETAIL_LOW` (`DetailQuality`, which follows the active level): the detail shaders then skip the normal and smoothness samples and keep palette, detail tint and AO. Medium and up sample everything.

`DetailVillageBenchmarkTests` (category `Slow`) runs `ModelVillageBenchmark` on 200 copies of the test model `DetailSample` on `Mogul/PaletteDetail`, with the Low switch on, and with the same model swapped to `Mogul/Palette`, at noon and 20:30, interleaved over two rounds (the best round counts). It writes `Builds/TestResults/detail-sample-compare.txt`. Measured in the editor in batch mode on Medium, Direct3D 12, a laptop RTX 1000 Ada, 1280 × 720, December 2026 (GPU-synced: the render plus a one-pixel read-back after a drained queue, since GPU recorders report nothing in batch mode; under the SRP batcher the batch counter reads 0, so draw calls and set-pass calls are the numbers to compare):

| Variant | Time | Draw calls | Set-pass calls | CPU render | GPU-synced frame |
| --- | --- | --- | --- | --- | --- |
| `Mogul/PaletteDetail` | 12:00 | 4406 | 23 | 1.82 ms | 2.36 ms |
| `Mogul/PaletteDetail`, Low switch | 12:00 | 4406 | 23 | 1.84 ms | 2.38 ms |
| `Mogul/Palette` | 12:00 | 4406 | 23 | 1.73 ms | 2.35 ms |
| `Mogul/PaletteDetail` | 20:30 | 1815 | 17 | 1.24 ms | 1.73 ms |
| `Mogul/PaletteDetail`, Low switch | 20:30 | 1815 | 17 | 1.22 ms | 1.70 ms |
| `Mogul/Palette` | 20:30 | 1815 | 17 | 1.24 ms | 1.74 ms |

The detail material adds no draw calls or set-pass calls, and its GPU cost is within the noise of the palette material, well inside the 4 ms budget for terrain, trees and buildings. The normal map therefore stays on for Medium; only Low drops it. Single runs swing (one first run read 7.9 ms for the detail village from GPU clock changes), which is why the test interleaves rounds. Every converted model reuses `ModelVillageBenchmark` with its own prefab.

### Hotel assembly

Hotels are not prefabs: `HotelAssembler` merges the kit pieces of `HotelKitSet` (`Content/Prefabs/Buildings/Hotels/HotelKitSet.asset`, built by `Mogul > Hotels > Build kit set` or `-executeMethod Mogul.Editor.Buildings.HotelContent.BuildKitSetBatch`) into one body mesh per LOD (submesh 0 `MogulPaletteDetail`, submesh 1 the `BuildingRoofDetail_<level>` roof the view swaps per snow level, 32-bit indices) and one Heavy snow mesh per LOD (`SnowCap` on the roof plus `SnowBank` at the foot of the walls). It carries every channel of the table above and shifts each piece's night seed by its placement, so repeated floors light differently. The `Guest` piece per module and floor is `Guest`, `GuestB` or `GuestC`, picked by `HotelAssembler.GuestVariants` from `FacadeSeed` (the layout and the stored position), never the same on two neighbouring floors; above LOD0 `HotelKitSet` maps B and C to `Guest`. LOD2 is generated per module (walls box, roof prism and window columns on the glass cell, at most 64 triangles). `HotelStreetBenchmarkTests` (category `Slow`) measures a street of 10 widest Medium and 2 widest Large hotels: 3.71 ms at 12:00 and 2.01 ms at 21:00 GPU-synced on the Medium tier, within the 4 ms buildings budget.

### Saving

A save takes its snapshot on the main thread and does everything else on a worker (game-save-game design §6). `SaveProfilingTests` builds an MVP-size resort on the base map (6 tow lifts, 3 flattens, 2 minutes of play) and writes the numbers to `Builds/TestResults/save-profile.txt`. Measured in the editor in batch mode, December 2026:

| Step | Measured | Budget |
| --- | --- | --- |
| Snapshot (`Capture` plus map, snow and camera view) | 0.16 ms mean, 0.22 ms worst | 8 ms |
| The `Save()` call on the main thread | 0.24 ms | snapshot + 2 ms |
| Worst frame while the worker writes | 0.72 ms (2.22 ms before the save) | +16 ms |
| File size | 5.7 KB (Brotli) | — |

The reference save of `SaveSizeTests` (three T-bars and one 40 m flatten on the test slope) is 50.5 KB of JSON, 2.1 KB with Deflate and 1.7 KB with Brotli, far under the 100 KB target.

### Catalogue maps

Every catalogue map (game-play-map-selection) must keep terrain and objects within the 4 ms budget from its start view at 1080p Medium on the reference laptop, and load no more than 25 % slower than the base map. `MapMeasurements.MeasureFromCommandLine` (batch mode, without `-nographics`) loads each map through `BaseMapLoader` as a game does, counts what its start view draws, times a 1080p render of the start view's terrain tiles and backdrop, and writes `Builds/TestResults/map-measurements.txt`. Measured on the development laptop (RTX 1000 Ada laptop GPU, i7-14700HX) in batch mode, December 2026:

| Map | Load (cold / warm) | Trees, rocks, small cover | Trees drawn from the start view (LOD1 / LOD2) | Terrain + backdrop render, 1080p | Committed files |
| --- | --- | --- | --- | --- | --- |
| `base` (Mogul Valley) | 0.24 s / 0.20 s | 54,707 · 2,033 · 24,828 | 6,829 / 2,459 | 1.8 ms | 42.8 MB |
| `low-range` (Pinewood Hills) | 0.21 s / 0.20 s | 60,505 · 2,573 · 28,609 | 5,928 / 1,848 | 1.8 ms | 42.9 MB |
| `glacier-range` (Glacier Crown) | 0.16 s / 0.16 s | 32,753 · 3,495 · 16,731 | 5,935 / 1,594 | 1.7 ms | 41.8 MB |

All three have the same terrain (2 × 2 tiles, 4.2 million height samples) and backdrop (10,240 triangles). Both new maps load as fast as the base map or faster, and draw fewer trees from their start view than the base map does (the low range has more trees in all, but its forest sits lower and further from the start view), so they need no tuning of tree density or backdrop resolution. The render time covers terrain and backdrop only: trees are drawn with instanced draws that, without a player loop, queue up in batch mode and slow every later render (a repeat of the base map at the end of the run took 5.4 ms for that reason), so they are counted, not timed. The new maps add 84.7 MB of committed files to the repository (Git LFS for tiles, heights, small cover, snow mask, backdrop and preview).

**Still for a human:** the GPU time of terrain, trees, rocks and shacks from each map's start view on the reference laptop at 1080p Medium (the budget is 4 ms), taken with the performance overlay or the Profiler in a development build. The development laptop's GPU is much faster than the reference laptop's, so the numbers above only compare the maps with each other.

## 11. Testing

- **Edit-mode tests** cover the simulation, which needs no scene: the solar calculation against the table in [seasons.md](seasons.md) §3, lift capacity formulas ([lifts.md](lifts.md) §3), piste colours from steepness ([slopes.md](slopes.md) §3), route planning and network validation ([simulator.md](simulator.md) §7–8), value-for-money decisions ([financial.md](financial.md) §7) and determinism (same seed → same result).
- **Play-mode tests** cover the build flows (place a lift, draw a slope, Confirm), saving and loading, and a smoke test that runs a few game days.
- **Headless balancing runs:** a batch-mode command runs a whole season without rendering and writes statistics, for tuning the economy, weather and visitor numbers.

### Compiling and running tests quickly

Every Unity batch-mode call starts a whole editor (about a minute before anything runs) and locks the project folder, so only one Unity instance can use a project at a time. Two scripts in `tools/unity/` keep that cost down. Both take the project folder (`game`, or `worktrees/<change>/game`) and print only what matters: errors, totals and failures.

| Script | What it does | Typical time |
| --- | --- | --- |
| `pwsh tools/unity/compile.ps1 -Project <game>` | `dotnet build` of Unity's generated `game.sln`, without starting Unity and without the project lock. Keeps the generated `.csproj` file lists current (new and deleted `.cs` files, mapped to their assembly through the nearest `.asmdef`); generates the solution with Unity only when there is none. Lists new `.cs` files that have no `.meta` yet. | 2–10 s; 20–30 s from scratch |
| `pwsh tools/unity/test.ps1 -Project <game> -Platform PlayMode -Filter 'A|B' -Shards N` | Runs the test classes `A` and `B` (or every class of the platform when `-Filter` is empty) in batch mode. With `-Shards N`, splits the classes into N groups of about equal run time (each class's duration from the previous result files in `Logs/`; classes without one are estimated from their test count) and runs them at the same time: one in the project, the others in mirrors under `worktrees/.shards/` (Assets, Packages, ProjectSettings and Library, copied with `robocopy /MIR`, uncommitted changes included). A mirror first imports, compiles and reimports its scripts (`Mogul.Editor.Testing.TestShardWarmup`; without it, scene tests fail in a mirror), one mirror at a time, while shard 0 already runs; a mirror that fails most of its tests is rerun in the project. Mirrors also copy the repository around the project (`docs`, `design-system`, `art`, `.gitattributes`), which docs, token and LFS tests read. After a sharded run, the classes with failures (up to 10) run once more, alone: wall-clock budgets (performance tests) can miss under the load of parallel instances, and a test that passes alone is reported as load-sensitive, not failed. `-DryRun` prints the split without starting Unity. | a single class: under a minute; the full suites: see below |

How to use them while implementing a change:

1. **New worktree:** seed its `Library/` from the default repository folder (the `git-workflow` skill, Apply step 2). A fresh import takes many minutes; a copy takes seconds.
2. **After each task:** `compile.ps1`. It replaces a Unity compile and can run while Unity is busy elsewhere. Run builds of one worktree one at a time (they share `obj/`).
3. **Test risky tasks right away**, not only at the end: a task that changes layout, styles, the HUD or shared UI runs the one or two test classes that guard it (for example `HudLayoutTests` after a USS change) with `test.ps1 -Filter`. Finding a layout regression at the end costs a full extra round.
4. **At the end:** the full suites, PlayMode split over shards (`-Shards 4`; this machine has 28 cores and 64 GB, and every shard is one Unity instance of 2–4 GB). Measured on this machine (December 2026): EditMode, 4,385 tests, about 23 minutes of test time; PlayMode, 980 tests, about 19 minutes. One after the other that is over 40 minutes; in 4 balanced shards each suite should take about 7–9 minutes (estimated from the measured class times, not yet timed end to end), including Unity's start-up of about a minute and the mirrors' warm-up. Then rerun only the failing classes.
5. **Before committing new `.cs` files,** let Unity import them once (any test run does), so their `.meta` files exist; `compile.ps1` lists the ones still missing.

Work that needs no Unity can run at the same time as a test run: reviews (`mogul-design-critic`, code review), documentation and design-system work. Hand such independent parts of a change to sub-agents. Give each one a fixed set of files, no git writes and no Unity or `dotnet` runs (the orchestrating agent compiles, tests and commits), so parallel agents don't collide on the index, `obj/` or the Unity project lock.

## 12. Building

### Build profiles

Unity 6 uses **Build Profiles** (File > Build Profiles). One profile per target is committed in `game/Assets/Settings/Build Profiles/`; they use the global scene list (`MainMenu`, `Game`):

| Profile | Platform | Notes |
| --- | --- | --- |
| `Windows` | Windows, x64 | IL2CPP |
| `macOS` | macOS, Apple Silicon and Intel | IL2CPP; signing and notarization for release |
| `Linux` | Linux, x64 | IL2CPP |
| `Development` | Current platform | Development build, profiler connection, script debugging |
| Later: `Android`, `iOS` | Mobile | Touch-only test builds |

### Command-line builds

Builds run from a script, so they can run on a build server:

```
Unity -batchmode -quit -projectPath game -buildTarget Win64 \
      -executeMethod Mogul.Editor.Build.BuildWindows -logFile build-windows.log
```

- `Mogul.Editor.Build` holds one method per profile. Each sets the version number from the Git tag, builds to `Builds/<platform>/`, and fails the build on errors.
- Tests run before every build in the same batch mode (`-runTests`).
- A build server (Unity Build Automation, or GitHub Actions with a Unity runner image) builds every merge to `main` for Windows, macOS and Linux, and keeps the logs and Build Analysis reports.

### Versioning

- The game version follows `major.minor.patch` and comes from Git tags.
- Save files carry the format version they were written with (`SaveFormat.Current`, 49; version 2 added service buildings, version 3 ski gardens and ski schools, version 4 the game calendar, version 5 lift pass prices and the running-cost accrual in the economy, version 6 lift conditions, mechanics and the `lift-breakdowns` random stream, version 7 the reputation with its 7-night ring and the low-appeal counters, version 8 build dates, hotels, venues and accommodation options, version 9 slopes and slope zones, version 10 parking lots, hotel and venue positions and the visitor simulation (visitors, groups, queues, the price book, refusals, income, stuck places and the `visitor-generator` and `visitor-agents` random streams), version 11 the season opening (open, opening day, first-week guarantee days left, announced), version 12 the player's open-to-public switch and the last day the visitor generator ran (an older save loads open only if it already was), version 13 each rider's lift and carrier and the visitors' motion clock, without the old boarding credit (an older save's riders are put on the nearest free carrier on the up side at or behind their place, else at the lift's top station; carrier rider counts are rebuilt from the riders), version 14 the lifts' wait statistics (peak wait today, long-queue spell start and warning per lift, the current and previous day's measured waits) and each visitor's queue time (an older save loads with empty statistics), version 15 research (budget preset, active project, queue, points per project, unassigned points, inventions, the lack-of-money pause and the month and season spending; an older save loads with research at None and nothing invented, and lifts it already has stay built), version 16 the progression (the revealed areas, the best daily skier count, the current day's riders so far and the areas whose ready notification was sent; an older save loads with only the start area revealed), version 17 the weather (the weather seed and the Top and Valley snow depths; an older save loads with the fixed seed `0x77656174` and 114 cm / 64 cm), version 18 the retail buildings (ski rentals and sports shops with design, position, rotation and floor height; an older save loads with none), version 19 the gondolas (type, stations, mid-station, towers, occupied ground, drive state and set speed, cabin colour, swing and riders per cabin; an older save loads with none), version 20 the cable cars (type, platforms, towers, occupied ground, running state, line and trip speed, phase, trip number and time in the trip cycle, the stop ramp, swing and riders per cabin) and the first-summit-lift flag (an older save loads with none and the flag worked out from its lifts); version 21 the chalets, guesthouses and hostels (design, position, rotation, floor height and poles) and each stay group's budget (an older save loads with no lodging, and its stay groups get a budget from their accommodation's mix, derived from the group id); the set speed of detachable lifts was already saved as the drive's target speed), version 22 each lift's fitted upgrades and kept name and the lift works with their phase, work time left and a replacement's stored plan (an older save gets no upgrades and no works, except Weather covers fitted to detachables that had covers), version 23 the lift certificates (state and expiry, the booked inspection, findings and required work with its done flag, the last 5 inspections, the breakdown times of the last 90 game days, the open breakdown's incident state, the reminder year and the `lift-inspections` random stream; an older save loads with every lift certified until the 31 October that ends the season year of the save, no booking and an empty history), version 24 the finance records (the period totals per category and structure for today, this month and the season year, the closing balance of every day of the season year, monthly results with the earlier seasons' months, today's rides per lift and the running-cost remainder of every structure part; an older save loads with empty records on its season year and its single running-cost remainder as a resort-wide part), version 25 each visitor's patience, mood, latest five thoughts and spending today and this stay (an older save loads with a patience drawn from the visitor id, the start mood for the visitor's kind, no thoughts and no spending; day-visitor groups get the standard budget), version 26 each visitor's skill points and lesson state (lesson type, refused, booked day and school, slot and phase), the lesson prices, sessions with their groups, the day's lesson figures per school and the lesson warnings, and the ski school income (an older save loads with points at the middle of each visitor's level band, lesson types drawn from the visitor seed, default prices and no sessions), version 27 the guest amenities (pass offices, locker rooms and toilet blocks with design, position, rotation and floor height), each visitor's pass cover, comfort, toilet and sales-point state and locker, the pass and toilet lines, the figures and queue warnings per sales point, the toilet visits, the locker price and the lift-pass income per sales point and locker income (an older save loads with no amenities, full comfort and every visitor's passes covering their stay), version 28 each visitor's day ratings, last rated day and visit tally, the day ratings recorded since the last night and the latest 200 guest reviews (an older save loads with an empty review feed, no ratings and empty tallies), version 29 the tenths of a game second the calendar carries between steps (an older save loads with none), version 30 the switched-on research projects instead of the active project and queue (an older save loads with its active project and its available queued projects switched on), version 31 the milestones (per milestone id the completed and claimed game time, the next notification id, and the daily visitor count with today's visitor ids; an older save loads with nothing completed, and one evaluation after the restore completes what it already meets), version 32 piste grooming (per slope the build day, grooming switch, last groomed night and end of the last grooming, the kind of every converted groomer and the night run in progress; an older save loads with grooming on, unknown build dates, every slope last groomed on the loaded date and standard groomers), version 33 the lift-pass price periods and season passes (the peak, standard and low percentages, this season's season pass sale with its day, number and price, the passes sold per pass type today and this season, and each visitor's season-holder flag; an older save loads with 100 % in every period, the default season pass price, no holders, no counts and this season's sale still to come), version 34 the bank (the loans with kind, amount, rate, payments total and left, monthly payment, remaining principal and payout date, the days below zero, the bankruptcy warning's days left, the debt notifications already raised in the current episode, the complete months and the collateral register with the build cost per structure and the land paid; an older save loads with no loans, a count of 0, a normal status and each standing structure at its current price-list price plus the land price of its bought areas), version 35 the infrastructure (the player roads with their points, each parking lot's size, the cars with group, lot, bay, state and distance along their route, the bus stops with position, rotation and road point, the shuttle lines with their stops, passengers today and waiting visitors, and every bus with its place on the loop, dwell, stop, phase and riders; an older save loads with 40 × 25 m lots, a free straight road to each lot the road rules allow, one Warning with Show me for each lot that stays unconnected and a car parked in a bay for every day visitor group already there), version 36 the main road and its cars (each car's model, colour, entry and exit end and the driving-through state, the day visitors turned away today, the days the "No parking lot" and "Parking full" warnings were last raised and whether the old valley road stub stays; an older save loads with the main road, the stub kept only where a player road or lot uses it, and each car's model and colour drawn from its group), version 37 the parking lot upgrade (each lot's type, the parking fee, the fee drive-ons today per lot and resort-wide, the day the "Parking too expensive" warning was last raised and the turning-away car state; an older lot gets the type its size fits, Large parking lot when a side is over 60 m, and an older save the default fee), version 38 the statistics history (today so far, the day entries of the current season year, the weekly entries and per-lift and per-slope totals of up to 10 earlier season years, with complaint kinds by name; an older save loads with empty history and today starting at the load moment), version 39 demolition and moving (the build value of every structure, the slopes still emptying for demolition and the next id of every structure list, so a freed id is never given out again; lifts emptying for demolition are saved as lift works and a moved building's new spot was already saved; an older save loads with no build values, using today's price list, and nothing emptying), version 40 food and drink (each venue's rotation and floor height, its guests inside and income today and this season, the slopeside venues' party state and each visitor's venue plan, party stop and leaving time; an older save loads its venues where they were, unrotated, with no guests and no income, the legacy Après-ski dancing included), version 41 the lifts emptying after closing (an older save loads with none emptying and the lift hours decide whether each lift runs), version 42 each slope's last night grooming result and the lanes of a slope shared by several groomers in the night run in progress (an older save loads with no result, except slopes missed for lack of a driver, which load with "no driver", and every leg on its own), version 43 the host slope and distance along its run of every junction zone (an older save loads with no junction zones), version 44 the lifts closed by the player (an older save loads with no lift closed), version 45 the last grooming run report, the night run in progress's candidate order and the slope and reason pairs notified for a first grooming failure (an older save loads with no report and nothing notified; a run in progress then closes without a report), version 46 the ski patrol (patrollers with station, spot, activity, claimed rescue, patient, position, heading and time left; open rescues with alarm time, valley and warned flags; today's rescue and per-medical-centre statistics and the rescues pending for the nightly reputation penalty), each visitor's injury, pending injury and its point, slope, medical centre and treatment end, each group's early end of stay, today's injury counts and the `visitor-injuries` random stream (an older save loads with no patrol, rescues, patients or injuries), version 47 each hotel's shape, sections per wing, rotation and floor altitude (an older hotel loads Straight, rotated 0°, with the sections its rooms give split as evenly as possible over the wings, the extra one on the right, and its saved rooms kept), version 48 the game's achievement state (whether the game is eligible for achievements, and this season's breakdowns, the loans repaid and the ski-patrol treatments; an older save loads eligible with zero counts), version 49 the game setup (mode, difficulty preset, the level of each of the five difficulty values and the numbers they resolved to, and a scenario's id, name, deadline, last goal values and outcome; the header gains the mode and the scenario name; an older save loads as Career on Normal) and the game version in their header. On load, `Migrations` (an ordered list of `JObject` steps, one per version after the first) upgrades an older body step by step before it becomes records. A save with a newer format version is refused, and the message names the game version that wrote it. Every format version ships a fixture, `Tests/Simulation.Tests/Saving/Fixtures/vN.mgl`, and a test loads all of them; `Fixtures/Refused/` holds a damaged file, a version-99 file and a save of another map. A fixture is never rewritten once shipped.

## 13. First milestones

The MVP (game plan §15) built in this order:

1. **Project skeleton:** Unity 6.6 project in `game/`, settings, packages, assemblies, Git LFS, the UI token generator, an empty scene with the camera rig and touch controls.
2. **Terrain and time:** one mountain with a gentle base ([slopes.md](slopes.md) §2), the clock and calendar, the sun moving across the sky, simple weather.
3. **Slope creator:** draw, clear, smooth, preview cost, Confirm; colours from steepness.
4. **Drag lift:** base station → poles → end station, validity checks, carriers moving.
5. **Visitors:** day visitors arriving, queueing, riding, skiing their level, leaving.
6. **Money and notifications:** passes with value-for-money, upkeep, network checks, the price monitor.
7. **Tutorial, saving, one area unlock and one research item.**

## 14. Open questions

- Should the project move to Unity's Entities (ECS) once resorts reach tens of thousands of visitors, or will Jobs and Burst over plain arrays be enough?
- ~~Should terrain come from real elevation data imported into Unity Terrain, or from hand-made heightmaps?~~ Decided: a seeded generator in the editor writes the base map, and the output is committed (game plan §16, §7 above).
- Which build server: Unity Build Automation or GitHub Actions?
- Should 6.6's new content directories be used for loading maps and assets, or Addressables?
