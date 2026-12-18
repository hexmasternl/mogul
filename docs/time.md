# Time in Mogul

Mogul runs on **two clocks**. The **calendar** (game time) runs fast, so a ski day fits into under an hour of play. **Motion time** (simulation time) runs at real speed, so lifts, skiers and walkers move at believable speeds. The game speed buttons scale both clocks by the same factor.

This document explains the difference, the numbers behind it, and which clock each system should use. The authoritative rules are in the `motion-time`, `game-clock` and `time-controls` specs; [seasons.md](seasons.md) §2 and [simulator.md](simulator.md) give the design context.

## 1. The two clocks

| | Calendar (game time) | Motion time (simulation time) |
|---|---|---|
| Unit | game seconds | simulation seconds |
| At Play, per real second | 15 game seconds by day | 1 simulation second |
| Shown to the player as | the HUD clock and date | how fast things move on screen |
| Drives | time of day, dates, schedules, opening hours, stays, waits, running costs, wear, research | walking, skiing, riding, lift cables and carriers, boarding |
| Code | `GameCalendar.GameSeconds` | `FixedStepClock.StepSeconds` (0.1 s per step) |

At **Play** one real second is one simulation second, so a T-bar running at 3 m/s visibly moves 3 m per second, and a skier at 8 m/s looks like a skier at 8 m/s. In that same real second the HUD clock moves on by 15 game seconds.

The "15×" is therefore not "everything runs 15 times faster": it is **only the calendar**. Movement at Play is 1×.

## 2. The fixed step

The simulation advances in fixed steps, independent of the frame rate (`GameSession.Advance` → `Step`):

- Each step is **0.1 simulation seconds** of movement.
- By day each step moves the calendar **1.5 game seconds** (15 × 0.1). The calendar keeps the half second in tenths (`RemainderTenths`, saved with the clock), so it never drifts.
- The `SimulationRunner` turns real time × game speed into a number of whole steps per frame. Faster game speeds mean more steps per frame, not bigger steps, so the same actions and the same number of steps always give the same game state at every speed and frame rate.

## 3. Day and night

| Period | Calendar rate | Real time at Play |
|---|---|---|
| Day, 08:00 to 21:00 (13 game hours) | 15 game s per simulation s (`GameClockSettings.DayRate`) | about 52 real minutes |
| Night, 21:00 to 08:00 (11 game hours) | 3 960 game s per simulation s (`NightRate`) | about 10 real seconds (`NightRealSeconds`) |

The night fast-forward speeds up only the calendar. Movement keeps running at its own pace, so anything still moving at 21:00 (a groomer, a last walker) moves for only about 10 real seconds while 11 game hours pass.

## 4. Game speed

The speed buttons scale **both clocks by the same factor**, so the ratio between movement and the calendar is always 1 : 15 by day.

| Button | Speed factor | Movement on screen | Calendar by day | One game hour takes |
|---|---|---|---|---|
| Pause | 0 | stopped | stopped | — |
| Play | 1 | real speed (1×) | 15 game s per real s | 4 real minutes |
| Fast | 4 | 4× real speed | 60 game s per real s | 60 real seconds |
| Faster | 8 | 8× real speed | 120 game s per real s | 30 real seconds |
| Fastest | 20 | 20× real speed | 300 game s per real s | 12 real seconds |

The "game-time factors" 15×, 60×, 120× and 300× are the speed factor times the daytime rate (`GameSpeedControl.GameTimeFactorOf`). They describe the **calendar**, not movement: at Fast a T-bar moves 4× its real speed, not 60×. (Issue #128 / change `game-ui-speed-buttons-icon-only` removes these numbers from the buttons for that reason.)

## 5. What this means in practice

Because the calendar runs 15× faster than movement, every journey takes **15 times longer in game time than in real time** at Play:

| Example | Real time at Play | Game time |
|---|---|---|
| Skier at 6 m/s covers 1 440 m | 240 s | 1 game hour |
| 640 m T-bar ride at 3 m/s | about 213 s | about 53 game minutes |
| 150 m walk at 1.2 m/s | about 125 s | about 30 game minutes |
| A 60-game-minute bar visit | about 4 min | 60 game minutes |

So a skier's day holds a handful of runs, not hundreds, and a long lift visibly eats into the day. That is intended: the calendar sets the rhythm of the day, movement sets how it looks.

## 6. Which clock to use

When adding a feature, pick the clock by what the value means:

- **Use motion time (simulation seconds)** for anything that **moves on screen** and should look right: speeds in m/s or km/h, accelerations, animation, boarding and unloading, distances travelled per step. A speed constant is then the real-world speed.
- **Use the calendar (game seconds)** for anything that is **a time of day, a duration on the clock or a rate per game hour**: opening and closing hours, arrivals and departures, venue stays, stuck waits and retries, work and repair times, running costs, wear per running hour, research, weather, daily and nightly events.

Mixing them up shows immediately: a moving thing advanced by game seconds runs 15× too fast on screen; a schedule measured in simulation seconds runs 15× too slow on the clock.

## 7. Current exceptions

Not every moving thing follows the rule yet. These systems are stepped with **game seconds** (`before` / `now` on the calendar) instead of simulation seconds, so at Play they look 15 times faster than their speed constant:

| System | Speed constant | On screen at Play |
|---|---|---|
| Visitor cars on the road (`InfrastructureTuning.CarRoadSpeed`) | 50 km/h | about 750 km/h |
| Cars inside a parking lot (`CarLotSpeed`) | 10 km/h | about 150 km/h |
| Shuttle bus (`BusSpeed`) | 30 km/h | about 450 km/h |
| Groomers (`GroomingSystem`: 15 km/h driving, hectares per game hour) and mechanics (`MaintenanceSystem`) | planned and stepped on the calendar | 15× their nominal speed by day; the night run mostly falls in the fast-forward |

Change `game-play-car-road-speed` (issue #129) fixes the cars: their tunable value becomes the real-world speed (80 km/h on the road, 10 km/h in a lot) and the speed per game second is that value divided by `GameClockSettings.DayRate`. Cars keep their schedule in game time, so arrivals still happen on time. Buses, groomers and mechanics are listed there as open questions.

## 8. Related

- Specs: `motion-time`, `game-clock`, `time-controls`.
- Design: [seasons.md](seasons.md) §2 (day loop, speed controls, night fast-forward), [simulator.md](simulator.md) (fixed step, two time bases), [engine.md](engine.md) (`SimulationRunner`).
- Code: `Simulation/Time/GameClockSettings.cs`, `Simulation/Time/GameCalendar.cs`, `Simulation/Session/FixedStepClock.cs`, `Simulation/Session/GameSpeed.cs`, `Simulation/Session/GameSession.cs` (`Advance`, `Step`), `Presentation/Session/SimulationRunner.cs`.
- Open changes: `game-ui-speed-buttons-icon-only` (#128), `game-play-car-road-speed` (#129), `game-play-lift-opening-hours` (#130).
