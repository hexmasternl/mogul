# Proposal

> GitHub issue: [#5 [Game] - Save game and continue](https://github.com/hexmasternl/mogul/issues/5)

## Why

Everything the player builds is lost when the game closes. A management game needs saving: players build a resort over many sessions. The main menu already has a **Continue** action that waits for a save to exist. `docs/engine.md` §7 and §12 and `docs/simulator.md` §13 already fix the main lines: the full state, versioned JSON, compressed, with terrain as edits on the original map. With the resort name and its unique slug from #4 (`game-hud-resort-menu`), each resort can now have its own file.

## What Changes

- **One save file per resort**, `{slug}.mgl`, in `<application data>/Mogul/SaveGames/`:
  - Windows: `%APPDATA%\Mogul\SaveGames`
  - macOS: `~/Library/Application Support/Mogul/SaveGames`
  - Linux: `$XDG_DATA_HOME/Mogul/SaveGames`
- **Autosave:**
  - when the player leaves to the main menu
  - when the game quits
  - every 5 minutes of real play time
- **Manual Save** as a new entry in the Resort menu (#4). It confirms with an Info notification, "Game saved".
- **Full state** is saved:
  - resort identity
  - clock
  - money
  - every lift with its running state
  - buildings
  - terrain edits
  - removed trees and rocks
  - snow state
  - random-stream states
  - the camera view

  A rule backed by tests makes every future piece of simulation state part of the save.
- **Compact format:**
  - a small uncompressed header (magic, format version, game version, resort name and slug, saved-at time), so saves can be listed without decoding them
  - then a compressed, checksummed body: versioned JSON with large arrays packed as binary
  - terrain stored as height differences of the changed blocks only
  - the base map referenced by id and checksum, never copied
- **Safe writes:** a temp file is written and swapped in, the previous save is kept as `{slug}.mgl.bak`, and a failure leaves no broken file. A failed save gives a Warning notification and play continues.
- **Background writing:** the state is snapshot on the main thread, and encoding, compression and the write run on a worker thread, so saving does not stall a frame.
- **Loading via Continue:**
  - Continue is enabled when a valid save exists, and loads the most recent one.
  - A damaged main file falls back to the backup.
  - If both fail, the player gets a message and stays on the main menu.
- **Versioning:** older formats are upgraded step by step on load. Saves from a newer game version are refused with a clear message.
- **Renaming** the resort (#4) moves its save file and backup to the new slug.

Out of scope:
- a Load-game list to pick among several resorts
- deleting saves in-game
- several slots per resort
- cloud saves
- autosave settings

## Capabilities

### New Capabilities

- `save-game`: when and where the game is saved, what a save contains, the file format and its versioning, safe writing, failures, and moving the file when the resort is renamed.
- `continue-game`: loading a save through Continue on the main menu, including choosing the most recent save, falling back to the backup, and refusing unreadable or newer saves.

### Modified Capabilities

None in `openspec/specs/`. `main-menu`, which owns Continue's enabled state and caption, is still in the in-flight changes `game-engine-scaffolding` and `game-main-menu-improvements`. Their requirements already say that Continue is enabled with "Pick up where you left off" once a save exists, so this change only supplies the real save catalog and the Continue action. The Resort menu from `game-hud-resort-menu` gains a Save entry, which that change's design expects ("#5 adds Save by adding one entry").

## Impact

- **Depends on**
  - `game-hud-resort-menu` (resort identity, slug, `ResortRenamed`, Resort menu, `ISaveCatalog.Slugs`)
  - `game-player-hud` (notifications)
  - `game-engine-scaffolding` (main menu, `ISaveCatalog`, `AppRoot`)

  It saves the state of `game-play-terrain-editor` and `game-play-build-appartments` if they are applied first. Otherwise those changes add their state to the save as part of their own tasks, under the completeness rule.
- **Code:**
  - `Mogul.Simulation` gains a `Saving` namespace with snapshot types (plain data), the `GameSession` ↔ snapshot mapping, the format reader and writer, and the migrations. It is pure C#, tested in edit mode, and does not touch the disk.
  - `Mogul.Presentation` gains a `SaveService` (paths, background write, autosave timer, quit hook, file moves), and the scene start path that builds the world from a loaded session.
  - `Mogul.UI` gains the file-backed `SaveCatalog`, the Continue action, the Save menu entry and the messages.
- **Packages:** none new. Newtonsoft Json is already pinned. Compression uses `System.IO.Compression`.
- **Docs:**
  - `docs/engine.md` §7 and §12: the file location, the format and the compression.
  - `game-play-terrain-editor` Decision 8: replaced by height-difference saving.
  - `docs/game-plan.md` §16: mark the save system as decided, with cloud saves still open.
- **Tests:** edit-mode tests for the format, round trips, migrations, checksums and size. Play-mode tests for save → Continue, autosave triggers, failure handling and frame time.

## Assumptions & open questions

- **Assumption:** "AppData/Mogul/SaveGames" means the roaming application-data folder on Windows, with platform equivalents elsewhere. Settings stay in `persistentDataPath` for now. Should they move next to the saves?
- **Assumption:** autosave runs on leave, on quit and every 5 minutes, alongside a manual Save.
- **Assumption:** terrain edits are saved as height differences (full state, per simulator.md §13), not as a replayed operation list (terrain-editor Decision 8).
- **Assumption:** Continue loads the most recent save. A Load-game list is a follow-up.
- **Open question:** should the format reserve room for cloud saves (a stable resort id separate from the slug)?
- **Open question:** should the autosave interval be a player setting?
