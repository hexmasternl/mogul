# Tasks

## 1. Run report in the simulation

- [x] 1.1 Keep tonight's candidate slope ids in planning order when the run is planned, and when the run closes at 08:00 build `LastRunReport` from them: Completed for a Groomed result, else Failed with the night result (design D1, D2). Expose `LastRunReport` (null before the first run) and `RunInProgress`. Verify with EditMode tests in `game/Assets/Tests/Simulation.Tests/Grooming/` for *Report after a night*, *Black slope without a winch groomer*, *During the next run* and *New game* (`grooming-run-report`).
- [x] 1.2 Drop demolished slopes from the report and the pending list in `Sync()`, the same way grooming records follow slopes by id. Verify with an EditMode test for *Demolished slope*, plus the existing *Demolish one, build one* test still passing.

## 2. First-failure event

- [x] 2.1 After `RecordNightResults`, find first failures (NeedsWinch, NoDriver or NoTimeLeft, with the slope and reason pair not yet notified), record the pairs in `NotifiedFailures`, and raise one `FirstGroomingFailure` per reason with the first slope, the count of the others, the location and `WinchInvented` (design D3, D4). Drop a demolished slope's pairs. Verify with EditMode tests for *First time short of a driver*, *Not twice*, *New reason for the same slope*, *Several slopes, one reason* and *No garage*, run at two different step sizes with the same result.

## 3. Notification

- [x] 3.1 Add shared reason and fix texts, and make `MaintenanceNotificationFeed` turn `FirstGroomingFailure` into a Warning with the title, message, Show me location and action from design D5 (Open Research only while the winch groomer is not invented, Open Staff for no mechanic). Verify with feed tests for *First time short of a driver*, *Several slopes, one reason* and *Winch groomer not yet invented*, and that the existing mogul warning tests still pass.

## 4. Garage panel section

- [ ] 4.1 Add a Last grooming run block to `GarageDetailsContent` after Groomers (design D6): rows with the piste sign, a name button that focuses the camera on the slope, and Completed or a Failed toggle button with the inline reason and fix. Show "No grooming run yet" without a report and "Tonight's run is under way" during a run. Keep open toggles across refreshes. All targets at least 44 reference pixels. Verify with UI tests for *Same report in every garage*, *Reason on tap*, *Focus a slope*, *No run yet*, *Run in progress* and *Keyboard*, and the existing garage panel tests still passing.
- [ ] 4.2 Check the section in the sandbox at 1920×1080 and at a mobile-scale resolution with touch simulation. A black slope without a winch groomer shows Failed, its reason opens on tap, the slope name focuses the camera, and the panel scrolls by dragging. Verify: a screenshot of the open reason at both resolutions.

## 5. Saving

- [ ] 5.1 Save the report, tonight's pending candidate list and the notified pairs, raise `SaveFormat.Current` by one, migrate older saves to empty values, and add the fields to the save-coverage checks (design D7). Verify with EditMode tests for *Round trip* and *Older save* (`grooming-run-report`), plus loading a save of the previous format made mid-run.

## 6. Integration

- [ ] 6.1 Run the full Simulation and PlayMode test suites, and confirm in the sandbox over 3 nights that the report updates each morning and each failing slope and reason pair is notified exactly once. Verify: all tests green.
