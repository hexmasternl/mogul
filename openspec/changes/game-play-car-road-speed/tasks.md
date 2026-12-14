# Tasks

## 1. Car speed

- [x] 1.1 In `InfrastructureTuning`, add the real-world speeds `CarRoadSpeedReal` (80 km/h) and `CarLotSpeedReal` (10 km/h) and derive `CarRoadSpeed` and `CarLotSpeed` (m per game second) from them by dividing by `GameClockSettings.DayRate` (design D1). Verify that `Cars.Advance`, `Cars.DriveSeconds` and the lot order's drive-through estimate all read the derived values, with EditMode tests for the `motion-time` scenarios *Car on the road at Play*, *Car in a lot at Play*, *Faster speeds* and *Tuned clock rate*, run through the fixed step loop.

## 2. Timing

- [x] 2.1 Check the arrival and departure timing with the longer drives (design D2). Verify with EditMode tests for *Arrival on time from the far end* and *Car during the night fast-forward*, and that a busy day still has its day visitors arrive between 08:00 and 10:00 and leave in the afternoon, with unchanged drive-through and turned-away counts for the same seed.
- [ ] 2.2 Update existing tests that assume the old drive times (`VisitorCarTests`, `MainRoadDayTests`, parking and fee tests). Verify that the full EditMode and PlayMode runs pass, apart from failures that also fail on `development`.

## 3. Performance and docs

- [ ] 3.1 Play a busy morning (the `MainRoadDayTests` scenario, catchment 1500) in Play mode at Play and Fastest. Verify that cars look like they drive at road speed at Play, that the frame rate stays within the Fastest budget of `time-controls` with the larger number of cars on the road, and record the peak car count.
- [ ] 3.2 Update `docs/visitors.md` §6 (80 km/h on roads and 10 km/h in lots on screen at Play, drive times in game time). Verify that it matches the `motion-time` spec.
