# Proposal

## Why

Mogul has a complete design (`docs/game-plan.md`, `docs/engine.md`, `design-system/mogul-design.md`) but no code. Every MVP feature (terrain, lifts, pistes, skiers) needs a Unity project to land in, with the settings, packages, layer boundaries and UI theming already decided in `docs/engine.md`. Setting these up once, correctly, before the first gameplay feature avoids costly rework later (binary assets committed without LFS, layers that reference each other, hard-coded colours). A basic main menu gives the project a real entry point and proves the UI pipeline (tokens, fonts, scaling, touch sizes) end to end.

## What Changes

- Create the Unity 6.6 (`6000.6.x`) project in `game/` from the Universal 3D (URP) template, with the project settings from `docs/engine.md` §3 (linear colour, Input System only, Force Text, visible meta files, fast play mode, resizable window).
- Pin the packages from `docs/engine.md` §4 that the skeleton needs now (URP, Input System, Splines, Burst, Collections, Mathematics, Test Framework, Newtonsoft Json, Cinemachine).
- Lay out `game/Assets/Mogul/` with the folders and assembly definitions from `docs/engine.md` §5 (`Mogul.Simulation`, `Mogul.Presentation`, `Mogul.UI`, `Mogul.Tools`, `Mogul.Editor`) and their reference rules, plus edit-mode and play-mode test assemblies.
- Repository setup: Unity `.gitignore`, `.gitattributes` with Git LFS patterns for binary assets, and Smart Merge (UnityYAMLMerge) configuration for scenes and prefabs.
- Design tokens as USS variables: an editor generator that writes `Tokens/mogul-tokens.uss` (Day and Night themes) from the design system, plus bundled Barlow and Barlow Condensed font assets and a Panel Settings asset that scales with screen size and respects the safe area.
- A **Main Menu** scene: game title, **New game**, **Continue** (shown but disabled until a save system exists), **Settings**, and **Quit** (hidden on platforms without a quit concept, such as mobile).
- A **Settings** panel reachable from the main menu: theme (Day / Night), display mode (fullscreen / windowed, desktop only) and UI scale. Settings persist between sessions and apply at start-up.
- An empty **Game** scene that New game loads, with an on-screen button to return to the main menu. (Camera rig and touch camera controls are a separate, later change.)
- Command-line build entry points (`Mogul.Editor.Build`) for Windows, macOS and Linux, and a smoke test that the menu loads and New game reaches the Game scene.

Out of scope: camera rig and gestures, terrain, simulation clock, saving/loading (Continue stays disabled), localisation, audio, logo/icon set, CI build server.

## Capabilities

### New Capabilities

- `engine-project`: the Unity project itself: pinned editor version, project settings, packages, folder layout, assembly boundaries, version-control configuration and scripted builds.
- `ui-theme`: design tokens as USS variables with Day and Night themes, bundled fonts, resolution scaling, safe-area handling and minimum touch target sizes for all UI.
- `main-menu`: the title screen shown at launch, its actions (New game, Continue, Settings, Quit), and navigation between the main menu and the Game scene.
- `game-settings`: player preferences (theme, display mode, UI scale): how they are changed, persisted and applied.

### Modified Capabilities

None. There are no existing specs.

## Impact

- **New code and assets:** everything under `game/` (Unity project, ~a few dozen C#, UXML and USS files, two scenes, font assets).
- **Repository:** new root `.gitignore` and `.gitattributes`; Git LFS becomes required for contributors (installed locally: `git-lfs 3.8.1`).
- **Tooling:** contributors need Unity Hub and Unity 6.6 with Windows, macOS and Linux build support (IL2CPP). Unity is not yet installed on this machine, so project creation and editor verification require installing it first.
- **Docs:** `docs/engine.md` stays the reference; it may get small corrections if implementation reveals a mismatch (e.g. actual package versions).
