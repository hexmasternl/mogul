# Tasks

## 1. Player closure in the simulation

- [x] 1.1 Add the player-closure set to `GameSession` (`CloseLift`, `OpenLift`, `IsClosedByPlayer`, a changed event) and `ClosingByPlayer` / `ClosedByPlayer` to `LiftOperatingState`, with `OperatingStateOf` ordered as in design §2. Verify with edit-mode tests: a new lift is not closed; a closed running lift with riders reads `ClosingByPlayer`, with none `ClosedByPlayer`; a broken-down closed lift reads `Fault`; closing a lift under works is refused.
- [x] 1.2 Make `IsAbleToRun` false for a player-closed lift and audit its callers (switch any that mean "no fault" to a `HasFault` helper). Verify with edit-mode tests for `lift-closures` "A closed lift stays closed" (next morning, repaired while closed) and `lift-opening-hours` "Lifts open at opening time" (closed by the player).
- [x] 1.3 Close the queue and wind down (design §3): `CloseQueue` on every network lift id, `VisitorSystem.LiftClosed` also true for player-closed lifts, the gate keeps a closing lift running without boarding and stops it when `RidersOn` is 0, an empty lift stops at once. Verify with edit-mode tests for "Closing clears the queue" and "A closing lift winds down" (30 queued / 10 riding T-bar, empty chairlift, gondola with riders on the down leg), and that the closing commands work while paused.
- [x] 1.4 Implement opening (design §4). Verify with edit-mode tests for "Opening a lift" (reopen during the day, reopen while winding down without a stop, reopen at night) and "Visitors avoid closed lifts" (two village lifts, one closed).
- [x] 1.5 Verify costs and wear follow from the stop: edit-mode tests for "No cost or wear while closed" (no running cost part and unchanged condition for a closed hour; a mechanic still repairs a closed broken lift; an inspection still falls due).

## 2. Read-outs and panel

- [x] 2.1 Treat `ClosingByPlayer` and `ClosedByPlayer` as Closed in `LiftQueueStats`, the wait badge and the queue overlay, excluded from the peak wait and the long-queue notification. Verify with edit-mode tests for `lift-queues` "Closed wait" (closed by the player).
- [x] 2.2 Add the Close lift / Open lift button to `LiftDetailsContent` with `DetailsRows.WideButton` (44×44 minimum, disabled with "Not available during works"), and the status chain `WorksText ?? ClosureText ?? HoursStatusText` (design §5). Verify with edit-mode UI tests for `object-details-panel` "Close lift button" and "Player closure status" (winding down, at night, broken down and closed), then run the `mogul-design-critic` agent on the changed UI files and address its findings.
- [x] 2.3 Add the close/open control to "Built now" in `docs/lifts.md` §10. Verify by reading it back against the `lift-closures` spec.

## 3. Saving

- [x] 3.1 Add the closed lifts to the save snapshot, bump `SaveFormat.Current` to the next free version with a migration that fills an empty list, drop unknown ids on load and remove a demolished lift's id. Verify with edit-mode tests for "Closures are saved" (round trip of a stopped closed T-bar, a closed lift still winding down keeps winding down, older save loads with no lift closed) and the existing save round-trip tests.

## 4. Integration

- [x] 4.1 Play-mode check in the game scene: close a busy lift from its panel by tap only, watch the queue disperse, the riders finish and the lift stop, skip to the next morning, then reopen it. Verify with a play-mode test covering this flow and record the result in the task notes.
  - Result (2026-12-19): `LiftClosurePlayTests` passes in the game scene. A chairlift with 20 queued and a rider on its line is closed by a tap on Close lift (scrolled to in the action row): the queue empties at once, the status reads Closing and Wait now Closed, the lift stops once the rider is off (Closed), stays stopped at 09:00 the next morning, and a tap on Open lift starts it (Running).
