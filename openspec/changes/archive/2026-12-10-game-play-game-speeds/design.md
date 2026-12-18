# Design

## Context

Time has two bases today (`docs/seasons.md` §2, spec `motion-time`):

- **Motion time**: simulation seconds, advanced in fixed 0.1 s steps (`FixedStepClock.DefaultStepSeconds`). At Play one simulation second is one real second, so lifts and visitors move at real-world speeds.
- **Calendar time**: game seconds in `GameCalendar.GameSeconds` (a `long`). `GameCalendar.AdvanceSeconds` adds `round(DayRate × step)` by day (60 × 0.1 = 6) and `round(NightRate × step)` by night (4 680 × 0.1 = 468), splitting a step that crosses 21:00 or 08:00.

`SimulationRunner.Update` feeds `Time.deltaTime × Speed.Factor` into `GameSession.Advance`, which runs every due fixed step. `GameSpeedControl.DefaultFactors` is `{ 0, 1, 3, 10 }` for `Paused, Play, FastForward, Hyper`. Everything that reads `DayRate` (`VisitorSystem.Step` helper, `MechanicPresenter`) derives from it.

Issue #105 asks for a 15× calendar at Play and speeds of 60×, 120× and 300×.

## Goals / Non-Goals

**Goals**
- Play runs the calendar at 15 game seconds per real second by day, motion unchanged.
- Five speeds: Pause, Play (15×), Fast (60×), Faster (120×), Fastest (300×), identical outcome at every speed.
- No calendar drift from rounding.
- HUD and shortcuts for five speeds, touch-ready, with factor labels.
- Fastest stays within the frame budget with 500 visitors.

**Non-Goals**
- Season or year length, automatic night speed-up (the existing night fast-forward stays).
- Rebalancing money, research, visitor numbers or lift wear for the slower clock.
- Changing the fixed step size.

## Decisions

### 1. `DayRate` = 15, factors relative to Play

`GameClockSettings.DayRate` becomes 15. `GameSpeedControl.DefaultFactors` becomes `{ 0, 1, 4, 8, 20 }`. The HUD shows `factor × DayRate` (15, 60, 120, 300) followed by `×`, computed rather than hard-coded, so tuning either value keeps the labels right.

*Alternative:* keep `DayRate` = 60 and make Play's factor 0.25. Rejected: it would slow motion to a quarter of real time at Play, breaking `motion-time` and `lift-riding`.

`NightRealSeconds` stays 10, so `NightRate` is unchanged and the night takes 10 / factor real seconds (0.5 s at Fastest).

### 2. Calendar carries a fractional remainder

15 × 0.1 = 1.5 game seconds per step. `Math.Round(1.5)` is 2 (banker's rounding), which would run the clock at 20×. The calendar keeps an exact accumulator instead:

- `GameCalendar` keeps `GameSeconds` (whole seconds, as today, read by everything) plus a sub-second remainder.
- Simplest exact form: keep the remainder in **tenths of a game second** (`int`, 0–9), and compute each step's advance as `rate × stepSeconds × 10` tenths (integer for the 0.1 s step and both rates), added to the remainder; whole seconds roll into `GameSeconds`. Boundary splitting at 21:00 and 08:00 works on the same tenths so a step crossing a boundary stays exact, and the morning still lands on exactly 08:00:00 (the remainder is cleared there, matching "the clock stops at 08:00:00").
- `CalendarSnapshot` gains an optional remainder field (default 0). Older saves have none and load with 0; the format version only needs a bump if the save code requires one for new optional fields (follow the existing convention in `SaveSnapshot.cs`).

*Alternatives:* (a) a 0.2 s fixed step (3 game seconds): rejected, it coarsens motion and halves movement resolution at high speeds. (b) derive calendar time from the step count: rejected, the night split and save compatibility make it harder than a remainder.

### 3. Speed enum and names

`GameSpeed` becomes `Paused = 0, Play = 1, Fast = 2, Faster = 3, Fastest = 4`. The speed is never saved, so renumbering is safe. `SpeedControlsController.Order`, labels ("Pause", "Play", "Fast", "Faster", "Fastest") and icon names follow; a fourth running icon is needed (for example the existing fast-forward icon with one, two and three chevrons, or the same icon with the factor text doing the work). `SpeedShortcuts` maps 1–4 (and the numpad) to Play–Fastest.

### 4. Factor labels on the buttons

Each running button shows its factor as visible text (`15×`, `60×`, `120×`, `300×`) beside or under its icon, in the HUD's label type style and theme tokens. The button keeps a hit target ≥ 44×44 reference pixels and grows in width as needed. The accessible label is the speed name plus factor ("Fast, 60 times"). With five wider buttons the group is checked against the HUD fit requirement (1280×720 to 3840×2160, 4:3 to 21:9, every UI scale); if it doesn't fit at the narrowest size and largest scale, the factor text moves under the icon to keep the width down.

### 5. Performance at Fastest

Fastest runs 200 fixed steps per real second (twice Hyper's 100); about 3–4 steps per frame at 60 fps. No sub-stepping change is needed: carriers at 5 m/s move 0.5 m per step at every speed, so nothing skips stations, queue entries or slope ends. The `Time.maximumDeltaTime` hitch cap means about 67 steps after a hitch at Fastest (33 at Hyper today); the comment and, if profiling shows it necessary, the cap are revisited. The `VisitorSimulationProfiler` scenario uses `GameSpeed.Fastest` and the 500-visitor budget is re-measured.

## Risks / Trade-offs

- **Frame budget at 20×** → measure with the profiler first; if it fails, the factor is tunable (open question: lower Fastest or cap visitors).
- **Gameplay pacing** → visitors get about four times as many runs per game day; queues, lift wear and revenue per day change. Research months take about 26 real hours at Play. Left to playtesting and `game-economy-balance-parameters`.
- **Tests tied to 60×** → many tests assert clock times after N real seconds; they are updated to the new rate rather than pinned to the old one.

## Migration Plan

No save migration: the speed isn't saved, the new remainder field defaults to 0. Docs (`docs/seasons.md` §2, `docs/simulator.md`) are updated in the same change.

## Open Questions

- Rebalance research durations, monthly budgets or other monthly pacing for the slower clock?
- Do more runs per day need changes to lift wear, queues or lift-pass value?
- If the 500-visitor budget fails at Fastest: lower the factor or cap visitors?
