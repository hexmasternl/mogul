# Mogul — Unity project

The game itself. Design lives in [`../docs/`](../docs/game-plan.md); how the engine is set up and why is in [`../docs/engine.md`](../docs/engine.md).

## Requirements

| Tool | Version |
| --- | --- |
| Unity | **6000.6.10f1** (Unity 6.6), the exact version in `ProjectSettings/ProjectVersion.txt` |
| Unity modules | Windows Build Support (IL2CPP), Mac Build Support (IL2CPP), Linux Build Support (IL2CPP) |
| Git LFS | 3.x |

Open the project from Unity Hub with **Add project from disk** and pick this `game/` folder. Do not let Unity upgrade the project to a different editor version; version changes are made on purpose, in their own commit.

## First-time setup

### 1. Git LFS

Fonts, images, models and audio are stored in Git LFS (see `../.gitattributes`). Install it once per machine, then fetch the files:

```sh
git lfs install
git lfs pull
```

### 2. Smart Merge for scenes, prefabs and assets

`.gitattributes` sends `*.unity`, `*.prefab` and `*.asset` to a merge driver called `unityyamlmerge`. The driver itself is per-machine Git config, because it points at your Unity install. Run these from the repository root, using the path for your platform (change the editor folder if Unity Hub installs elsewhere):

**Windows** (default Unity Hub location; adjust if your editors live elsewhere, e.g. `D:/Unity/Hub/Editor`):

```sh
git config merge.unityyamlmerge.name "Unity SmartMerge (UnityYAMLMerge)"
git config merge.unityyamlmerge.driver "'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Data/Tools/UnityYAMLMerge.exe' merge -h -p --force %O %B %A %A"
git config merge.unityyamlmerge.recursive binary
```

**macOS**:

```sh
git config merge.unityyamlmerge.name "Unity SmartMerge (UnityYAMLMerge)"
git config merge.unityyamlmerge.driver "'/Applications/Unity/Hub/Editor/6000.6.10f1/Unity.app/Contents/Tools/UnityYAMLMerge' merge -h -p --force %O %B %A %A"
git config merge.unityyamlmerge.recursive binary
```

**Linux**:

```sh
git config merge.unityyamlmerge.name "Unity SmartMerge (UnityYAMLMerge)"
git config merge.unityyamlmerge.driver "'$HOME/Unity/Hub/Editor/6000.6.10f1/Editor/Data/Tools/UnityYAMLMerge' merge -h -p --force %O %B %A %A"
git config merge.unityyamlmerge.recursive binary
```

Check it with `git config --get merge.unityyamlmerge.driver`.

## Layout

```
Assets/
  Mogul/
    Simulation/    Mogul.Simulation   plain C# game logic; no UnityEngine.Object types
    Presentation/  Mogul.Presentation 3D views of the simulation
    UI/            Mogul.UI           UI Toolkit: shell (AppRoot, theme, settings), main menu, HUD
      Tokens/      mogul-tokens.uss   generated, do not edit
      Styles/      MogulTheme.tss, mogul-base.uss (text styles, buttons, panels)
      Resources/   MogulPanelSettings (1920×1080 reference, scale with screen size)
    Tools/         Mogul.Tools        build tools (slope creator, lift builder)
    Editor/        Mogul.Editor       editor-only: token generator, build entry points
    Content/       Fonts, Scenes (MainMenu, Game), Textures, …
  Settings/        URP quality tiers (Low/Medium/High) and Build Profiles
  Tests/
    Simulation.Tests/  edit-mode tests (simulation and project-wide checks)
    PlayMode.Tests/    play-mode tests (menu, settings, theme, safe area)
```

The allowed references between the `Mogul.*` assemblies are checked by `AssemblyBoundaryTests`.

## Design tokens

Colours, spacing, radii, shadow and touch sizes come from [`../design-system/tokens.json`](../design-system/tokens.json), which must match [`mogul-design.md`](../design-system/mogul-design.md) (a test compares them). After changing tokens, regenerate the stylesheet with **Mogul ▸ Generate UI tokens** (or `-executeMethod Mogul.Editor.Tokens.TokenStylesheetGenerator.GenerateMenu`) and commit `Assets/Mogul/UI/Tokens/mogul-tokens.uss`. UI stylesheets use `var(--color-…)` only; a test fails on any colour literal outside the token file.

## Running tests

From the repository root, with `UNITY` set to your editor executable, for example:

```sh
# Windows (Git Bash)
UNITY="/c/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe"
# macOS
UNITY="/Applications/Unity/Hub/Editor/6000.6.10f1/Unity.app/Contents/MacOS/Unity"
# Linux
UNITY="$HOME/Unity/Hub/Editor/6000.6.10f1/Editor/Unity"
```

```sh
"$UNITY" -batchmode -projectPath game -runTests -testPlatform EditMode \
  -testResults "$PWD/Builds/TestResults/EditMode.xml" -logFile Builds/TestResults/EditMode.log
"$UNITY" -batchmode -projectPath game -runTests -testPlatform PlayMode \
  -testResults "$PWD/Builds/TestResults/PlayMode.xml" -logFile Builds/TestResults/PlayMode.log
```

The exit code is 0 when all tests pass and non-zero otherwise. Close the editor first: batch mode cannot open a project that is already open.

## Building

```sh
"$UNITY" -batchmode -quit -projectPath game -executeMethod Mogul.Editor.Build.BuildWindows -logFile Builds/build-windows.log
"$UNITY" -batchmode -quit -projectPath game -executeMethod Mogul.Editor.Build.BuildMacOS   -logFile Builds/build-macos.log
"$UNITY" -batchmode -quit -projectPath game -executeMethod Mogul.Editor.Build.BuildLinux   -logFile Builds/build-linux.log
```

- Each uses its Build Profile in `Assets/Settings/Build Profiles/` and writes the player to `Builds/<platform>/` at the repository root (ignored by Git).
- The version comes from the latest Git tag (`1.2.3` or `v1.2.3`), or `0.0.0-dev` without tags. It is applied only for the build; `ProjectSettings` is left unchanged.
- The process exits non-zero on any build error, or with a clear message when the platform's build module is not installed.
- Players use IL2CPP, so the matching **Build Support (IL2CPP)** module must be installed.
- The `Development` profile (development build, profiler, script debugging) is for local use from **File ▸ Build Profiles**.
