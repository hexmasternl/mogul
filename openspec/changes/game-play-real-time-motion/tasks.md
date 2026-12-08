# Tasks

## 1. Motion time for visitors

- [x] 1.1 Pass the step's motion seconds (`Clock.StepSeconds`) from `GameSession.Step` to `VisitorSystem.Step` next to the calendar interval, and make `Move` run once per step with `dt = StepSeconds` after the fixed-time events, removing the one-game-second sub-step loop (design §1). Walking, skiing and riding use motion seconds; venue stays, stuck wait, retry and fixed hours stay in game seconds. Verify with edit-mode tests: at Play 10 real seconds move a walker 12 m and an 8 m/s skier 80 m; a 60-game-minute venue stay still ends 60 game minutes later; the 16:00 homeward and 18:00 stuck return still fire on the calendar; update existing visitor tests that assumed calendar-second movement, and the full edit-mode suite passes.
- [x] 1.2 Extend the `time-controls` determinism test with visitors walking, skiing and riding: the same resort run 10 game hours at Play and at Hyper speed with different frame-time sequences ends with identical visitor positions and states, balance and carrier positions; a paused 30 real seconds moves nothing. Verify the test passes.
- [x] 1.3 Update `docs/seasons.md` §2 (the calendar runs 60× motion; all movement is real time at Play and scales with the speed; what stays in game time) and `docs/simulator.md` §4 step table (movement and lift carriers per simulation step, schedules per game time). Verify the text matches `specs/motion-time` and links resolve.

## 2. Carriers carry riders

- [x] 2.1 Give tow lifts a rider count per carrier (like `ChairLift.RidersOn` / `SetRiders`), cleared at the unloading point; drive the tow carrier ridden pose from it while keeping the on-request ridden pose for tools. Verify with edit-mode tests: a carrier with a rider is ridden up the up side and empty after the unloading point; a new lift with no riders shows every carrier empty; existing tow-lift tests pass.
- [x] 2.2 Add a way for each lift type (tow, chair, detachable) to list the carriers that crossed the loading point between the previous and current cable offset in a step, and to give a carrier's arc position, free places and whether it passed the unloading point (design §2). Verify with edit-mode tests per lift type: at 3 m/s and 20 m spacing about 9 carriers cross in 60 s; a stopped lift reports none; a detachable chair is reported once as it passes the load line in the terminal.

## 3. Boarding and riding on carriers

- [x] 3.1 Replace capacity-credit boarding with carrier boarding: for each running, open lift with a queue (lifts by id), each carrier crossing the loading point takes queue-front visitors up to its free places; riders store lift and carrier; `BoardingCredit` is removed (design §2). Verify with edit-mode tests: a T-bar takes two from a five-visitor queue per carrier; a Quad takes two when two wait; nobody boards a stopped lift or before 08:30; a T-bar at 3 m/s and 20 m spacing boards 18 ± 2 riders in 60 real seconds with an endless queue; no carrier exceeds its places.
- [x] 3.2 Move riders with their carrier and unload them at the unloading point onto the lift's exit node; a stopped lift holds its riders; a removed lift sets its riders down at its top station; chair rider counts follow boarding and unloading. Verify with edit-mode tests: a 640 m T-bar at 3 m/s delivers a rider in 213 ± 1 real seconds at Play; a rider stays on the same chair while the lift is stopped for 30 s; removing a lift mid-ride leaves its riders at the top node deciding their next move; the chair bar goes down after boarding and up before unloading.
- [x] 3.3 Save each rider's lift and carrier, rebuild carrier rider counts on load, bump the save format version, and load older saves by putting riders on the nearest free up-side carrier at or behind their old position, else at the top station (design §4). Verify with tests: a round trip keeps two riders on the same T-bar carrier; an older-format save with a chair rider loads without error; the `[NotSaved]` reflection test passes.
- [x] 3.4 Update `docs/lifts.md` (ride times as real seconds at Play, boarding onto passing carriers, throughput from carrier spacing) and `docs/visitors.md` where it describes riding. Verify the text matches `specs/lift-riding` and links resolve.

## 4. Drawing riders on carriers

- [x] 4.1 Draw riders at their carrier's riding point from the lift view at the current alpha (Button disc, T-bar side, chair seat) with the lift type's pose (`Ride_Button`, `Ride_TBar`, `Ride_Chair`) (design §3). Verify with play-mode tests: in 120 consecutive frames at varying frame times a T-bar rider's riding point and the bar's riding point coincide within 1 cm; a Button lift rider uses the Button pose; a Quad chair with three riders draws three seated visitors on that chair.

## 5. Integration

- [x] 5.1 Run a reference resort (one T-bar loop, one apartment block, one parking lot, first-season demand) for one game day at Play and at Hyper speed and record in this task's note: rides per visitor, riders per lift, peak queue length, visitors outside at 16:00 and 21:00, lift-pass and accommodation income for the day. Verify both runs give the same numbers and income matches the arrivals.
  - Note: automated as `ReferenceResortBalanceTests` (edit mode; Rich test world with its T-bar loop, apartment block, parking and a small hotel, 12 Jan 2027 05:00 to 21:06). Play and Hyper give identical numbers: 150 visitors, 128 riders, 128 rides (0.85 per visitor, 1.00 per rider), riders per lift [T-bar 1: 128], peak queue 120, outside at 16:00 150, just before 21:00 148, after the 21:00 night 0, lift passes Tl 6750 (expected 6750 from arrivals), accommodation Tl 0 (expected 0), balance 57031. With real-time rides one T-bar carries a day visitor about once a day, so the queue stays long: lift capacity, not visitor speed, now limits rides.
- [ ] 5.2 Profile 500 visitors (with riders on several lifts) at Hyper speed with `VisitorSimulationProfiler` and record frame and simulation times against `docs/engine.md` §10. Verify the frame budget holds and no due step was skipped.
  - Note: not done by hand yet. `VisitorSimulationProfiler` only runs in a development player started with `-mogulProfileVisitors <report>` and measures CPU/GPU frame timings, so it needs a real windowed build on the target machine, not a batch-mode test run. The determinism side is covered by `SpeedDeterminismTests` (Play vs Hyper with visitors, no skipped steps) and `ReferenceResortBalanceTests`.
- [ ] 5.3 Manual check in the editor or a built player: visitors ride up on the T-bars and chairs at the lift's speed and walk and ski at believable speeds at Play, Fast forward and Hyper speed. Record the result in this task's note.
  - Note: not done by hand; this needs a person watching the game. Automated cover: `MotionTimeTests` (walking, skiing and riding advance by simulation seconds at every speed), `LiftRidingTests` (riders board passing carriers and ride at the lift's speed) and the play-mode `RidersOnCarriersTests` (riders are drawn on their T-bar, button or chair with the ride pose).

## Workflow follow-up

- Raise with `game-play-lift-queues` that waits are in real (motion) minutes, or convert them to game time (open question).
- Consider a balance change for the calendar rate, day hours or walking speed once the 5.1 numbers are known.
- Archive the change after review and implementation are complete, sync the specs to `openspec/specs/`, and close issue #94.
