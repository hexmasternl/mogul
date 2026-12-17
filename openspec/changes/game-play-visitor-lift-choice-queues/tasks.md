# Tasks

## 1. Lift choice from a position

- [x] 1.1 In `VisitorSystem` add a lift choice from a position that takes the nearest node's options plus every allowed lift base within `WalkRadius` (straight line), with the cost, long-queue rule, tie-break and gondola down-leg rule of `BestStart`, and counts the chosen lift with `HeadFor` (design D1, D3). Verify with EditMode tests in `LiftChoiceTests` for *Neighbour with equal wait* and a lift beyond 300 m never being a candidate.

## 2. Venues hand over to the choice

- [ ] 2.1 Make every place that puts a visitor back with `NearestNode` and goes on to the lifts use the choice from 1.1 instead of joining the lift at the nearest node: `LeaveSalesPoint`, `LeaveRetail` (via `TryWalkToPassOrAfter`), `LeaveToilet`, the end of a lesson, a mountain stop and the locker step (design D1). Verify with EditMode tests for *After buying a pass at a lift's ticket window* and *After a rental beside a busy lift*.
- [ ] 2.2 In `Decide` at a `LiftBase` node, join directly only when the visitor walked there by choice (`WalkPurpose` `ToNode` or `Glide`); otherwise run the choice with the base's own lift at walk 0, including after a closed queue (design D2). Verify with EditMode tests for *Put down at a busy base* and *No back and forth*.

## 3. Regression and determinism

- [ ] 3.1 Add a busy-morning test with two identical tow lifts 20 m apart sharing a top and one pass office beside lift A (design D4). Verify that the peak waits today differ by no more than 3 min at 12:00, and that runs at normal and fastest speed give the same lift for every boarding.
- [ ] 3.2 Update existing tests that expect visitors to join the lift beside a sales point, rental or toilet while a neighbour is emptier. Verify that the full EditMode and PlayMode runs pass, apart from failures that also fail on `development`.

## 4. Docs

- [ ] 4.1 Update `docs/visitors.md` §7 (and the lift-choice line in `docs/lifts.md` §5 if needed): the lift choice by walk plus wait also applies after passes, rentals, lockers, toilets, lessons and mountain stops, and neighbouring bases within 300 m are compared. Verify that it matches the `visitor-movement` spec.
