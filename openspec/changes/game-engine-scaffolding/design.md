# Design

## Context

The repository holds only design documents. `docs/engine.md` already fixes the engine (Unity 6.6, URP), settings (§3), packages (§4), folder and assembly layout (§5), architecture rules (§6, no static singletons, ready for no domain reload), UI approach (§8, UI Toolkit with generated token USS) and build approach (§12). This design does not re-decide those; it covers the gaps they leave for this change: how the app boots, where shell code lives, how theming and settings work at run time, and how the token generator and builds are wired.

Constraints found while inspecting the workspace:

- **Unity is not installed on this machine** (no editor under `C:\Program Files\Unity\Hub\Editor`). Creating the project from the Universal 3D template and all in-editor verification need Unity Hub + 6.6 installed first. Git LFS 3.8.1 is installed.
- The design system lives in `design-system/mogul-design.md`; `docs/engine.md` §8 mentions a "published `tokens.json`" that does not yet exist in the repo.

## Goals / Non-Goals

**Goals:**
- A project that opens cleanly, compiles, passes its tests in batch mode and builds for Windows, macOS and Linux from the command line.
- An app shell (boot, scene flow, settings, theming) that later features plug into without rework: the Game scene becomes the home of the camera rig, terrain and simulation runner.
- Every rule in the specs guarded by an automated test where practical.

**Non-Goals:**
- Reusable component library (title-bar panel, HUD counter, build tile). Only the controls the menu and settings need, styled from tokens.
- Any simulation code. `Mogul.Simulation` exists with its asmdef and one placeholder type so the boundary test has something to check.
- CI pipeline; the build entry points are CI-ready but no workflow is added.

## Decisions

### 1. Project creation through Unity Hub, everything else as files

Create `game/` from the **Universal 3D** template in Unity Hub (`docs/engine.md` §2), then commit it. All later setup (settings, manifest, asmdefs, scripts, UXML/USS) is authored as files and verified by opening the editor.
*Alternative:* hand-writing `ProjectSettings/*.asset` from scratch. Rejected: dozens of version-specific YAML files, easy to get subtly wrong; the template gives a correct URP setup with quality tiers.

### 2. Two scenes, boot without a bootstrap scene

Build scene list: `MainMenu` (index 0), `Game` (index 1), both under `Assets/Mogul/Content/Scenes/`. App-wide services are created by an `AppRoot` object spawned from a `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` hook and kept with `DontDestroyOnLoad`. It loads settings, applies display mode, and exposes the settings and theme services to scene controllers.
*Why:* it works whether play starts from `MainMenu` or `Game` in the editor, and settings are applied before the first frame of any scene, which the "no Day flash" scenario requires.
*Alternative:* a `Boot` scene at index 0. Rejected: an extra scene to keep in sync and pressing Play in `Game` would skip it.
Unity 7 readiness: `AppRoot` holds its services as instance fields. The only static is the instance reference, reset in a `SubsystemRegistration` hook.

### 3. Shell code lives in `Mogul.UI`

Settings, theme, scene navigation and the menu controllers go in `Mogul.UI` (`UI/Shell/`, `UI/Settings/`, `UI/MainMenu/`). No new assembly is added, so the §5 layout stays as documented. The settings model (`GameSettings` record, allowed values, defaults, validation, JSON mapping) is plain C# with no `UnityEngine` calls, so it is covered by fast edit-mode tests; Unity-facing pieces (`Screen.fullScreenMode`, file IO path, `PanelSettings`) sit behind small classes that wrap it.

### 4. Settings stored as a versioned JSON file

`Application.persistentDataPath/settings.json`, serialized with Newtonsoft (`{ "version": 1, "theme": "day", "displayMode": "fullscreen", "uiScale": 100 }`). Written on every change via write-to-temp-then-replace, so a crash never leaves a half-written file. Each field is validated independently; unknown or missing values fall back to that field's default.
*Alternative:* `PlayerPrefs`. Rejected: stored in the Windows registry / plist, not inspectable or versionable, and the save system will use JSON files anyway (engine.md §7).
The storage path is injectable so play-mode tests use a temp directory.

### 5. Theming by root class on each document

The generator writes `UI/Tokens/mogul-tokens.uss` with Day values on `:root` and Night overrides under `.theme-night`. `ThemeService` adds or removes `theme-night` on the root `VisualElement` of every registered `UIDocument` and raises a change event; USS variables inherit, so all children update in the same frame.
*Alternative:* swapping two stylesheets. Rejected: re-resolves all styles and requires every document to know both sheets.

### 6. UI scale through a runtime `PanelSettings` copy

One `PanelSettings` asset (Scale With Screen Size, reference 1920×1080, match 0.5). At boot `AppRoot` clones it and assigns the clone to every `UIDocument`; UI scale sets the clone's reference resolution to `1920×1080 / scale`. Safe area is applied by a root container that pads itself to `Screen.safeArea` on geometry change.
*Why the clone:* changing the asset itself at run time in the editor would write the change back into the project file.

### 7. Tokens: `tokens.json` as the generator's input, cross-checked against the Markdown

Add `design-system/tokens.json` (colour Day/Night, spacing, radius, shadow, sizes, font families) matching `mogul-design.md`. An editor menu item **Mogul ▸ Generate UI tokens** writes the USS with keys sorted and fixed formatting (stable output). Edit-mode tests (a) parse the colour, spacing, radius and size tables in `mogul-design.md` and compare them to `tokens.json`, and (b) regenerate in memory and compare to the committed USS, so drift in either direction fails a test.
*Alternative:* parse the Markdown directly. Rejected as the generator input because tables are for people; but parsing it in a test is cheap and guards the "matches the design system" requirement.

### 8. Fonts

Barlow (400, 500, 600) and Barlow Condensed (600, 700, 800) TTFs from Google Fonts, with `OFL.txt`, in `Content/Fonts/`, imported as UI Toolkit font assets. Committed through LFS. Title style uses Barlow Condensed 800 in capitals.

### 9. Menu behaviour seams

- `ISaveCatalog.HasAnySave` decides Continue; this change ships `EmptySaveCatalog` (always false). The save system later replaces it without touching the menu.
- `IPlatformInfo.SupportsQuit` (false on Android/iOS) decides whether Quit is built into the menu; tests inject a fake to cover the mobile scenario on desktop.
- Quit calls `Application.Quit()`; in the editor it exits play mode.
- Navigation uses UI Toolkit's navigation events (`NavigationMoveEvent`, `NavigationSubmitEvent`, `NavigationCancelEvent`) driven by the Input System UI module, so arrows, Enter, Escape and a controller work without custom key handling. Disabled Continue is `SetEnabled(false)` and therefore skipped by focus navigation.
- Scene changes go through one `SceneNavigator` using `SceneManager.LoadSceneAsync` with scene-name constants.

### 10. Assembly boundary enforcement

asmdef `references` encode the allowed graph from engine.md §5; `Mogul.Editor` is Editor-platform only. An edit-mode test parses every `Mogul.*.asmdef` and fails on any reference outside its allowed set, and reflects over `Mogul.Simulation` to fail if any type derives from `UnityEngine.Object`. `noEngineReferences` is **not** used on Simulation because `Unity.Collections` types (`NativeArray`, `Allocator`) live in `UnityEngine.CoreModule`.

### 11. Builds via Build Profiles

Commit Build Profiles `Windows`, `macOS`, `Linux`, `Development` (engine.md §12). `Mogul.Editor.Build.BuildWindows/BuildMacOS/BuildLinux` load the matching profile and call `BuildPipeline.BuildPlayer(BuildPlayerWithProfileOptions)` to `<repo>/Builds/<platform>/`. Version comes from `git describe --tags --abbrev=0` (fallback `0.0.0-dev`); it is set on `PlayerSettings.bundleVersion` for the build and restored in a `finally` block so builds do not dirty `ProjectSettings`. Any error → `EditorApplication.Exit(1)`.

### 12. Repository files

Root `.gitignore` with Unity patterns scoped to `game/` plus `/Builds/`; root `.gitattributes` with LFS patterns (`*.png *.psd *.tga *.exr *.fbx *.blend *.wav *.ogg *.ttf *.otf`) and `merge=unityyamlmerge` for `*.unity *.prefab *.asset`. The merge driver itself is per-machine git config, documented in `game/README.md` along with the setup steps.

## Risks / Trade-offs

- [Unity not installed; template output varies by patch] → First task is installing 6.6 and creating the project; record the exact `6000.6.x` and commit `ProjectVersion.txt` immediately.
- [UI Toolkit may not support `box-shadow` in this version] → Emit `--shadow-panel` tokens anyway; if unsupported, panels use a soft 9-slice shadow sprite tinted from the token, decided while building the settings panel.
- [Fullscreen default surprises players on first launch with odd monitors] → Display mode can be changed from Settings on the main menu, the first screen; accepted per spec.
- [Tests that parse `mogul-design.md` break when the doc's table layout changes] → Parser reads only rows of the form ``| `token` | value | ...``; failures point at the doc, which is the intent.
- [Committed Build Profiles reference platform modules not installed on every machine] → Build entry points check `BuildPipeline.IsBuildTargetSupported` and exit with a clear message.
- [LFS added after files exist would need history rewrite] → `.gitattributes` is committed before the first binary asset (fonts).

## Migration Plan

Greenfield, no migration. Rollback is reverting the change's commits; nothing outside `game/`, `design-system/tokens.json`, `.gitignore`, `.gitattributes` and small `docs/engine.md` corrections is touched.

## Open Questions

- Exact `6000.6.x` patch and package versions: whatever is current when the project is created; recorded in the repo.
- Whether to keep the menu background a flat `surface-100` or add a still mountain illustration later (pure visual, no spec impact).
