# Proposal

> GitHub issue: [#83 [Game] - Achievements: feats across games, main-menu panel and platform hook](https://github.com/hexmasternl/mogul/issues/83)

## Why

Milestones guide the player inside one resort, but they live in the save and start over with every new game. Nothing rewards play across games or gives a reason to try a harder start, a different map or a season without a single breakdown. Achievements fill that gap: feats unlocked once and kept for good, visible from the main menu, and shaped so that each one maps onto a platform achievement (Steam) when the game gets a store.

## What Changes

- **Achievement catalogue:** a code-side table (like `MilestoneCatalogue`) of at least 20 achievements. Each row has a stable id (the future platform API name), name, description, icon id, condition, optional target for counted achievements and a hidden flag. A test checks the table.
- **Conditions and evaluation:** conditions read metrics of the running game (lifts by kind, top-station altitude, slopes, daily and season visitors, stars, reputation, balance, loans, breakdowns, areas, research, seasons, hotels, rescues). They are evaluated at the milestone moments (every night, after a build) and at the season end. An achievement unlocks once, for good.
- **Player profile store:** `achievements.json` in the player data folder, next to `settings.json`, holds the unlock date per id and the best progress per counted achievement. Atomic writes; a missing or damaged file is read as empty and never crashes the game.
- **Eligibility:** each game carries an "achievements enabled" flag in its save. It is on by default, sandbox mode (#81) turns it off at game start, and using a developer debug cheat turns it off for good. Ineligible games unlock nothing and raise no progress.
- **Unlock notification:** an Info notification "Achievement unlocked: <name>" through the existing notification pill.
- **Achievements panel:** an Achievements button in the main menu opens a panel with the unlocked count and one row per achievement (icon, name, description, locked / unlocked with date / progress bar, hidden rows masked). Touch-ready, Back and Escape close it.
- **Platform hook:** an `IAchievementPlatform` interface (unlock, set progress) with a local-only default. Every unlock goes through it, and local unlocks are re-pushed at startup so a store added later catches up.

Out of scope: the Steam implementation, cloud sync, several local profiles, in-game rewards for achievements, an in-game achievements view, and the sandbox / scenario / difficulty options themselves (#81).

This is post-MVP work (game plan §15 does not list achievements).

## Capabilities

### New Capabilities

- `achievements`: the catalogue, conditions and evaluation, unlocking, the player profile store, eligibility (sandbox and debug cheats), the unlock notification and the platform interface.
- `achievements-panel`: the main-menu Achievements button and panel with its locked, unlocked, hidden and progress states, layout and input.

### Modified Capabilities

None in `openspec/specs/`. The `main-menu` capability is still introduced by the open change `game-engine-scaffolding` (the code already has the menu); the Achievements button is specified in `achievements-panel` instead of as a delta to a spec that does not exist yet. The eligibility flag is specified in `achievements` and stored through the save format's usual versioning.

## Impact

- **Simulation:** new `Mogul.Simulation.Achievements` (`AchievementCatalogue`, `AchievementDefinition`, `AchievementMetrics`, `AchievementSystem`) wired into `GameSession`, reusing `MilestoneContext`-style read access; a season-visitor count and a season breakdown count if the statistics do not already give them.
- **Profile:** `AchievementStore` (JSON, atomic write) and `AchievementProfile` in a place both the menu and the game scene reach (`AppRoot` services, like `SettingsService`).
- **Platform:** `IAchievementPlatform` and `LocalAchievementPlatform`.
- **Saving:** `SaveFormat.Current` bumps by one for the eligibility flag; older saves load as eligible.
- **Debug:** the HUD debug panel's money buttons (and later cheats) mark the game ineligible.
- **UI:** a fifth main-menu button and an `AchievementsPanel` (UXML/USS on design-system tokens), plus badge icons for the launch set. The `mogul-design-critic` agent reviews them.
- **Related:** #81 / `game-play-new-game-setup` sets the eligibility flag for sandbox games; `game-play-map-selection` means altitude achievements use the map's own summit band, not fixed metres; `game-main-menu-improvements` changes the menu layout the button joins.

## Assumptions & open questions

- Assumed: one local player profile per OS user; no profile picker.
- Assumed: unlock announcements reuse the notification pill instead of a separate toast widget.
- Assumed: counted achievements show the best value reached in any single eligible game, not a sum over games. Open: should some be cumulative over all games?
- Assumed: a debug cheat makes the game ineligible for good; debug cheats exist only in the editor and development builds.
- Assumed: difficulty (#81) does not change which achievements are available; only sandbox mode switches them off. Open: should scenarios or the hardest difficulty get achievements of their own?
- Assumed: older saves load as eligible; achievements are evaluated only while a game runs.
- Open: the final list, names and targets are starting values to tune after playtests.
- Open: badge icon style (proposed: one shared badge frame with a line icon per achievement).
- Overlap: #81 is triaged at the same time. This change owns the eligibility flag; #81 only sets it for sandbox games. If #81 lands first it can leave a "sandbox" marker in the save that this change reads.
