# Proposal

> GitHub issue: [#138 Night grooming skips slopes and doesn't groom the longest-ungroomed slope first](https://github.com/hexmasternl/mogul/issues/138)

## Why

Players see the night grooming run skip slopes that have grooming on, some of them for good, and groom slopes in an order that doesn't follow "groomed longest ago first". The planner sorts by last groomed **day**, so slopes groomed in the same night always tie and the lowest slope id wins. A slope too big for one groomer's night fits no groomer and is skipped every night. Grooming records are matched to slopes by count only. Skips the spec does intend (no garage, no driver, no winch groomer, no time left) are invisible until the mogul warning on day 5.

## What Changes

- **Order by the last groomed moment.** Candidates are sorted by the game time their last grooming ended, oldest first. A never-groomed slope counts from its build moment. Ties go to the lower slope id. The mogul-level tie-break goes away, because it follows from the same date.
- **Shared slopes.** A slope that no single able groomer can finish and still get home by 08:00 is groomed by several able groomers together, each taking an equal lane across its width. It is only skipped when even all able groomers together can't do it.
- **Fair turns.** A slope skipped tonight stays older than every slope groomed tonight, so it goes ahead of them the next night. The existing "small slope fills the gap" rule stays.
- **Night result per slope.** Each night the run records, per slope with grooming on, whether it was groomed or why it was skipped: no garage, needs a winch groomer, no driver, or no groomer had time left. The slope details panel shows it as "Last night: …".
- **Records follow slopes by id.** Grooming records are synced with the built slopes by id, not by count.
- **Saving.** The night result is saved. Old saves load without one.
- Regression tests reproduce the reported case first. Any further root cause found there is fixed in this change.

## Capabilities

### New Capabilities
- None.

### Modified Capabilities
- `slope-grooming`: the night run's order (last groomed moment), shared slopes, fair turns, the per-slope night result, records kept by slope id, and saving the night result.
- `slope-details`: the panel shows the last night's grooming result.
- `groomer-visuals`: groomers sharing a slope each drive their own lane.

## Impact

- Code: `game/Assets/Mogul/Simulation/Grooming/` (`GroomingCandidate`, `NightGroomingPlanner`, `GroomingSystem`, `GroomingSystem.Step`, `GroomingSystem.Saving`, `SlopeGrooming`, `GroomerReplay`), `UI/Details/SlopeDetailsContent.cs`, `Simulation/Saving/SaveFormat.cs` (format + 1).
- Tests: `game/Assets/Tests/Simulation.Tests/Grooming/`.
- Behaviour: more slopes groomed per night where big slopes used to be skipped. The mogul warning wording is unchanged.
- Related: `game-play-terrain-park` and `game-ui-piste-map` mention grooming. Neither changes the `slope-grooming` requirements touched here.

## Assumptions & open questions

- Slopes that really can't be done (no garage, no driver, a black slope without a winch groomer, all groomers out of time) are still skipped. They are made visible instead of being forced into the run.
- "Groomed longest ago" uses the exact end moment of the grooming. Old saves without one count from 00:00 on their last groomed date.
- A newer, smaller slope may still fill a groomer's leftover time after an older one didn't fit.
- A too-big slope is shared in lanes in one night. Carrying partial progress over several nights was considered and not chosen (design D2).
- Open: should a slope never groomed since it was built go before every groomed slope, whatever its build date? This change uses its build moment.
- Open: the reporter's exact root cause isn't confirmed. Task 1 reproduces it.
