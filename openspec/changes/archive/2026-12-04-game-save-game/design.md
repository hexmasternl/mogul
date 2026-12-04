# Design

## Context

- `GameSession` (`Mogul.Simulation.Session`) holds the running game:
  - the tow terrain and removed trees
  - `LiftRegistry` with tow, chair and detachable lifts
  - `FixedStepClock`, counted in fixed steps
  - events that presenters use to build the world
- In-flight changes add more to it:
  - resort identity (`game-hud-resort-menu`)
  - height-field edits and removed rocks (`game-play-terrain-editor`)
  - apartments (`game-play-build-appartments`)
- `SimulationRunner` (Presentation) creates the session with `GameSession.FromMap(heights, cover)` and advances it.
- Snow is a `SnowAccumulator` with `NewSnowCm`. The HUD balance comes from a placeholder `IResortStatusSource`.
- `ISaveCatalog` answers `HasAnySave` (and `Slugs` after #4), and the main menu enables Continue from it.
- `SettingsStore` already uses temp-file-then-`File.Replace`. That pattern is reused here.
- `docs/engine.md`:
  - versioned JSON (Newtonsoft), compressed
  - terrain saved as edits on top of the original map
  - saves carry the game version, and old saves are upgraded step by step
  - `Mogul.Simulation` has no `UnityEngine` I/O
  - the 1 ms UI budget

## Goals / Non-Goals

**Goals:**
- A save restores the game exactly: save → load → save gives an identical body.
- Files are small: the base map is never stored, terrain is stored as sparse differences, and the body is compressed.
- No frame hitch, and no file is ever left half-written.
- Adding state later is a checked, local job.

**Non-Goals:** a Load-game list, cloud saves, save slots, deleting saves in-game.

## Decisions

### 1. Snapshot types are plain data in `Mogul.Simulation.Saving`

`SaveSnapshot` is a tree of plain records:
- `ResortSnapshot` (name, slug)
- `ClockSnapshot` (steps, step seconds, accumulated remainder)
- `EconomySnapshot` (balance)
- `LiftSnapshot[]`, one record per lift type: the type id, the build inputs (stations, plan) and the running state (cable position, carrier phases)
- `TerrainSnapshot`
- `CoverSnapshot` (removed tree and rock indices)
- `SnowSnapshot`
- `RandomSnapshot` (the state of each named stream)
- `ViewSnapshot` (camera pivot, yaw, pitch and distance; filled by Presentation)
- `MapRef` (base map id and the CRC32 of `BaseHeights.bytes`)

`GameSession.Capture()` returns a snapshot. `GameSession.Restore(SaveSnapshot, HeightField baseField, MapCover cover)` builds a session from it.

Lifts are restored by re-running the same build path from the saved plans, so presenters get their normal `TowLiftBuilt` (and similar) events and draw the world with no special load code. Their running state is applied after that. The solver is not re-run: the saved plan is taken as-is, so a later rule change cannot invalidate a saved lift.

*Why plain records:* Newtonsoft serialises them with no attributes on simulation types, and migrations work on them, not on live objects.

### 2. Completeness is enforced by tests

- A round-trip test builds a rich session (tow, chair and detachable lifts, cleared trees, snow, clock advanced, a terrain edit if present, resort renamed). It checks that `Capture` → encode → decode → `Restore` → `Capture` → encode is byte-identical to the first encode.
- A second test advances both the original session and the restored session by 600 steps and checks that their captures are equal, which proves the running state is restored too.
- A reflection test lists the instance fields reachable from `GameSession` and fails when a new one is neither mapped in `Capture` nor on an explicit `[NotSaved("reason")]` allow-list. This turns "everything must be saved" into a failing test for whoever adds state.

### 3. File layout

```
offset  content
0       "MOGL" (4 bytes, ASCII)
4       format version (uint16, little endian)
6       header length H (uint32)
10      header: UTF-8 JSON {name, slug, gameVersion, savedAtUtc, gameTime, mapId}
10+H    body length B (uint32), body CRC32 (uint32)
18+H    body: compressed UTF-8 JSON of SaveSnapshot
```

- The header is uncompressed and small, so `SaveCatalog` lists saves by reading a few hundred bytes per file.
- The CRC32 detects damage before decompression starts.
- The JSON is written with a fixed property order and invariant culture, and floats are written as round-trip `"R"` strings. This keeps the round-trip test byte-exact.

### 4. Compact body

- Large numeric arrays are written as base64 of little-endian packed bytes inside the JSON (a `PackedArrayConverter`), not as JSON number lists. This covers removed-tree indices (delta-encoded, as varints), carrier phases and terrain blocks.
- **Terrain:**
  - The height field is split into 64 × 64-sample blocks.
  - Only blocks that differ from the base map are stored, each as int16 centimetre differences. The edit limits (8 m) fit easily.
  - On load each stored block is applied to a fresh copy of the base heights, and the drawn tiles are refreshed through the terrain editor's existing apply path (`TerrainEdited`).
  - Edits are snapped to the 2 m grid, so heights are exact to 1 cm. The editor's results are rounded to cm when applied, so a save and a reload give the same field. That rounding is done by `GameSession.Flatten` right after `FlattenPlan.ApplyTo` (applied: the plan stays a pure calculation, and the session is the one place edits are applied).
  - *Alternative:* replay the list of flatten operations (terrain-editor Decision 8). Rejected: simulator.md §13 asks for the full state, and a list grows without limit as the player keeps reshaping.
- **Compression:** the body is compressed with Brotli (`BrotliStream`, quality 11) if the Unity 6.6 scripting profile provides it, and with Deflate (`DeflateStream`, `CompressionLevel.Optimal`) otherwise. The codec id goes in the header (`codec: "br"` or `"deflate"`), so both can be read. Task 2.2 measures both on the reference save and records the result here.
  - **Measured (task 2.2, Unity 6000.6.10f1 editor, Mono):** the reference save (three T-bars, one 40 m flatten, 601² test slope) is 50,540 B of JSON; Deflate (Optimal) 2,134 B; Brotli (`CompressionLevel.Optimal`) 1,690 B. Brotli is used when a trial round trip succeeds at start-up (a class library can carry `BrotliStream` without the native library behind it); otherwise Deflate. Quality 11 is not reachable through `BrotliStream`'s constructor, and the files are far under the target either way.
- **Size target:** a new resort with three tow lifts and one 40 m flatten is under 100 KB. An edit-mode test asserts this.

### 5. Where files go

`SavePaths.Root`:
- Windows: `Environment.GetFolderPath(SpecialFolder.ApplicationData)` → `%APPDATA%`
- macOS: `~/Library/Application Support`
- Linux: `$XDG_DATA_HOME`, or `~/.local/share`

Then `Mogul/SaveGames`, created on the first save. Tests and the editor can override the root (`SaveService` takes the directory, as `SettingsStore` does). Development builds log the path once.

### 6. Writing: snapshot on the main thread, the rest in the background

`SaveService` (Presentation, MonoBehaviour on `AppRoot`'s session object):
1. On the main thread, between simulation steps: `Capture()` plus the camera view. This is a copy of plain data. Budget: under 8 ms for an MVP-size resort, measured by a profiling test.
2. On a worker `Task`:
   - encode, compress and compute the CRC
   - write `{slug}.mgl.tmp` and flush it to disk (`FileStream.Flush(true)`)
   - if `{slug}.mgl` exists, `File.Replace(tmp, mgl, bak)`, which keeps the previous file as `.bak`; otherwise `File.Move`
3. Back on the main thread, post the result: an Info notification "Game saved" for a manual save. Autosaves are silent on success. A failure raises a Warning notification "Saving failed: <reason>".

Only one save runs at a time. A request that comes in while one is running is coalesced into one more save after it.

### 7. When saving happens

- Resort ▸ Save (a menu entry added to the Resort menu list).
- Main menu button in the HUD: save, wait for it to finish (a "Saving…" caption on the button, buttons disabled), then leave.
- Quit: `Application.wantsToQuit` returns false while a save runs, starts the save if needed, and quits when it finishes. If the save fails, the player is asked "Quit without saving?" with Quit and Cancel buttons.
- Autosave every 5 minutes of unscaled real time spent in the Game scene, reset by each successful save. It is skipped while a build tool is in its preview state, and runs right after the preview ends, so a pending, unconfirmed placement never ends up in the save.

### 8. Rename moves the file

`SaveService` listens to `GameSession.ResortRenamed`. If `{old}.mgl` exists, it moves `{old}.mgl` (and `.bak`) to `{new}.mgl` on the worker, then saves straight away so the header's name is current. If the move fails, the old files stay, a Warning notification is shown, and the next save writes `{new}.mgl` as a fresh file.

### 9. Catalog and Continue

`FileSaveCatalog : ISaveCatalog` reads the headers of `*.mgl` files. It skips files whose magic or header does not parse, and lists `{slug, name, savedAtUtc, formatVersion, gameVersion}`. `HasAnySave` is true when at least one header parses, and `Slugs` is the set of their slugs. The catalog is refreshed every time the main menu is shown.

Continue:
1. picks the save with the latest `savedAtUtc`
2. loads the Game scene with a `LoadRequest`
3. reads and decodes the body (CRC → decompress → JSON → migrate)
4. checks that `MapRef` matches the shipped base map
5. restores the session

The world is built by the normal presenters from the restore events, and then the camera view is applied.

If the main file fails at any of these steps, `.bak` is tried. If that fails too, the scene goes back to the main menu with a panel: "This save could not be loaded" and the reason (damaged, made with a newer version, or made for a different map). The files are not changed.

### 10. Versioning and migrations

`SaveFormat.Current = 1`. `Migrations` is an ordered list of `JObject → JObject` steps (`1 → 2`, …), run in order on the decoded body before it is turned into records. A save whose format version is above `Current` is refused, and its message names the game version that wrote it (from the header). Each migration ships with a fixture file under `Tests/Saving/Fixtures/vN.mgl`, and a test loads every fixture.

## Risks / Trade-offs

- [`BrotliStream` may be missing from Unity's profile] → The Deflate fallback is in the design, and the codec is recorded per file.
- [A reflection-based completeness test can be noisy] → An explicit allow-list with reasons. It catches the real risk: state that is silently not saved.
- [`File.Replace` behaves differently on some Linux and macOS file systems] → If it throws `PlatformNotSupportedException`, fall back to copy-to-bak plus `File.Move(tmp, mgl, overwrite: true)`. Tested with a fake file system abstraction.
- [Quit blocked while saving] → A save takes well under a second for an MVP resort. The quit is only held until the worker finishes.
- [Restoring through build events couples load to presenters] → This is intended: there is one path that draws lifts, so nothing differs after a load.

## Migration Plan

There are no saves today, so the first format is version 1. Rollback is reverting the change. Files written by version 1 stay on disk and are ignored.

## Open Questions

- Should settings move from `persistentDataPath` to `<application data>/Mogul/` for consistency?
- Should the header carry a stable resort id separate from the slug, for cloud saves later?
- Should the autosave interval be a player setting?
