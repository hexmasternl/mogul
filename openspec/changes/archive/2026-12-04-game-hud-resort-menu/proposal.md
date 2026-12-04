# Proposal

> GitHub issue: [#4 [Hud] - Resort menu with resort name settings](https://github.com/hexmasternl/mogul/issues/4)

## Why

The resort has no identity yet: there is no name, and nothing a save file could be called. The player should be able to name their resort, and the save system (#5) needs a stable, file-safe and unique key for each resort to use as the save file name. The HUD also has no home for resort-level actions (settings now, and later saving, finances and statistics). A **Resort** pill in the top bar gives both a single, touch-friendly entry point.

## What Changes

- A **Resort pill** in the HUD's top-right group, directly left of the weather pill. It uses the same pill styling, shows the caption **Resort** and a down-chevron, and the whole pill is one button.
- Tapping the pill opens the **Resort menu**, which drops down below it. The first entry is **Settings**. The menu closes when the player taps the pill again, chooses an entry, taps outside or presses Escape. Only one top popup is open at a time: opening the menu closes the expanded notification drawer and the build row, and the reverse is also true.
- **Settings** opens the **Resort settings** panel, with a **Resort name** field, a live preview of the save file name (`Save file: alpenrose.mgl`), and **Apply** / **Cancel**. Names are trimmed and their spaces collapsed, and must be 1 to 40 characters long. While the field has focus, game keyboard shortcuts are suspended.
- A **resort identity** (name and slug) is held in the game session. A new game starts as **"New Resort"** with a unique slug.
- **Slugs** are derived automatically from the name:
  - accents are stripped and a few letters are transliterated
  - the result is lowercase `a–z0–9` separated by single hyphens, at most 40 characters
  - `resort` is used when nothing is left, and reserved Windows device names are avoided
  - a `-2`, `-3`, … suffix makes the slug unique among the player's saved resorts
- Renaming re-derives the slug and raises a **resort renamed** event (old slug, new slug), which the save system uses to move the file.

Out of scope:
- other Resort-menu entries (Save comes with #5)
- asking for a name at New game
- showing the name in the pill
- writing anything to disk

## Capabilities

### New Capabilities

- `resort-menu`: the Resort pill, the drop-down Resort menu and the Resort settings panel. Covers their placement and fit next to the other HUD pills, how they open and close by mouse, touch and keyboard, name entry and validation, and the live save-file preview.
- `resort-identity`: the resort's name and slug. Covers the default name, the name rules, slug derivation, uniqueness among saved resorts, and the rename event.

### Modified Capabilities

None. The HUD capabilities (`game-hud`, `player-notifications`, `build-menu`) come from the in-flight change `game-player-hud` and are not yet in `openspec/specs/`. The Resort pill sits left of the weather pill, so the existing "HUD placement" requirement (weather pill directly left of the visitors pill, visitors pill nearest the right edge) still holds unchanged. The no-overlap requirement for every window shape now has one more pill to fit, which this change's `resort-menu` spec re-states for the new pill.

## Impact

- **Depends on** `game-player-hud` (HUD document, pill styles, top bar layout, notification drawer, build row) and `game-engine-scaffolding` (`ISaveCatalog`, panels, tokens). Apply after them, and archive after them.
- **Depended on by** #5 (save game), which uses the slug as the file name and the rename event to move the file.
- **Code:**
  - `Mogul.Simulation` gains `ResortIdentity`, the slug rules (`ResortSlug`), the default name and a rename command and event on `GameSession`.
  - `Mogul.UI` gains the Resort pill and menu in `GameHud.uxml`, a `ResortMenuController`, the `ResortSettingsPanel` (UXML/USS), and a popup coordinator so only one top popup is open.
  - `ISaveCatalog` gains the set of slugs already in use (empty until #5).
- **Assets:** two icons (resort, settings) drawn to the design system's icon rule (2 px line, 24 px grid).
- **Tests:**
  - edit-mode tests for the name rules, slug derivation and uniqueness
  - play-mode tests for placement, no overlap at 4:3 at the largest UI scale, menu open and close, the panel, keyboard focus suspension and 44 px targets

## Assumptions & open questions

- **Assumption:** the pill caption is "Resort" (as asked), not the resort name.
- **Assumption:** the slug is re-derived on every rename, so the save file follows the name. The alternative, fixing the slug at the first save, is noted in design.md.
- **Assumption:** the default name is "New Resort", and New game does not prompt for a name.
- **Assumption:** the game is not paused while the panel is open (there are no time controls yet).
- **Open question:** which entries should the Resort menu gain later (Finances, Statistics, Save, Load, Quit to menu)? Should the bottom-left Main menu button move into it?
