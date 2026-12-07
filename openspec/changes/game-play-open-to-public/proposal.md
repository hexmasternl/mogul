# Proposal

> GitHub issue: [#30 [Game] - Player opens and closes the resort to the public (Resort pill shows open, closed or paused)](https://github.com/hexmasternl/mogul/issues/30)

## Why

The resort opens by itself today. The automatic opening implemented under `game-play-resort-opening` opens it on the first day it is ready (a ski loop plus an apartment, hotel or parking lot), or on the first Saturday of December at the latest. The player can't keep a ready resort closed while finishing a build, and can't choose the moment the first guests come. `docs/seasons.md` §6 already names a player control as the planned replacement. The HUD also gives no sign of whether the resort is open, or whether time is running.

## What Changes

- **Open to public switch:** the Resort settings panel gets an **Open to public** switch with a text state ("Open" / "Closed"). It acts at once, separately from the name's Apply / Cancel. A new game starts closed. When the player opens a resort that is not ready, the panel shows a text hint.
- **Arrivals follow the switch:** while the resort is closed, the visitor generator creates no new stay guests or day visitors. Guests who are already there finish their stay.
- **BREAKING: no automatic opening.** The readiness trigger and the first-Saturday-of-December fallback are removed. The first time the player opens the resort in a season, that day becomes the season's opening day. The same-day generation, the 7-day first-week guarantee and the "<resort> is open" notification follow from that first opening only. Reopening in the same season gives none of them again, and never more than one generation per day.
- **Open state carries over** between seasons. Off-season demand is 0, so nobody comes in summer either way.
- **Resort pill status colour:** the pill's resort icon is red when the resort is closed, orange when game time is paused (whatever the open state), and green when it is open and time runs. The Resort menu shows the same status as text.
- **Saving:** the open state is saved. The save format goes up by one version, and older saves are migrated (see design §6).
- **Docs:** `docs/seasons.md` §6 and `docs/visitors.md` describe the player-controlled opening.

Out of scope: a scheduled opening or closing date, a snow-base check, sending guests home or stopping lifts on closing, reputation effects of closing, and the time controls themselves (#29).

## Capabilities

### New Capabilities

- `resort-opening`: whether the resort is open to the public. It covers the player-set open state, gating arrivals on it, what the first opening of a season triggers (opening day, same-day arrivals, first-week guarantee, notification), and saving with migration. The automatic opening implemented on `development` never had a synced spec, so this capability is new.

### Modified Capabilities

- `resort-menu`: the Resort settings panel gets the Open to public switch and the not-ready hint, the Resort pill's icon shows the resort status by colour, and the Resort menu shows the status as text.

## Impact

- **Code:** `Mogul.Simulation.Visitors`: `VisitorSystem.Opening.cs` and `SeasonOpening` lose the readiness and fallback trigger and gain a player-set open flag. `VisitorSystem.Generator` gates on it. `GameSession` gets a command to set it. On the UI side: `ResortSettingsPanel` (uxml/uss/cs), `ResortMenuController` (status line, pill icon class), `GameHud.uss` / `HudIcons.uss` (icon tint classes).
- **Saving:** `VisitorsSnapshot` / `SaveFormat` get a new format version with a migration from 11 and older.
- **Tests:** `ResortOpeningTests`, `ResortOpeningPlayTests` and `ResortOpeningScenarioTests` currently expect the automatic opening. They are rewritten to open the resort through the new command. `VisitorGeneratorTests` and any test that expects arrivals without an explicit opening need the same treatment.
- **Related changes:**
  - `game-play-resort-opening`: only its `tasks.md` is left; its code is what this change replaces. Archive or drop that folder alongside this change.
  - `game-play-first-season-demand` (not applied) removes the preparation phase and the first-Saturday `OpeningDay`. The two changes fit together: demand decides how many guests could come, the switch decides whether any come at all. Whichever lands second drops the remaining `OpeningDay` use.
  - #29 (time controls) provides the paused state behind the orange icon. Until it lands, paused means a simulation speed of 0. #29 and this change may both bump the save format, and whichever lands second takes the next free version.
- **Docs:** `docs/seasons.md` §6, `docs/visitors.md`.

## Assumptions & open questions

- **Assumption:** the switch acts at once, separately from the name's Apply / Cancel. Cancel does not undo it.
- **Assumption:** closing only stops new arrivals. Stay guests finish their booked stay, day visitors leave at the usual time, and lifts keep running for them.
- **Assumption:** the same-day generation, first-week guarantee and opening notification stay, triggered by the first player opening in a season. Reopening in the same season triggers none of them, and there is never more than one generation run per day.
- **Assumption:** the open state carries over into the next season.
- **Assumption:** opening an unready resort is allowed, with a text hint, not blocked.
- **Assumption:** the colour tokens are `invalid` (red), `ember` (orange) and `valid` (green), day and night variants. Their contrast against the pill body is checked during implementation.
- **Open question:** should the first-lift tutorial tell the player to open the resort?
- **Open question:** should closing mid-season, or keeping an unready resort open, affect reputation?
