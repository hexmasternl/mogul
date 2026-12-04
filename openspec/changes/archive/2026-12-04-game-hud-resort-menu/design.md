# Design

## Context

The HUD (`game-player-hud`) has a top bar with three flex slots:
- left: the money pill
- centre: the notification line
- right: the weather pill, then the visitors pill

The bar wraps the notification line to a second row when the centre slot drops below 240 reference px. `GameSceneController` owns `GameHud.uxml` and creates a `HudController` with a `HudSession`. The simulation's `GameSession` is created per game and holds lifts, removed trees and the clock. `ISaveCatalog` (scaffolding) answers only `HasAnySave`, and `EmptySaveCatalog` always says no.

Constraints:
- Assembly rules (`docs/engine.md` §5): UI may read simulation views and send commands. The simulation knows nothing of UI or files.
- UI budget: 1 ms per frame. The pill is static text, so it costs nothing per frame.
- Touch-ready rules from `CLAUDE.md`: no hover, no right-click, 44 px targets, on-screen buttons for every keyboard shortcut.

## Goals / Non-Goals

**Goals:**
- The slug rules are pure, deterministic and fully covered by edit-mode tests, so #5 can rely on them.
- The Resort menu is a seam that later entries (Save, Finances, …) plug into without layout changes.

**Non-Goals:**
- Persisting the name (#5).
- A general drop-down component library: the menu's styles live in the HUD USS and can be promoted later.

## Decisions

### 1. Resort identity lives in the simulation

`Mogul.Simulation/Resort/ResortIdentity` is an immutable record with `Name` and `Slug`. `GameSession` gets `Resort { get; }`, a `Rename(string name, IReadOnlyCollection<string> takenSlugs)` command that returns a result (`Renamed`, `Unchanged` or `Invalid(reason)`), and an `event Action<ResortRenamed> ResortRenamed` carrying the old and new identity.
*Why:* the name is part of the game state that #5 saves. Keeping it next to the other state means the save system serialises one object.
*Why taken slugs are passed in:* the simulation must not read the disk. The UI asks `ISaveCatalog` and hands the set over.

### 2. Name rules

`ResortName.Normalise(string)` trims the name, collapses runs of whitespace to one space and removes control characters. A valid name is 1 to 40 characters long after normalising, counted in text elements (`StringInfo`) so an accented letter or an emoji counts as one. `ResortName.Validate` returns `Empty` or `TooLong`, and the panel turns those into messages ("Enter a name", "Use at most 40 characters").

### 3. Slug derivation

`ResortSlug.From(string name)`:
1. Normalise to Unicode FormD and drop non-spacing marks (`ü` → `u`).
2. Map the letters that do not decompose: `ß`→`ss`, `æ`→`ae`, `ø`→`o`, `œ`→`oe`, `ł`→`l`, `đ`→`d`, `þ`→`th`.
3. Lowercase with the invariant culture.
4. Replace every run of characters outside `[a-z0-9]` with one `-`, then trim the `-` at both ends.
5. If it is longer than 40 characters, cut at the last `-` at or before position 40. If there is no such `-` after position 20, cut hard at 40. Trim the end again.
6. If the result is empty, use `resort`. If it equals a reserved device name (`con`, `prn`, `aux`, `nul`, `com1`–`com9`, `lpt1`–`lpt9`), append `-resort`.

`ResortSlug.MakeUnique(string slug, IReadOnlyCollection<string> taken, string ownSlug)`:
- If `slug` equals `ownSlug` or is not taken, return it.
- Otherwise try `slug-2`, `slug-3`, … and shorten the base (again cutting at a `-` where possible) so the whole slug stays within 40 characters.
- The comparison ignores case, because Windows and macOS file systems usually do too.

*Alternative:* hash-based slugs (`a7f3c9`). Rejected: the file name should be recognisable to the player.

### 4. Slug follows the name

Each rename re-derives the slug. The own current slug never counts as taken, so renaming "Alpenrose" to "Alpenrose " (or anything that gives the same slug) keeps it.
*Alternative:* fix the slug at the first save. That is simpler for #5, but the file would no longer match the name. It is kept as an open question. Changing it later means #5 ignores `ResortRenamed`.

### 5. Default name

`ResortIdentity.NewGame(taken)` gives "New Resort" with `MakeUnique("new-resort", taken, null)`. `GameSceneController` creates it when it creates the session for a new game, using `ISaveCatalog.Slugs`.

### 6. Save catalog gains slugs

`ISaveCatalog` gets `IReadOnlyCollection<string> Slugs`. `EmptySaveCatalog` returns an empty set, and #5's file-backed catalog lists `*.mgl` names. `HasAnySave` stays.

### 7. Resort pill and menu in the HUD

`GameHud.uxml` gets a `resort-pill` `Button` as the first child of `hud-top-right`, with `hud-pill` styling, a resort icon, the caption "Resort" and a chevron. The drop-down is a `resort-menu` panel in the top area's overlay layer, placed in absolute position under the pill's right edge on `GeometryChangedEvent`. It grows downward and is clamped inside the safe area.

Each menu entry is a `Button` row with an icon and a label, at least 44 px tall and at least as wide as the pill. `ResortMenuController` builds the entries from a small list (`ResortMenuEntry { Id, Label, Icon, Action }`), so #5 adds Save by adding one entry.

The chevron rotates 180° while the menu is open, and the pill takes the selected class. Open and close use the HUD's existing `hud-fade` transition (opacity and translate, 150–250 ms) with `display: none` at the end, so a closed menu picks nothing.

### 8. One top popup at a time

A small `HudPopups` coordinator (plain C#, in `Mogul.UI.Hud`) holds the currently open popup (`ResortMenu`, `NotificationDrawer` or `BuildRow`). Opening one closes the others. The notification drawer and the build menu controllers register with it, which changes one line in each.

Outside taps are caught by a full-screen transparent `dismiss-layer` under the menu. It picks only while the menu is open: a tap on it closes the menu and is consumed, so it does not reach the 3D world. Escape is handled with `NavigationCancelEvent`.

### 9. Resort settings panel

`ResortSettingsPanel.uxml` is a modal panel centred in the safe area over a scrim. It has a `dusk` title bar ("Resort settings", in `gold`), a `TextField` (`maxLength` 60, so a paste can be trimmed and then validated), a validation `Label`, a caption `Save file: {slug}.mgl` that updates on `ChangeEvent`, and Apply / Cancel buttons.
- The preview uses the same `MakeUnique` call as Apply, so what it shows is what the player gets.
- Enter (`NavigationSubmitEvent` or KeyDown Return) applies and Escape cancels.
- On open, the field is focused with its text selected.

### 10. Keyboard shortcuts suspended while typing

While any `TextField` in the HUD has focus, `CameraInput` and other game shortcuts must ignore keys. `UiService` exposes `IsTextInputFocused` (true between `FocusInEvent` and `FocusOutEvent` on a `TextField`). `CameraInput` already checks `HudPointerQuery` for pointer input, and gains the same check for keyboard input.

### 11. Fit in narrow windows

The right slot now holds three pills. At 4:3 at the largest UI scale, the centre slot can fall below 240 px sooner. The existing wrap rule moves the notification line to a second row, and the right slot itself never wraps. The play-mode layout test is extended to assert that no element overlaps any other, with the Resort pill included.

## Risks / Trade-offs

- [The pill caption "Resort" never shows the name] → It is cheap to change later. Kept as an open question.
- [Renaming moves the save file (#5)] → Done as one atomic move by #5. If it fails, the old file stays and the player is told.
- [The `TextField` on-screen keyboard on touch platforms is untested on desktop] → UI Toolkit raises `TouchScreenKeyboard` itself. The play-mode test covers focus only. The mobile port checks the real keyboard.
- [The dismiss layer could swallow a tap the player meant for the world] → Only while the menu is open, which matches the usual drop-down behaviour.

## Migration Plan

This is greenfield: no data exists yet. Rollback is reverting this change's commits.

## Open Questions

- Should the pill show the resort name instead of "Resort"?
- Should the slug be fixed at the first save instead of following renames?
- Should New game ask for a name?
- Which entries should the Resort menu gain later? Should the bottom-left Main menu button move into it?
