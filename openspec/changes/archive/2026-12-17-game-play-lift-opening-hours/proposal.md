# Proposal

> GitHub issue: [#130 [Game] - Lift opening hours: open 08:30, close 17:30 after the last rider, early queueing from 08:00](https://github.com/hexmasternl/mogul/issues/130)

## Why

Lifts have no real opening hours. A built, working lift runs its cable day and night, boarding is only held back before 08:30 by the visitors' clock, and the hours that do exist disagree: lift works reopen between 08:30 and 16:30, visitors head home at 16:00, pass sales and rentals stop at 16:00 and the statistics count 08:30 to 16:00. Players get no ski-day rhythm (morning rush, last run, lifts closing), and the scattered constants make every time-of-day feature drift further apart.

## What Changes

- **One set of lift hours.** A single tunable set of values: early queueing **08:00**, opening **08:30**, closing **17:30**. Lift operation, lift works, the visitor day, the day-visitor leaving window, pass sales, ski rentals and the lift-uptime statistics all read it. The separate 16:30 and 16:00 values go away.
- **Lifts stop outside the hours.** Before opening and after closing an idle lift's cable stands still. At 08:30 every lift able to run starts with its normal smooth start. A lift built outside the hours waits for the next opening.
- **Early queueing.** From 08:00 visitors may join a closed lift's queue; they board front first when it opens. Pass sales points and ski rentals serve from 08:00 so early visitors can get a pass and gear first. Waiting before 08:30 is not counted towards a long wait.
- **Run until empty.** At 17:30 every queue closes to newcomers. A lift keeps running and boarding the visitors already queued, and stops once its queue is empty and nobody is on its line.
- **Late restart.** A lift that becomes able to run after 17:30 restarts only if visitors are queued for it or on it, carries them and stops; otherwise it stays stopped until 08:30.
- **Statuses.** The wait of a lift stopped by the hours reads **Closed**; the lift details panel shows **Closed – opens 08:30**, and **Closing** while it empties after 17:30.
- **Visitor day.** Visitors stop joining queues at 17:30 instead of 16:00. Stay guests go out between 08:00 and 11:00. Day visitors leave between 17:30 and 19:00 instead of 16:00 to 18:00.
- **BREAKING** (behaviour and balance): lifts run about 9 instead of 24 hours a day, so per-hour running costs and wear drop accordingly. Rates are not changed here.

## Capabilities

### New Capabilities
- `lift-opening-hours`: the shared lift hours, when a lift's cable runs or stands still, early queueing, the queue closing at 17:30, run-until-empty, the late restart, and saving a lift that is emptying.

### Modified Capabilities
- `lift-queues`: the wait reads Closed outside the hours; visitors may queue at a closed lift from 08:00; the queue closes at closing time.
- `lift-riding`: boarding happens only while the lift is open or emptying after closing.
- `lift-works`: reopening uses the shared hours (17:30 instead of 16:30) and the late-restart rule.
- `visitor-day-routine`: going out from 08:00, heading home at closing time instead of 16:00.
- `visitor-arrivals`: day visitors leave between closing time and 19:00.
- `visitor-mood`: waiting before opening does not count towards the accepted wait.
- `lift-pass-offices`: sales points serve from the early-queueing time until closing time.
- `ski-rental`: rentals serve from the early-queueing time until closing time.
- `object-details-panel`: the lift status adds Closed – opens 08:30 and Closing.
- `motion-time`: the heading-home scenario follows the closing time.
- `tow-lift-operation`, `chair-lift-operation`, `detachable-lift-operation`, `gondola-operation`: a new lift starts running when built only inside opening hours.

## Impact

- **Code:** `VisitorTuning` hour fields and `GameSession.LiftOpeningHour` / `LiftClosingHour` / `IsLiftOpeningTime` replaced by one lift-hours source; `VisitorSystem` (queues, boarding, agents, mood, passes, retail, inspect, day events), `GameSession.LiftWorks`, `GameSession.Statistics`, the lift operation start/stop paths for all lift types, the lift details panel and the wait badge; save data for the emptying state.
- **Balance:** running costs and wear per running hour now apply to about 9 hours a day; a rebalance may follow (open question).
- **Dependencies:** the `visitor-arrivals` delta is written on top of `game-play-main-road-cars` (#120), which should be archived first. `game-play-statistics-panel` counts operating minutes in the lift opening hours and picks up the new closing time. Issue #129 (car speed) changes arrival timing but not these hours.
- **Tests:** EditMode tests for the hours, opening, early queueing, run-until-empty, late restart, saving, and the visitor routine; PlayMode test for the new statuses in the details panel. Existing tests that assume 16:00 or lifts running all day need updating.

## Assumptions & open questions

- **Assumption:** outside the hours an idle lift's cable physically stops; per-hour running cost and wear rates stay unchanged. **Open question:** should running costs and wear be rebalanced now lifts run about 9 hours a day?
- **Assumption:** the wait reads **Closed** (not Stopped) when only the hours stop a lift; fault statuses (Broken down, Closed for safety, Mechanic on the way, Being serviced, Awaiting inspection, No certificate, works) take precedence over Closed and Closing.
- **Assumption:** waiting before 08:30 does not weigh on mood, and a closed lift raises no long-queue notification.
- **Assumption:** pass sales points and rentals open at 08:00 and stop at 17:30.
- **Assumption:** day visitors leave between 17:30 and 19:00, and the stuck-visitor return moves from 18:00 to 19:00.
- **Assumption:** "late arrivals stay in" keeps 16:00; the sports shop keeps "lift opening to 19:00".
- **Note:** midwinter sunset is about 16:47 (`daylight-cycle`), so the last hour in December and January is in twilight. Lighting is unchanged.
