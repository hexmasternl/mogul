# Tasks

## 1. Repository and project creation

- [x] 1.1 Add root `.gitignore` (Unity patterns scoped to `game/`, plus `/Builds/`) and `.gitattributes` (LFS patterns and `merge=unityyamlmerge` for `*.unity *.prefab *.asset`) per design §12; verify with `git check-attr -a game/x.ttf game/x.unity` showing `filter: lfs` and `merge: unityyamlmerge`
- [ ] 1.2 (Manual, needs the user) Install Unity Hub and the latest Unity 6.6 (`6000.6.x`) with Windows, Mac and Linux Build Support (IL2CPP); verify the editor appears in Unity Hub's Installs list
- [x] 1.3 (Manual, needs the user) Create the project `Mogul` from the Universal 3D template at `game/`; verify `game/ProjectSettings/ProjectVersion.txt` exists with a `6000.6.x` version, and remove template sample content (sample scene, readme assets)
- [x] 1.4 Apply project settings from `docs/engine.md` §3 (Linear colour, Input System only, Force Text, Visible Meta Files, no domain reload on Enter Play Mode, resizable window, URP Low/Medium/High tiers, IL2CPP for player, .NET Standard 2.1); verify by reopening the editor with no upgrade prompt and `git status` clean after import
- [x] 1.5 Pin package versions in `game/Packages/manifest.json` for URP, Input System, Cinemachine, Splines, Burst, Collections, Mathematics, Test Framework and Newtonsoft Json, and remove template packages not in engine.md §4; verify the project compiles and every listed package has an exact version
- [x] 1.6 Write `game/README.md` with setup steps (Unity version, Git LFS, the per-machine UnityYAMLMerge `git config` commands for Windows/macOS/Linux, how to run tests and builds); verify the merge driver commands work by running them locally and checking `git config --get merge.unityyamlmerge.driver`

## 2. Folder layout and assemblies

- [x] 2.1 Create the `Assets/Mogul/` folder tree from engine.md §5 and asmdefs `Mogul.Simulation`, `Mogul.Presentation`, `Mogul.UI`, `Mogul.Tools`, `Mogul.Editor` (Editor platform only) with the allowed references; add a placeholder plain-C# type in Simulation; verify the project compiles
- [x] 2.2 Create test assemblies `Tests/Simulation.Tests` (edit mode, also hosts project-wide edit-mode tests) and `Tests/PlayMode.Tests`; verify both run in batch mode with `-runTests -testPlatform EditMode|PlayMode` and write results XML with exit code 0
- [x] 2.3 Add the assembly-boundary edit-mode test (parse `Mogul.*.asmdef` references against the allowed graph; reflect that no `Mogul.Simulation` type derives from `UnityEngine.Object`); verify it passes, and fails when a forbidden reference is temporarily added to `Mogul.Simulation.asmdef`

## 3. Design tokens and fonts

- [x] 3.1 Add `design-system/tokens.json` with every colour (Day/Night), spacing, radius, shadow, size and font-family token from `mogul-design.md`; add an edit-mode test that parses the Markdown token tables and compares them to the JSON; verify the test passes and fails on a changed hex value
- [x] 3.2 Implement the editor generator (**Mogul ▸ Generate UI tokens**) writing `UI/Tokens/mogul-tokens.uss` with Day values on `:root` and Night overrides under `.theme-night`, sorted and stably formatted; add an edit-mode test that regenerates in memory and compares with the committed file; verify the test passes and a second generator run leaves `git diff` empty
- [x] 3.3 Add Barlow (400/500/600) and Barlow Condensed (600/700/800) TTFs with `OFL.txt` under `Content/Fonts/`, create UI Toolkit font assets, and define base text styles (`title`, `h1`–`h3`, `body`, `label`, `caption`) in a shared USS using token variables; verify `git lfs ls-files` lists the TTFs and a test scene renders each style
- [x] 3.4 Add the edit-mode test that scans all game USS files except `mogul-tokens.uss` for hex, `rgb()`/`rgba()` and named colour literals; verify it passes and fails when a literal is temporarily added

## 4. App shell: boot, settings and theme

- [x] 4.1 Implement the plain-C# settings model (allowed values, defaults Day/Fullscreen/100%, per-field validation, JSON mapping with `version: 1`) in `Mogul.UI`; cover defaults, round trip, unknown value per field, missing fields and unreadable JSON with edit-mode tests; verify they pass
- [x] 4.2 Implement the settings store (JSON in `persistentDataPath`, injectable directory, write-temp-then-replace) and the display-mode applier; verify with an edit-mode test that writes to a temp directory and reads the same values back
- [ ] 4.3 Implement `AppRoot` (BeforeSceneLoad spawn, `DontDestroyOnLoad`, static reset in `SubsystemRegistration`) that loads settings, applies display mode, clones `PanelSettings` (Scale With Screen Size, 1920×1080, match 0.5) and exposes settings, theme and navigation services; verify entering Play mode from either scene twice in a row (no domain reload) shows no errors or duplicate `AppRoot`
- [x] 4.4 Implement `ThemeService` (toggles `theme-night` on registered document roots, raises a change event), UI-scale application via the cloned `PanelSettings`, and the safe-area root container; add play-mode tests that switching theme changes a resolved colour in the same frame and that a simulated smaller safe area keeps all buttons inside it; verify they pass

## 5. Main menu and Game scene

- [x] 5.1 Create `MainMenu` and `Game` scenes, set the build scene list (MainMenu 0, Game 1) and `SceneNavigator`; verify New game and Main menu transitions manually in the editor
- [x] 5.2 Build the main-menu UXML/USS (MOGUL title in `title` style on `surface-100`, actions New game, Continue, Settings, Quit; 44×44 minimum targets, 8px gaps, 3px `brand` focus ring) and its controller using `ISaveCatalog` (`EmptySaveCatalog`) and `IPlatformInfo`; verify Continue shows disabled with "No saved games yet"
- [x] 5.3 Add the Game scene's on-screen Main menu button using the shared styles; verify it returns to the main menu
- [x] 5.4 Add play-mode tests: menu shown on launch with actions in order; New game loads Game; Main menu returns; disabled Continue is inert; Quit absent with a mobile `IPlatformInfo` fake; Down arrow + Enter moves to and activates the next enabled action; all buttons ≥44×44; verify all pass

## 6. Settings panel

- [x] 6.1 Build the settings panel (dusk title bar with `gold` heading, Theme, Display mode, UI scale as segmented tappable buttons, Close button) opened over the main menu; hide Display mode via `IPlatformInfo` on mobile; Close and Escape return focus to Settings; verify manually in the editor at 1920×1080 and 1280×720
- [x] 6.2 Wire changes to apply immediately and save on each change; resolve panel shadow (USS `box-shadow` if supported, otherwise a tinted 9-slice sprite) per design risk; verify Night, 130% and Windowed each take effect without a separate Apply step
- [x] 6.3 Add play-mode tests: panel contents on desktop and with a mobile fake; theme change updates the menu behind the panel; 130% keeps all controls on screen at 1280×720; settings saved to a temp directory are restored on the next `AppRoot` start before the menu's first frame; Escape closes the panel; verify all pass

## 7. Builds

- [x] 7.1 Create and commit Build Profiles `Windows`, `macOS`, `Linux`, `Development` with the two scenes
- [ ] 7.2 Implement `Mogul.Editor.Build.BuildWindows/BuildMacOS/BuildLinux` (profile build to `<repo>/Builds/<platform>/`, version from `git describe --tags --abbrev=0` or `0.0.0-dev`, restore `bundleVersion` afterwards, unsupported-target message, `EditorApplication.Exit(1)` on errors); verify a batch-mode Windows build exits 0, `git status` is clean afterwards, and the player shows the main menu with version `0.0.0-dev`
- [x] 7.3 Document the build and test commands in `game/README.md` and correct `docs/engine.md` where implementation differs (package versions, `tokens.json` location); verify the documented commands run as written

## 8. Integration check

- [ ] 8.1 On a fresh clone (with LFS), open the project, run edit-mode and play-mode suites in batch mode, and run the Windows build; verify all pass and `git status` stays clean
- [ ] 8.2 Manually walk the touch/mouse checklist in the Windows player: launch → menu in saved theme, Settings change each option, restart restores them, New game → Main menu → Quit; verify every step works with mouse only and with keyboard only

## Workflow follow-up

- Archive the change with the openspec archive workflow after review, which creates the `engine-project`, `ui-theme`, `main-menu` and `game-settings` main specs.
- Next change: camera rig with touch gestures and on-screen camera controls in the Game scene.
