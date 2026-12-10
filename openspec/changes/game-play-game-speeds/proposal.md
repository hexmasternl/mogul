# Proposal

> GitHub issue: [#105 [Game] - Game time at 15× by default, with Fast (60×), Faster (120×) and Fastest (300×) speeds](https://github.com/hexmasternl/mogul/issues/105)

## Why

The calendar runs at 60 game seconds per real second at Play, while everything that moves (lifts, walking, skiing) runs in real time. A 640 m T-bar ride eats 3.5 game hours and the 08:30 to 16:00 lift day holds only about 7.5 real minutes of motion, so a visitor gets one to three runs a day, and fewer as the resort grows. Slowing the calendar to 15× at Play gives visitors a realistic day, and three faster speeds (60×, 120×, 300×) let the player skip ahead without changing the outcome.

## What Changes

- **Daytime clock rate**: `GameClockSettings.DayRate` goes from 60 to **15** game seconds per simulation second. One game hour takes 4 real minutes at Play; the 08:00 to 21:00 day about 52 real minutes. The night fast-forward keeps taking about 10 real seconds at Play.
- **Exact calendar steps**: a 0.1 s fixed step is now 1.5 game seconds. The calendar carries the fractional part between steps instead of rounding each step to whole seconds (which would run the clock at 20×). The carried fraction is saved with the clock; older saves load with none.
- **Five speeds** instead of four: Pause (0), **Play** (1, 15×), **Fast** (4, 60×), **Faster** (8, 120×), **Fastest** (20, 300×). **BREAKING** for code: `GameSpeed.FastForward` and `GameSpeed.Hyper` are replaced by `Fast`, `Faster` and `Fastest`; the speed is not saved, so saves are unaffected.
- **Movement and calendar scale together** at every speed, in the same fixed steps, so a day plays out the same at Play and at Fastest (already the rule; the scenarios are updated to the new factors).
- **HUD speed group**: five buttons (Pause, Play, Fast, Faster, Fastest), each ≥ 44×44 reference pixels, each running speed showing its game-time factor (`15×`, `60×`, `120×`, `300×`) as visible text. The group must still fit the HUD at every supported size and scale.
- **Shortcuts** (optional extras): Space toggles Pause and the last running speed; 1, 2, 3 and 4 select Play, Fast, Faster and Fastest.
- **Performance**: the frame-time requirement moves from Hyper speed (10) to Fastest (20): 500 visitors within the `docs/engine.md` §10 budget without skipping steps. Profiler scenarios use Fastest.
- **Docs**: `docs/seasons.md` §2 and `docs/simulator.md` time-base section updated to the new rates and examples.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `game-clock`: the daytime rate becomes 15 game seconds per simulation second, without rounding drift; the first-Play and speed scenarios follow; the clock snapshot carries the fractional remainder.
- `time-controls`: five speeds with new names and factors, the HUD group with five buttons, a new factor-label requirement, shortcuts 1 to 4, the paused-start wording, and the frame-rate requirement at Fastest. Requirements whose scenarios named the old speeds are replaced under new names ("Same outcome at every speed", "Picking a speed").
- `motion-time`: the calendar runs 15× faster than movement; the examples and the speed scenario follow.
- `time-pill`: the minute-tick scenario follows the slower clock.

## Impact

- **Code**: `Simulation/Time/GameClockSettings.cs` (`DayRate`), `Simulation/Time/GameCalendar.cs` (fractional carry in `AdvanceSeconds` and its callers), `CalendarSnapshot` in `Simulation/Saving/SaveSnapshot.cs` and `GameSession.Saving.cs` (optional remainder field), `Simulation/Session/GameSpeed.cs` (enum and `DefaultFactors`), `UI/Hud/SpeedControlsController.cs` and its UXML/USS (fifth button, factor labels), `UI/Hud/SpeedShortcuts.cs`, `Presentation/Session/SimulationRunner.cs` (comment on hitch cap), `Presentation/Diagnostics/VisitorSimulationProfiler.cs`, `Presentation/Maintenance/MechanicPresenter.cs` and `Simulation/Visitors/VisitorSystem.cs` (use `DayRate`, follow automatically), dev sandboxes under `Tools/Dev/` that pick a speed, and the tests that reference the old speeds or the 60× rate.
- **Gameplay**: visitors get about four times as many runs per game day; lift wear, queue lengths and revenue per day may shift. Running costs per game hour, prices, opening hours and venue stays keep their game-time values. A research month takes about 26 real hours at Play (6.5 at Fast); not rebalanced here.
- **Saves**: no format break; the speed is not saved, and the new clock remainder defaults to zero.

## Assumptions & open questions

- **Assumption:** factors are relative to Play (1, 4, 8, 20) so `DayRate` stays the single tunable for the Play rate.
- **Assumption:** the speeds are named Fast, Faster and Fastest, as in the issue.
- **Assumption:** the night fast-forward keeps about 10 real seconds at Play.
- **Assumption:** the fixed step stays 0.1 simulation seconds; the calendar carries the half-second fraction.
- **Assumption:** Play also shows its factor (`15×`); Pause shows only its icon.
- **Open question:** should research durations, monthly budgets or other monthly/daily pacing be rebalanced for the slower clock? (Candidate for `game-economy-balance-parameters` or playtesting.)
- **Open question:** the higher number of runs per day may change lift wear, queues and lift-pass value; left to playtesting.
- **Open question:** if 500 visitors at Fastest (200 steps per real second, twice today's Hyper) misses the frame budget, lower the Fastest factor or cap visitors?
- **Out of scope (from the issue):** season or year length, automatic speed-up at night.
