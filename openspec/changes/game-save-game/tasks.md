# Tasks

## 1. Snapshot model and session mapping (Simulation)

- [x] 1.1 Add `Mogul.Simulation/Saving/` with the snapshot records (design §1):
  - `SaveSnapshot`
  - `ResortSnapshot`, `ClockSnapshot`, `EconomySnapshot`
  - `LiftSnapshot` per lift type
  - `TerrainSnapshot`, `CoverSnapshot`, `SnowSnapshot`
  - `RandomSnapshot`, `ViewSnapshot`, `MapRef`
- [x] 1.2 Add `GameSession.Capture()` and `GameSession.Restore(snapshot, baseField, cover)`. Restore rebuilds lifts through the normal build path from their saved plans (raising the usual built events), then applies their running state, the clock, snow, removed trees and rocks, and the resort identity.
  - Verify with edit-mode tests:
    - Capture → Restore → Capture gives equal snapshots for a rich session (all three lift types, cleared trees, snow, advanced clock, renamed resort)
    - the original and the restored session, each advanced 600 steps, capture equal
- [x] 1.3 Add the completeness test (design §2): reflect over the state reachable from `GameSession`, and fail on any field that is neither mapped nor on the `[NotSaved("reason")]` allow-list.
- [x] 1.4 Terrain differences (design §4):
  - `TerrainSnapshot` holds the 64 × 64 blocks that differ from the base map, as int16 cm
  - make `FlattenPlan.ApplyTo` round to cm (if the terrain editor is present)
  - Verify:
    - an unedited field stores no blocks
    - one 40 m flatten stores only the blocks it touched
    - Restore reproduces the field exactly
  - If `game-play-terrain-editor` is not applied yet, add the block code and its tests now, and leave a task note in that change.

## 2. File format (Simulation)

- [x] 2.1 Add `SaveFormat` with the writer and reader for the layout in design §3:
  - magic, version, header JSON, body length, CRC32, body
  - stable JSON settings (fixed order, invariant culture, round-trip floats)
  - `PackedArrayConverter` for packed and varint arrays
  - Verify with edit-mode tests:
    - encode → decode is byte-identical on re-encode
    - a flipped body byte fails the CRC
    - a bad magic is rejected
    - the header can be read alone
- [x] 2.2 Compression: try `BrotliStream` (quality 11) and `DeflateStream` (Optimal) in the Unity 6.6 profile. Record both sizes for the reference save in design §4, and use the smaller one that is available, with the codec id in the header.
  - Verify: the size test (three tow lifts and a 40 m flatten < 100 KB), and files written with either codec both decode.
- [x] 2.3 Add `Migrations` (an ordered `JObject` step list) and `SaveFormat.Current = 1`. A newer version is refused with the writer's game version in the message (design §10).
  - Verify:
    - a fixture `v1.mgl` under `Tests/Saving/Fixtures/` loads
    - a hand-made version-99 file is refused
    - a test that loads every fixture in the folder

## 3. Save service (Presentation)

- [x] 3.1 Add `SavePaths` for the per-platform root (design §5), with a test override.
  - Verify with edit-mode tests of the path rules on each platform, and the XDG fallback.
- [x] 3.2 Add `SaveService` (design §6):
  - snapshot on the main thread between steps, plus the camera view
  - worker-thread encode and write
  - temp file → `File.Replace` with `.bak`, with a fallback for file systems without replace
  - one save at a time, with coalescing
  - results posted to the main thread as notifications
  - Verify with play-mode tests:
    - `.mgl` and `.mgl.bak` after two saves
    - a read-only folder gives a Warning and play continues
    - three quick requests give at most two writes
    - a simulated kill mid-write (the writer is stopped after the temp file) leaves the old save loadable
- [x] 3.3 Add the save triggers (design §7):
  - Main menu button: save, then leave, with a "Saving…" state
  - `Application.wantsToQuit`, with a "Quit without saving?" panel on failure
  - the 5-minute unscaled autosave, postponed during a build preview
  - Verify with play-mode tests for each trigger, using a shortened interval in tests.
- [ ] 3.4 Rename handling (design §8): on `ResortRenamed`, move `.mgl` and `.bak` and then save. On failure, keep the old files and show a Warning.
  - Verify: a play-mode test where the rename moves the file and the header shows the new name.
- [ ] 3.5 Profiling: a play-mode performance test checks that the snapshot of an MVP-size resort takes under 8 ms, and that no frame during a save exceeds the budget by more than 16 ms.

## 4. Catalog, Continue and Save entry (UI)

- [ ] 4.1 Add `FileSaveCatalog : ISaveCatalog` (headers only, unreadable files skipped, `Slugs`, the most recent save), used by `AppRoot` instead of `EmptySaveCatalog` and refreshed when the main menu is shown.
  - Verify: edit-mode tests with a temp folder (an empty folder, a stray `notes.mgl`, two saves with different times).
- [ ] 4.2 Continue (design §9): load the most recent save, fall back to `.bak`, check the `MapRef`, restore the session and apply the camera view. On failure, go back to the main menu with a "This save could not be loaded" panel and the reason.
  - Verify with play-mode tests for every `continue-game` scenario, using fixtures for the damaged, newer and wrong-map cases.
- [ ] 4.3 Add the **Save** entry to the Resort menu (after Settings), with its icon, wired to `SaveService`, and the "Game saved" Info notification.
  - Verify: a play-mode test for the manual save scenario.

## 5. End-to-end and docs

- [ ] 5.1 End-to-end play-mode test:
  1. new game, rename to "Alpenrose"
  2. build two tow lifts, flatten an area (if available), move the camera
  3. Main menu
  4. Continue
  5. assert that lifts, ground, trees, balance, clock, camera and name all match
- [ ] 5.2 Update the docs:
  - `docs/engine.md` §7 (Saving row: location, format, codec, terrain blocks) and §12 (format version and migrations)
  - `docs/game-plan.md` §16 (save system decided, cloud saves open)
  - `game-play-terrain-editor` design Decision 8 (now height-difference saving), if that change is not archived yet
