# Tasks

## 0. Dependency

- [ ] 0.1 Check that `game-play-main-road-cars` (#120) is archived, so the `visitor-arrivals` delta applies to its wording (cars leave to one of the two main road ends). If it is not, apply and archive it first. Verify by finding the main-road wording in `openspec/specs/visitor-arrivals/spec.md` on `development`.

## 1. One set of lift hours

- [ ] 1.1 Add `LiftHours` (early queueing 08:00, open 08:30, close 17:30) with `IsOpen`, `IsEarlyQueueing` and `NextOpening`, exposed through `VisitorTuning` and `GameSession`. Replace `GameSession.LiftOpeningHour`, `LiftClosingHour`, `IsLiftOpeningTime`, `VisitorTuning.LiftOpenHour` and `HomewardHour` with it; set `DayLeaveFromHour` to the closing hour, `DayLeaveToHour` and `StuckReturnHour` to 19, and give "late arrivals stay in" its own 16:00 constant. Verify with EditMode tests for *Default hours* and *Shared values* (`lift-opening-hours`) and a compile of the game and test assemblies.

## 2. Lifts run only when open or emptying

- [ ] 2.1 Derive each lift's operating state per step (fault/works → Open → Emptying → ClosedForHours, design D2) and drive every lift type's motion from it with the existing smooth start and stop, so idle lifts stand still outside the hours and cost no running cost or wear. Verify with EditMode tests for *Night*, *Built in the evening*, *Morning opening* and the operation scenarios *Built after closing* / *Set up before opening* / *Set up after closing* for tow, fixed-grip, detachable and gondola lifts, plus a cable car built at night staying still until 08:30.
- [ ] 2.2 At the closing crossing put every running lift with visitors queued or riding into Emptying and stop it once its queue is empty and its line has no riders; stop the others at once. Verify with EditMode tests for *Emptying*, *Already empty* and *After closing* (`lift-riding`).
- [ ] 2.3 Late restart: on a transition to able-to-run after closing (repair, service, inspection, works finished), enter Emptying when visitors are queued or riding, otherwise stay stopped until the next opening. Apply it to lift works reopening. Verify with EditMode tests for *Repaired with riders waiting*, *Repaired with nobody waiting*, and `lift-works` *Reopens on its own*, *Finishes in the late afternoon*, *Finishes at night* and *Stopped lift*.
- [ ] 2.4 Save the per-lift Emptying flag and restore it on load; old saves load with none. Add the field to the save-coverage checks. Verify with EditMode tests for *Round trip while emptying* and an old save without the flag loading at night with idle lifts stopped.

## 3. Queues and waits

- [ ] 3.1 Allow joining a working lift's queue from the early-queueing time while it is closed, block all joins from closing time, and compare closed lifts by queue length ÷ capacity in the lift choice. Verify with EditMode tests for *Early queueing*, *Queues close at closing time* and `lift-riding` *Before opening*.
- [ ] 3.2 Add the Closed wait kind to the queue statistics: Closed for a lift stopped only by the hours, a number while emptying, Stopped for faults and works; hide the wait badge for Closed; keep the long-queue timer and peak to numeric waits. Verify with EditMode tests for `lift-queues` *Before opening*, *Emptying after closing*, *Broken lift* and *Closed lift*, and a test that a full closed queue raises no long-queue warning.
- [ ] 3.3 Count boarding waits from the later of joining and opening for the day's average wait and for mood, and skip the lift-stopped mood thought and complaint when a lift stops for the hours. Verify with EditMode tests for *Queued before opening* (`lift-queues`) and *Waiting for the lift to open* (`visitor-mood`), and a test that the closing stop writes no "lift stopped" thought.

## 4. Visitor day, sales and rentals

- [ ] 4.1 Draw stay guests' going-out time between 08:00 and 11:00, move every homeward check, the inspect text ("Skiing until 17:30"), comfort accrual and the day event to the closing hour, and let day visitors leave between 17:30 and 19:00. Verify with EditMode tests for *Morning start*, *Early guest*, *Last run*, *In the queue at closing*, *Still skiing at four*, `visitor-arrivals` *End of a day visit* and *Skiing until closing*, and `motion-time` *Heading home*.
- [ ] 4.2 Open pass sales points and ski rentals from the early-queueing time until closing, and make visitors still in a line at closing give up or go without. Verify with EditMode tests for *Early pass*, *Still in line at closing* (`lift-pass-offices`) and *Early rental* (`ski-rental`), and the existing *Morning rush at a window* and *Busy morning* tests.
- [ ] 4.3 Make the lift-uptime statistics count operating minutes from opening to closing. Verify with the statistics uptime tests updated to the 08:30–17:30 window (if `game-play-statistics-panel` is applied; otherwise note it for that change).

## 5. Lift details panel

- [ ] 5.1 Show "Closing" while a lift empties and "Closed – opens 08:30" (built from the opening hour) when it is stopped for the hours, with Wait now reading Closed; fault statuses take precedence. Verify with PlayMode tests for *Closing time* and *Broken down after closing* (`object-details-panel`), with the panel opened by tap.

## 6. Integration

- [ ] 6.1 Update existing EditMode and PlayMode tests that assume lifts run all day or that the day ends at 16:00, then run the full EditMode and PlayMode suites. Verify that a simulated busy day from 08:00 to 21:00 ends with no visitor in any queue or on any lift line, at Play and at the fastest speed with the same result.

## Workflow follow-up

- Archive the change after review; close issue #130 and move it to Done on the board.
- Consider a separate balance change for running cost and wear rates now lifts run about 9 hours a day.
