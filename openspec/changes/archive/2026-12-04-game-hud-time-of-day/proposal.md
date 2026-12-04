# Proposal

> GitHub issue: [#16 [HUD] - Game clock with day/night cycle and a time pill on the HUD](https://github.com/hexmasternl/mogul/issues/16)

## Why

The resort has no sense of time. There is no date, no time of day, and the sun hangs at a fixed afternoon angle. Lift hours, guest arrivals, daily income, upkeep and snow all depend on the date and the hour (`docs/seasons.md`, `docs/simulator.md` §2). The player also needs to see at a glance what day and time it is. The simulation already runs on a fixed-step clock, the HUD has its pills, and saving works, so a calendar can now be added on top. It drives the scene lighting, appears in a time pill, and is saved with the game.

## What Changes

- **Game calendar and clock** in the simulation:
  - A new game starts on **Sunday 1 November 2026 at 08:00**.
  - Time is counted in whole game seconds and advanced by the fixed simulation steps, so it is deterministic and stops when the game is paused.
  - The date follows the Gregorian calendar, including leap years.
  - Summer time follows the European rule from seasons.md §3.
- **Default rate of 60×:** one real second is one game minute while the day runs. The rate is a single tunable value. The clock exposes pause and a speed factor for the later speed controls.
- **Game day 08:00–21:00:** when the clock reaches 21:00, the night is fast-forwarded to 08:00 the next morning in about 10 real seconds, and the date advances.
- **Daylight cycle:**
  - The sun's elevation and azimuth are calculated for 46°N on the current date and minute (NOAA approximation, seasons.md §3).
  - They drive the scene's sun light (direction, intensity, colour), the ambient light and the sky.
  - It is dark while the sun is down, there is twilight around sunrise and sunset, and the light is warm at low sun.
  - Sun times change with the date.
- **Time pill** in the HUD's top-right group, between the Resort pill and the weather pill. It shows the weekday, day and month, and the 24-hour time (`Sun 1 Nov · 08:00`), with a sun or moon icon. The pill is a read-out only.
- **Saving:**
  - The calendar time and the partial step are saved (save format version 2), and Continue resumes at the same moment.
  - Version-1 saves are migrated to 1 November 2026, 08:00.

Out of scope:
- pause, speed and "skip to morning" buttons
- a calendar or forecast panel
- lift opening hours
- season phases, the season end and the off-season
- switching the UI theme at dusk
- night skiing and floodlights
- moonlight
- moving the snowfall placeholder clock onto the calendar
- localised date formats

## Capabilities

### New Capabilities

- `game-clock`: the game's calendar date and time of day. Covers the start moment, the rate (60× by default), pause and speed factor, the 08:00–21:00 game day with the night fast-forward, calendar rules (rollover, leap years, summer time), and saving and restoring the clock.
- `daylight-cycle`: the sun position for the date and time at the reference latitude, the derived sunrise, sunset and twilight times, and how they drive the scene's sun light, ambient light and sky.
- `time-pill`: the HUD read-out of date and time. Covers its placement between the Resort and weather pills, its format, the sun/moon indicator, how often it updates, and how it fits with the other pills at every window shape.

### Modified Capabilities

None in `openspec/specs/`. The HUD (`game-hud`) and the Resort pill (`resort-menu`) are still in the in-flight changes `game-player-hud` and `game-hud-resort-menu`, and saving (`save-game`) is in `game-save-game`. The `resort-menu` requirement "Resort pill … directly left of the weather pill" no longer holds once the time pill sits between them. This change's `time-pill` spec states the new order (Resort · Time · Weather · Visitors). The `resort-menu` scenario should be updated when that change is archived, or when this one is archived after it. The save format version bump is covered by the `game-clock` save requirements.

## Impact

- **Depends on:**
  - `game-player-hud` (HUD document and pill styles)
  - `game-hud-resort-menu` (Resort pill)
  - `game-save-game` (save format, snapshot and migrations)
  - `game-engine-scaffolding` (Game scene, `Sun` light, tokens)

  Apply after them.
- **Code:**
  - `Mogul.Simulation` gains `Time/GameCalendar` (game seconds since the epoch, day and night rates, the night window, date parts and summer time) and `Time/SunPosition` (NOAA elevation and azimuth, and sunrise and sunset searches). `GameSession` owns the calendar and advances it with each fixed step.
  - `Mogul.Presentation` gains a `DaylightPresenter` that sets the `Sun` light, the ambient light and the sky from the sun position each frame, interpolated between steps.
  - `Mogul.UI` gains a `TimePillController` and the `time-pill` element in `GameHud.uxml`.
- **Saving:** `SaveFormat.Current` goes from 1 to 2 with a `CalendarSnapshot` and a v1→v2 migration.
- **Assets:** sun and moon HUD icons (24 px grid, 2 px line).
- **Docs:** `docs/seasons.md` §2 should note the 60× default and the fixed 08:00–21:00 day once the team confirms them (see open questions). This change doesn't edit the docs itself.
- **Tests:**
  - edit-mode tests for calendar rollover, the night fast-forward, sun times against the seasons.md §3 table, formatting and the save round trip and migration
  - play-mode tests for pill placement, no overlap at 4:3 at the largest UI scale, and lighting at night versus noon

## Assumptions & open questions

- **Assumption:** calendar time runs at 60 game seconds per simulation second, separate from physical motion. Lifts, cabins and snow keep moving at real-time speed until the simulator's game-time model (simulator.md §3) is built out. Otherwise a 60× rate would make lifts visibly run 60 times too fast.
- **Assumption:** the clock uses 24-hour time (`08:00`, `21:00`), as seasons.md does. The issue mixes AM/PM with 24-hour times.
- **Assumption:** the night is fast-forwarded in about 10 real seconds rather than cut, following seasons.md §2.
- **Assumption:** the pill shows weekday, day and month without the year or season.
- **Assumption:** the issue's 60× rate and 08:00–21:00 day replace the starting values in seasons.md §2 (2 game minutes per second, nights fast-forwarded from lift closing).
- **Open question (needs a decision):** the issue describes a dark start with sunrise around 09:00 and sunset around 16:30. The seasons.md astronomy (46°N, solar time + 30 min) gives a sunrise of 07:09 and a sunset of 17:18 on 1 November, with sunrise no later than about 08:09 (21 December).
  - This change follows seasons.md. Terrain shadows still keep the valley floor in shade after sunrise.
  - If a dark 08:00 is wanted, the clock offset can be raised (one constant), or the astronomy replaced by a stylised curve (see design.md).
- **Open question:** should seasons.md §2 be updated to the 60× rate and the 08:00–21:00 day?
- **Open question:** what happens on 30 April? For now the calendar carries on past the season end.

## Outcome of the open questions (recorded while applying)

Decided during the unattended apply (auto-coder session ufkm); the team can revisit each one without API changes.

- **Sunrise versus the issue (design §9):** kept the seasons.md astronomy. `GameClockSettings.ClockOffsetMinutes` stays +30 min, so 1 November has sunrise at 07:09 and sunset at 17:18. The sun model matches every row of the seasons.md §3 table within a minute (edit-mode test). An 08:00 game start is therefore just after sunrise: low, golden light with the valley floor still in terrain shadow. If the team wants the issue's darker start, raising `ClockOffsetMinutes` (one constant) shifts every sun time later.
- **seasons.md §2 rate and day window:** the code uses the issue's values: `DayRate` 60 (one game minute per real second), a game day from 08:00 to 21:00 (13 real minutes), and `NightRealSeconds` 10. They are constants in `GameClockSettings`. This change does not edit `docs/seasons.md`. **Docs follow-up:** once the team confirms these values, update seasons.md §2 (the clock-and-speed table and "an 8-hour skiing day takes about 4 real minutes") to the 60× rate and the fixed 08:00–21:00 day.
- **30 April:** the calendar carries on past the season end into May and beyond, with summer time ending on the last Sunday of October. The season end and the off-season belong to a later change (seasons.md §6–§7).
- **Save format:** `SaveFormat.Current` was already 3 when this change was applied (service buildings, ski schools), so the calendar became format **4** with a v3→v4 migration that sets 1 November 2026, 08:00, instead of the 2 and v1→v2 named in design §8. Older files reach it through the existing migration chain.
