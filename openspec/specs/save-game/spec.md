# save-game Specification

## Purpose

Defines how a running game is saved: where each resort's save file lives, when it is written, what it contains, how it is kept small and safe from damage, how it is versioned, and what happens when saving fails or the resort is renamed.

## Requirements

### Requirement: One save file per resort

Each resort SHALL be saved to a single file named `<slug>.mgl`, where `<slug>` is the resort's slug, in the folder `Mogul/SaveGames` under the platform's application-data folder:
- Windows: `%APPDATA%`
- macOS: `~/Library/Application Support`
- Linux: `$XDG_DATA_HOME`, or `~/.local/share` when that is not set

The folder MUST be created when it does not exist.

#### Scenario: First save on Windows
- **WHEN** the resort with slug `alpenrose` is saved for the first time on Windows
- **THEN** the file `%APPDATA%\Mogul\SaveGames\alpenrose.mgl` exists, and the folder was created if needed

### Requirement: Automatic saving

The game SHALL save the current resort automatically:
- when the player leaves the Game scene for the main menu, before the main menu is shown
- when the game quits, before it closes
- after every 5 minutes of real play time in the Game scene since the last successful save

An autosave MUST NOT include an unconfirmed build preview. When an autosave falls due while a preview is shown, it waits until the preview is confirmed or cancelled.

#### Scenario: Leaving saves
- **WHEN** the player chooses Main menu during play
- **THEN** the resort is saved before the main menu appears

#### Scenario: Timed autosave
- **WHEN** the player has played for 5 minutes since the last save
- **THEN** the resort is saved without any action from the player

#### Scenario: Preview postpones the autosave
- **WHEN** the autosave falls due while a lift placement preview is shown, and the player then cancels it
- **THEN** the autosave runs after the cancel, and the save contains no trace of the preview

### Requirement: Manual save

The Resort menu SHALL offer a **Save** entry that saves the resort straight away. A successful manual save MUST show an Info notification, "Game saved". A successful autosave MUST NOT show a notification.

#### Scenario: Save from the menu
- **WHEN** the player chooses Resort ▸ Save
- **THEN** the save file is written and an Info notification "Game saved" appears

### Requirement: Saves contain the full game state

A save SHALL contain everything needed to continue the game exactly as it was:
- the resort name and slug
- the game clock
- money
- every built lift, with the inputs it was built from and its running state
- every building
- terrain edits
- removed trees and rocks
- snow state
- the state of every seeded random stream
- the camera view

Saving and then loading MUST give a game whose own save is identical in content. Saving and loading MUST also give a game that runs on exactly as the original would. Any state later added to the running game MUST be added to the save, or be explicitly declared as not saved with a reason.

#### Scenario: Round trip
- **WHEN** a game with tow, chair and detachable lifts, cleared trees, fallen snow and a renamed resort is saved, loaded and saved again
- **THEN** the second save's content is identical to the first

#### Scenario: The running state continues
- **WHEN** a game is saved, the saved game is loaded, and both the original and the loaded game advance by 60 seconds of game time
- **THEN** both are in the same state, including every lift carrier's position

#### Scenario: Unsaved state is caught
- **WHEN** a developer adds new state to the running game without adding it to the save or declaring it not saved
- **THEN** the automated tests fail and name the missing state

### Requirement: Saves are compact

A save SHALL NOT contain the base map. It MUST refer to the base map by an id and a checksum instead. Terrain edits MUST be stored as height differences of the changed areas only. The save's content MUST be compressed. A new resort with three tow lifts and one flattened 40 m area MUST save to less than 100 KB.

#### Scenario: Size of a small resort
- **WHEN** a new resort with three tow lifts and one 40 m flatten is saved
- **THEN** the file is smaller than 100 KB

#### Scenario: Untouched terrain costs nothing
- **WHEN** a resort without terrain edits is saved
- **THEN** the save stores no terrain heights

### Requirement: Saves are listed without loading them

Each save SHALL start with a small uncompressed header holding:
- a format marker and the format version
- the game version that wrote it
- the resort name and slug
- the time it was saved

The game can list saves from these headers without decoding the rest of the file.

#### Scenario: Header readable
- **WHEN** the main menu lists the saves
- **THEN** it learns each save's resort name, slug and saved time without decompressing any save content

### Requirement: Saving never leaves a damaged file

A save SHALL first be written completely to a temporary file and only then replace the existing save. The previous save MUST be kept as `<slug>.mgl.bak`. If the game stops or the disk fills up during a save, the last completed save MUST remain loadable. The save content MUST carry a checksum, so damage is detected on load.

#### Scenario: Crash during save
- **WHEN** the game process is killed while a save is being written
- **THEN** `<slug>.mgl` is still the last completed save and loads normally

#### Scenario: Backup kept
- **WHEN** a resort that already has a save is saved again
- **THEN** `<slug>.mgl` holds the new save and `<slug>.mgl.bak` holds the previous one

### Requirement: Saving does not stall the game

Saving SHALL NOT make any frame take more than 16 ms longer than the frame budget on the reference machine. The game MUST keep running and responding to input while a save is being written. Only one save runs at a time. Requests that arrive during a save MUST be combined into a single save that runs after it.

#### Scenario: No hitch
- **WHEN** a manual save of an MVP-size resort runs during play
- **THEN** no frame during the save exceeds the frame budget by more than 16 ms

#### Scenario: Requests combined
- **WHEN** the player chooses Save three times quickly
- **THEN** at most two saves are written, and the last one holds the latest state

### Requirement: Save failures are reported

When a save fails (for example the folder is read-only or the disk is full), the game SHALL show a Warning notification "Saving failed" with the reason, keep the previous save files unchanged, and keep running. When the player quits and the save fails, the game MUST ask "Quit without saving?" with **Quit** and **Cancel** buttons before closing.

#### Scenario: Read-only folder
- **WHEN** the save folder is read-only and the player chooses Resort ▸ Save
- **THEN** a Warning notification says saving failed and why, and play continues

#### Scenario: Quit with a failing save
- **WHEN** the player quits and the save fails
- **THEN** the game asks "Quit without saving?" and closes only when the player chooses Quit

### Requirement: Renaming moves the save

When the resort is renamed and its slug changes, an existing `<old-slug>.mgl` and its backup SHALL be moved to `<new-slug>.mgl` and `<new-slug>.mgl.bak`, and the resort is then saved under the new name. If the move fails, the old files MUST be left in place and a Warning notification shown.

#### Scenario: Rename
- **WHEN** a resort saved as `new-resort.mgl` is renamed to "Alpenrose"
- **THEN** `alpenrose.mgl` exists with the name "Alpenrose" in its header, and `new-resort.mgl` no longer exists

### Requirement: Saves are versioned

Every save SHALL record its format version and the game version that wrote it. When a save in an older format is loaded, the game MUST upgrade it step by step to the current format. A save in a newer format than the game supports MUST be refused, without changing the file.

#### Scenario: Older save upgraded
- **WHEN** a save in an older format version is loaded
- **THEN** it is upgraded to the current format and the game continues from it

#### Scenario: Newer save refused
- **WHEN** a save written by a newer game version with a newer format is loaded
- **THEN** loading is refused with a message naming that game version, and the file is unchanged
