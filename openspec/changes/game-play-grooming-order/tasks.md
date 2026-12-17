# Tasks

## 1. Reproduce the report

- [x] 1.1 Add regression tests in `game/Assets/Tests/Simulation.Tests/Grooming/` that build a resort with several slopes (grooming on and off, mixed colours and sizes, one long 80 m wide black slope) and a driven garage, run several nights through `GroomingSystem.Step`, and record which slopes were groomed in which order. Note in the test file which cases fail on `development` (same-night ties going to the lowest id, a too-big slope skipped every night, a demolish-plus-build leaving a slope without a record) and any other cause found. Any further root cause gets its own task in this list before it is fixed. Verify: the new tests compile and the failing ones fail for the reasons noted.

## 2. Order by the last groomed moment

- [ ] 2.1 Add `LastGroomedSeconds` to `GroomingCandidate` (`GroomedAtSeconds`, else the slope's build moment from `BuildDates`, else `AtLocal(LastGroomedDay, 0)`) and sort by it, then by slope id; drop the mogul-level tie-break (design D1). Verify with EditMode tests for *Oldest first*, *Same night, earlier finish goes first*, *Never groomed counts from its build* and *Rotation with short capacity* (`slope-grooming`).

## 3. Records follow slopes by id

- [ ] 3.1 Make `GroomingSystem.Sync()` compare slope ids, not counts, guarded by a change counter on `SlopeNetwork` bumped on add and remove (design D5). Verify with the EditMode test *Demolish one, build one* (`slope-grooming`) and the related case from 1.1 passing.

## 4. Shared slopes

- [ ] 4.1 Extend `NightGroomingPlanner.Plan` with team planning: when no single able groomer fits, take the able groomers by earliest arrival (then garage id, index), use the smallest k that fits, and split the area equally (design D2). Add `Lane`/`LaneCount` to `GroomingLeg`. Verify with EditMode tests for *Too big for one groomer*, *Too big for the whole fleet*, *Small slope fills the gap* and *Everything groomed with enough capacity*.
- [ ] 4.2 Make `ApplyFinished` mark a shared slope groomed only when all its legs have ended, using the last leg's end as the last groomed moment. Verify with the EditMode test *Shared slope finished* (`slope-grooming`).
- [ ] 4.3 Offset shared legs into lanes in `GroomerReplay.PositionAt` (and the drive to the lane's start), and show corduroy only once the slope is groomed (design D6). Verify with a `GroomerReplayTests` case for *Shared slope* (`groomer-visuals`) and a look in the sandbox at a long, wide black slope with two winch groomers.

## 5. Night result per slope

- [ ] 5.1 Add `GroomingNightResult` and `SlopeGrooming.LastNightResult`, set at planning time and on finish (design D4). Replace `MissedForLackOfDriver` with the `NoDriver` result and make the mogul warning read its reason from it. Verify with EditMode tests for *Skipped for time*, *Skipped for a driver*, *Black without winch* and *Groomed* (`slope-grooming`), plus the existing mogul warning tests still passing.
- [ ] 5.2 Show the "Last night: …" / "Tonight: Planned" line in `SlopeDetailsContent`, refreshed on run start and when a slope is groomed, and hidden when there is no result. Verify with tests for *Panel values*, *Freshly groomed*, *Skipped slope* and *New slope* (`slope-details`).

## 6. Saving

- [ ] 6.1 Save `LastNightResult` per slope and `Lane`/`LaneCount` per leg, raise `SaveFormat.Current` by one, and migrate older saves (no result, `MissedForLackOfDriver` → `NoDriver`, legs lane 0 of 1). Add the fields to the save-coverage checks. Verify with EditMode tests for *Night result and shared run round trip*, *Round trip* and *Older save* (`slope-grooming`), plus loading a save of the previous format.

## 7. Integration

- [ ] 7.1 Run the full Simulation and PlayMode test suites, and confirm in the sandbox that over 5 nights every slope with grooming on is groomed or shows why it was skipped. Verify: all tests green, and the reproduction tests from 1.1 pass.
