# Tasks

## 1. Resort identity (Simulation)

- [x] 1.1 Add `Mogul.Simulation/Resort/` with `ResortName` (`Normalise`, `Validate` → `Ok` / `Empty` / `TooLong`, counted in text elements) and `ResortSlug` (`From`, `MakeUnique`), following design §2–§3.
  - Verify with edit-mode tests covering every scenario in the `resort-identity` spec:
    - accents, punctuation, transliteration, the empty result and reserved names
    - the length cut at a hyphen and the hard cut
    - suffixes `-2` and `-3`, a suffix within 40 characters, the case-insensitive match and the own slug
- [x] 1.2 Add the `ResortIdentity` record, `ResortIdentity.NewGame(taken)` and the `ResortRenamed` event args. Add `Resort`, `Rename(name, takenSlugs)` (result `Renamed` / `Unchanged` / `Invalid(reason)`) and `event ResortRenamed` to `GameSession` (design §1, §5).
  - Verify with edit-mode tests:
    - a new game is "New Resort" / `new-resort`, or `new-resort-2` when taken
    - a rename raises the event with the old and new slug
    - an unchanged rename raises nothing
    - an invalid rename changes nothing
    - the assembly-boundary test still passes

## 2. Save catalog slugs

- [x] 2.1 Add `IReadOnlyCollection<string> Slugs` to `ISaveCatalog`, empty in `EmptySaveCatalog`. Create the session's identity with `ResortIdentity.NewGame(catalog.Slugs)` where `GameSceneController` creates the game (design §5, §6).
  - Verify: a play-mode test that starting a new game gives "New Resort".

## 3. Resort pill and menu (UI)

- [x] 3.1 Draw the resort, settings and chevron icons (24 px grid, 2 px line) under `Content/UI/Icons/`, tinted from USS tokens.
- [x] 3.2 Add the `resort-pill` button as the first child of `hud-top-right` in `GameHud.uxml`, and add the `resort-menu` panel and the `dismiss-layer` to the top overlay, with styles in the HUD USS (design §7).
  - Verify with play-mode tests:
    - the pill sits directly left of the weather pill at 1920×1080
    - the pill and its menu entries are at least 44×44 reference pixels
    - the narrow-window test (1440×1080 at the largest UI scale) passes with no overlaps, now including the Resort pill
- [x] 3.3 Add `ResortMenuController` with the entry list (Settings first), open and close on pill tap, entry choice, outside tap (consumed) and Escape, and the chevron and selected states (design §7, §8).
  - Verify with play-mode tests for each scenario under "Resort menu opens downward" and "Resort menu closes", including that an outside tap does not reach the world (`HudPointerQuery`) and that hover does not open the menu.
- [x] 3.4 Add the `HudPopups` coordinator, and register the Resort menu, the notification drawer and the build row with it (design §8).
  - Verify with play-mode tests:
    - opening the menu collapses an expanded drawer
    - tapping Build closes the menu
    - opening the drawer closes the menu

## 4. Resort settings panel (UI)

- [x] 4.1 Add `ResortSettingsPanel.uxml`/USS/controller (design §9). It has:
  - a modal over a scrim, with a `dusk` title bar
  - a name field that is focused with its text selected
  - a validation message
  - a live `Save file: <slug>.mgl` caption that uses the same `MakeUnique` call as Apply
  - Apply / Cancel, with Enter and Escape as shortcuts
  - Verify with play-mode tests for every scenario under "Resort settings panel", "Live save-file preview", "Apply and Cancel" and "Invalid names cannot be applied".
- [x] 4.2 Add `UiService.IsTextInputFocused`, and make `CameraInput` ignore keyboard input while it is true (design §10).
  - Verify: a play-mode test where typing "wasd" in the focused field leaves the camera where it was.

## 5. Docs and checks

- [x] 5.1 Add the Resort pill and menu to the HUD section of the design docs where the HUD is described (`docs/game-plan.md` §14, UI notes). Note the resort name and slug for the save system (`docs/engine.md` §7, Saving row).
- [x] 5.2 Re-run the HUD profiling test, and check the HUD still stays within the 1 ms UI budget with the menu closed and with it open.
  - Result: HUD tick average 1.2 µs (worst 4.0 µs) with the menu closed, 1.2 µs (worst 1.0 µs) with it open, over 239 frames (`HudPerformanceTests`, batch play mode).
