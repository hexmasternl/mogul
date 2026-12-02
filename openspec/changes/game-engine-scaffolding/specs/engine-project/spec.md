## Purpose

The Unity project that all of Mogul is built in: its pinned editor version, project settings, packages, layer boundaries, version-control setup and scripted builds, so every later feature lands on the same foundation.

## ADDED Requirements

### Requirement: Pinned editor version

The game project SHALL live in `game/` and SHALL record one exact Unity 6.6 editor version (`6000.6.x`). Opening it with that version MUST NOT trigger an upgrade prompt or modify tracked files.

#### Scenario: Project opens cleanly
- **WHEN** a contributor opens `game/` with the recorded editor version on a fresh clone
- **THEN** the project imports without compile errors and `git status` shows no modified tracked files afterwards

### Requirement: Project settings match the engine document

The project SHALL use URP with Low, Medium and High quality tiers, linear colour space, the Input System as the only active input handling, Force Text asset serialization, visible meta files, play mode without domain reload, and a resizable window.

#### Scenario: Legacy input is disabled
- **WHEN** code calls the legacy input manager API at run time
- **THEN** Unity reports that the legacy input handling is not enabled

#### Scenario: Assets are text-serialized
- **WHEN** a scene or prefab is saved
- **THEN** the file on disk is human-readable YAML and has a committed `.meta` file next to it

### Requirement: Pinned package set

The project SHALL declare explicit versions for Universal RP, Input System, Cinemachine, Splines, Burst, Collections, Mathematics, Unity Test Framework and Newtonsoft Json. No third-party plugins are added.

#### Scenario: Package versions are fixed
- **WHEN** the package manifest is inspected
- **THEN** each listed package has an exact version, not a range or `latest`

### Requirement: Layered assemblies

Code SHALL be split into the `Mogul.Simulation`, `Mogul.Presentation`, `Mogul.UI`, `Mogul.Tools` and `Mogul.Editor` assemblies. Simulation MUST NOT reference UnityEngine rendering, UI or MonoBehaviours; Presentation MUST NOT reference UI; UI MUST NOT reference Presentation; Editor MUST NOT ship in player builds.

#### Scenario: Forbidden reference fails
- **WHEN** a type in `Mogul.Simulation` tries to use a type from `Mogul.UI` or `Mogul.Presentation`
- **THEN** compilation fails

#### Scenario: Boundary test guards the rules
- **WHEN** the edit-mode test suite runs
- **THEN** a test verifies each assembly's references against the allowed set and fails on any violation

### Requirement: Test assemblies

The project SHALL contain an edit-mode test assembly and a play-mode test assembly, both runnable from the command line in batch mode.

#### Scenario: Tests run headless
- **WHEN** Unity is run in batch mode with `-runTests` for edit mode and then play mode
- **THEN** both suites run and write a results file, and the process exit code reflects pass or fail

### Requirement: Version control configuration

The repository SHALL ignore Unity-generated folders (`Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Build/`, `Builds/`, IDE project files) and SHALL store binary asset types (images, models, audio, fonts) through Git LFS. Scene and prefab files SHALL be configured for Unity's YAML merge tool.

#### Scenario: Generated files stay out of Git
- **WHEN** the project has been opened and played in the editor
- **THEN** `git status` lists no files under `game/Library`, `game/Temp`, `game/Logs` or `game/UserSettings`

#### Scenario: Fonts go through LFS
- **WHEN** a `.ttf` or `.png` file is added under `game/`
- **THEN** `git lfs ls-files` lists it after it is committed

### Requirement: Scripted desktop builds

The project SHALL provide command-line build entry points for Windows (x64), macOS and Linux (x64) using IL2CPP. Each writes to `Builds/<platform>/`, stamps the version from the latest Git tag (or `0.0.0-dev` when none exists), and exits non-zero on any build error.

#### Scenario: Windows build from the command line
- **WHEN** Unity is run in batch mode with the Windows build entry point
- **THEN** a runnable player is written to `Builds/Windows/` and the process exits with code 0

#### Scenario: Build fails loudly
- **WHEN** the project contains a compile error and a build entry point is run
- **THEN** the process exits with a non-zero code and the log names the error

#### Scenario: Version without tags
- **WHEN** a build runs in a repository with no Git tags
- **THEN** the player reports version `0.0.0-dev`
