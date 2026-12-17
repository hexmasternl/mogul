# Design

## Context

See proposal.md for the motivation. Current state:

- `InfrastructureTuning.CarRoadSpeed = 50 / 3.6` m/s and `CarLotSpeed = 10 / 3.6` m/s are used as metres per **game second**.
- `CarSystem` (`Cars.cs`) steps cars with the calendar interval `dt` (game seconds). A new car is spawned at `max(group.ArriveAt − plannedDrive, 06:00)` and advanced by `now − spawn` in the step it appears. `DriveSeconds(routeLength, roadLength)` gives the planned and actual drive in game seconds; the lot order caches `_plannedDrive` per main-road end, using half the main road length for the drive-through case.
- The calendar runs `GameClockSettings.DayRate` (15) game seconds per simulation second by day, and fast-forwards the night (21:00–08:00) in about 10 real seconds. Speed factors 1, 4, 8, 20 scale simulation seconds per real second (`time-controls`).
- Visitors, skiers and lifts move by simulation seconds (`motion-time`), so they already run at real speed at Play.
- The main road is about 11.2 km long. Day visitors arrive between 08:00 and 10:00.

## Goals / Non-Goals

**Goals:**
- Cars at 80 km/h (road) and 10 km/h (lot) on screen by day at Play, scaled by the speed factor.
- One place to tune the real-world speeds, correct for any daytime clock rate.
- Arrival scheduling, drive-through and departures keep working with the longer drive times.

**Non-Goals:**
- Moving cars to simulation seconds.
- Shuttle bus and service vehicle speeds.
- Traffic interaction between cars.

## Decisions

### D1. Cars stay on calendar time with a derived game-time speed

`InfrastructureTuning` gets the real-world speeds as the tunable values:

```csharp
public const float CarRoadSpeedReal = 80f / 3.6f; // m per real second at Play, by day
public const float CarLotSpeedReal = 10f / 3.6f;
public const float CarRoadSpeed = CarRoadSpeedReal / GameClockSettings.DayRate; // m per game second
public const float CarLotSpeed = CarLotSpeedReal / GameClockSettings.DayRate;
```

`Cars.cs` keeps using `CarRoadSpeed` / `CarLotSpeed`, so `Advance`, `DriveSeconds` and `_plannedDrive` all pick up the new speed without further logic changes.

*Why not simulation seconds:* cars are spawned and advanced from calendar times (`ArriveAt`, `now − spawn`), early cars spawn during the night fast-forward (06:00–08:00), and the step passes calendar `dt`. Moving cars to simulation seconds would make a night car crawl relative to the clock and would need the spawn schedule converted between the two clocks. Dividing by the day rate gives the same on-screen speed by day with no structural change. At night a car moves faster on screen, which the issue accepts: the night fast-forward is meant to get through it quickly.

*Why constants, not `balance.json`:* the existing car and bus speeds are code constants and `DayRate` is a constant; keeping them together avoids a load-order dependency. Moving them to `balance.json` later is a separate change.

### D2. Timing consequences checked, not redesigned

With 80 / 15 ≈ 5.33 km/h (1.48 m per game second):

| Drive | Before | After |
|---|---|---|
| Whole main road (11.2 km, drive-through) | ≈ 13 game min | ≈ 2.1 game h (8.4 real min) |
| Half the main road (drive-through estimate) | ≈ 7 game min | ≈ 63 game min |
| Lot entry road + bay (≈ 60 m at 10 km/h) | ≈ 22 game s | ≈ 5.4 game min |

- **Arrival:** the earliest arrival is 08:00 and cars can spawn from 06:00, a two-hour budget against at most about an hour of planned drive, so groups still arrive on time. The existing late-arrival correction stays for routes longer than planned.
- **Departure:** groups leave in the afternoon and a car may need up to about 2 game hours to reach a far end; it leaves the map in the early evening or during the night fast-forward. No change needed.
- **Counts:** turned-away and drive-through counts are taken at spawn, so they are unchanged.

### D3. Tests measure on-screen speed through the real step loop

A test runs the fixed step loop with a car on a straight road segment for a number of real seconds at each speed factor and checks the distance: 22.2 m/s ± 10% at Play, and 4×, 8×, 20× that at Fast, Faster, Fastest. A second test checks the lot speed. A third uses a tuned day rate (via the derived formula) to check 80 km/h stays on screen. Existing tests that hard-code drive times get new expected values.

## Risks / Trade-offs

- **More cars on screen at once** (each car is on the road about 15× longer in game time) → check the frame budget on a busy morning (the `MainRoadDayTests` scenario with 1,500 catchment); instanced drawing per model and colour should hold.
- **Night cars look fast** → accepted; the night is skipped in about 10 real seconds.
- **`DayRate` changes at runtime** (not possible today, it is a `const`) → if it becomes tunable at runtime, the derived speeds must be computed from the live value instead of a constant.
- **Overlap with #127 (parking rows) and #130 (opening hours)**: both touch `Cars.cs` or the arrival window. This change only changes speed constants; whichever applies second rebases its tests.

## Open Questions

- Should the shuttle bus follow the same rule (about 450 km/h on screen at Play today)?
- Should service vehicles be checked for the same mismatch?
