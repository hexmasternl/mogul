# Design

## Context

Proposal.md (Why) explains the motivation. Here is what is on `development` today. It was implemented under `game-play-resort-opening`, whose proposal and spec were later reworked into `game-play-first-season-demand`, so only its `tasks.md` remains:

- `SeasonOpening` (season year, `Open`, `OpeningDay`, `GuaranteeDaysLeft`, `Announced`) is owned by `VisitorSystem` and saved as `VisitorsSnapshot.Opening` in format 11.
- `VisitorSystem.UpdateOpening` opens the resort on the first ready day (`IsReady`: ski loop plus an accommodation or a parking lot), or on the first Saturday of December (`SeasonDemand.OpeningDay`). It starts a new, closed record each November. `CheckOpening` runs at the start of every `Step` and does a same-day `Generate(sameDay: true)` when the resort opens between 06:00 and 20:00. `Generate` also calls `UpdateOpening` at 06:00.
- `PhaseOn(day)` returns the season demand counted from the opening date, or 0 without one. The guarantee and `Announce` hang off `Opening`.
- On the HUD, `ResortMenuController` owns the Resort pill (`resort-pill`, icon `hud-icon--resort`) and the drop-down menu. `ResortSettingsPanel` (uxml/uss/cs) holds the name field with Apply / Cancel. `GameSession.Rename` is the pattern for player commands on the session.

## Goals / Non-Goals

**Goals:**
- The player alone decides whether the resort is open. A new game starts closed.
- The opening extras (opening day, same-day arrivals, guarantee, notification) still work, now driven by the player's first opening of a season.
- The HUD shows closed, open and paused at a glance, never by colour alone.
- Arrivals stay deterministic, and older saves migrate.

**Non-Goals:** scheduled opening or closing dates, a snow-base check, evicting guests or stopping lifts on closing, reputation effects, the time controls (#29).

## Decisions

### 1. A player-set flag on the visitor system

`VisitorSystem` gets `bool OpenToPublic` (saved). It is the single source of truth for "open", kept separate from the per-season `SeasonOpening` record. `SeasonOpening.Open` keeps its meaning of "has opened this season" (the record exists for this season and has an `OpeningDay`). `GameSession.SetOpenToPublic(bool)` sets the flag and raises `ResortOpenChanged` for the HUD. Like `Rename`, it is a session command, so it works while time is paused.

*Alternative:* reuse `SeasonOpening.Open` as the switch. Rejected: the season record resets each November, but the player's choice must carry over (proposal assumption). And "opened this season" is still needed to decide whether the extras fire.

### 2. Opening effects are applied by the simulation, not the command

The command only flips the flag. At the start of the next `Step`, `CheckOpening` (rewritten) sees `OpenToPublic` with no opening this season. It then records the opening (`OpeningDay = today`, `GuaranteeDaysLeft = GuaranteeDays`, `Announced = false`) and runs the same-day generation if allowed (§3). This keeps all simulation changes on the step path and deterministic: the same commands at the same steps give the same visitors. While paused, nothing happens until time runs again. The opening day is then the day time resumes, which is the same day unless the pause spans midnight, and that can't happen while paused.

`UpdateOpening`, `IsReady`-as-trigger and the `OpeningDay` fallback are removed from the opening path. `IsReady` stays as a public query for the not-ready hint. From May to October no opening is recorded: the flag can be on, but `PhaseOn` is 0. A new season record starts closed in November as now. If the flag is already on then, the first step in November records the opening on 1 November with its extras. This follows from "open carries over": the player left it open.

### 3. At most one generation per day

A new saved field `LastGeneratedDay` (long, -1 at start) records the day of the last generation run, whether 06:00 or same-day. The 06:00 run happens only while `OpenToPublic` is on, and sets the field. When the resort opens (first opening or a reopening) before 20:00 and `LastGeneratedDay < today`, a same-day run happens. Toggling therefore never gives a second run on a day. A reopening on a later day simply waits for that day's run: a same-day run if none ran yet and it is before 20:00, otherwise the next 06:00.

*Alternative:* allow same-day runs only for the first opening. Rejected: a player who closes over the weekend and reopens on Tuesday at 09:00 would get no arrivals until Wednesday, for no clear reason.

### 4. Gating arrivals

`Generate` returns early when `OpenToPublic` is off. Nothing else in the visitor system checks the flag: groups already there keep their routine, departures and day-visitor leaving times. The guarantee applies on a run when `today − OpeningDay < GuaranteeDays`. The run then sets `GuaranteeDaysLeft` from that difference instead of decrementing it, so days spent closed in the first week skip their guarantee without extending the week.

### 5. Season demand

`PhaseOn` keeps using the season's opening date. Before the first opening of a season it returns 0, and from the opening day on it returns `SeasonDemand.On(date, openingDate)`. If `game-play-first-season-demand` lands first and removes the preparation phase, `PhaseOn` just uses its demand table, and the flag (§4) is still what keeps a closed resort empty. Whichever change lands second removes the remaining `OpeningDay` / `OpeningEarliestDecemberDay` use.

### 6. Saving and migration

`VisitorsSnapshot` gets `OpenToPublic` and `LastGeneratedDay`. `SaveFormat.Current` goes up by one, to 12 unless #29 has taken it first, in which case the next free version is used. The migration from the previous version sets:

- `OpenToPublic = Visitors.Opening.Open` when an opening record exists (format 11).
- Without a record (format 10 and older): `OpenToPublic = true` when the save's date is on or after the first Saturday of December of its season, or in January to April. This was the old rule for "already open". Otherwise false. The opening record is then built the same way `RestoreOpening` does today for a late opening (no announcement).
- `LastGeneratedDay = the save's day` when its time is past 06:00 and the resort is open, otherwise -1. This way loading doesn't cause an extra run.

The `[NotSaved]` reflection test covers the new fields. `_migrateOpening` and its late-opening branch go away once the migration does this work.

### 7. HUD: pill colour and status line

`ResortMenuController` gets a `ResortStatus` (Closed, Open, Paused) computed from `session.Visitors.OpenToPublic` and the simulation speed. Paused means speed 0 now, and #29's paused state once it exists. Paused wins over the open state. It is updated on `ResortOpenChanged`, on speed changes and once per HUD refresh. The icon gets one of `resort-pill__icon--closed|open|paused`, which tint the icon (`-unity-background-image-tint-color`) with `--color-invalid`, `--color-valid` and `--color-ember`, so day and night themes follow the tokens. The menu gets a non-focusable label above Settings with the status text ("Closed to public" / "Open to public", plus " · Paused").

*Alternative:* a coloured dot next to the caption. Rejected: the issue asks for the icon colour, and a dot adds width to a HUD that must fit at 1440×1080 at the largest scale.

### 8. Settings panel switch

`ResortSettingsPanel.uxml` gets a row under the save-file caption: label "Open to public", a `Toggle` styled as a switch (the `radius-pill` track from the design system), and a text label "Open" / "Closed". The whole row is the 44 px hit target. A value change calls `session.SetOpenToPublic` at once. Apply and Cancel keep acting on the name only. Enter on a focused switch toggles it instead of applying, so the panel's Enter-to-apply handler ignores events from the switch, the same way it already does for the buttons. The not-ready hint is a caption under the row, shown when `OpenToPublic && !VisitorSystem.IsReady(world)`, and refreshed when the panel opens and on each network rebuild while it is open.

## Risks / Trade-offs

- [Players don't find the switch, so no guests ever come] → The pill is red from the start, and the menu says "Closed to public". The open question about the first-lift tutorial covers a prompt. A follow-up could raise a one-off notification once the resort is ready but closed.
- [Closing and reopening to farm the guarantee or the same-day run] → One run per day (§3) and one guarantee per season (§2) prevent it.
- [Tests and scenarios rely on automatic opening] → Rewritten to call `SetOpenToPublic(true)`. The edit-mode fake world gets a helper for it.
- [Overlap with #29 on paused state and save version] → §6 and §7 are written to work with either order.

## Migration Plan

Old saves are migrated on load (§6). No data is lost: the opening record is kept, and the flag is derived from it.

## Open Questions

- Should the first-lift tutorial ask the player to open the resort, or should a notification suggest it once the resort is ready?
- Should closing mid-season, or an open but unready resort, affect reputation?
- Check the contrast of the `ember` and `valid` tints on the pill body (`surface-*`) in both themes during implementation, and pick a darker variant if one fails.
