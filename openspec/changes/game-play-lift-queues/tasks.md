# Tasks

## 1. Wait statistics in the simulation

- [x] 1.1 Add `LiftQueueStats` (wait now, Stopped, peak wait today, today's and yesterday's wait sums and boardings) and `QueuedAt` on visitors; update it after `Board` each step and roll the day at lift opening (design §1). Verify with edit-mode tests on the fake world: 120 people at 600 p/h gives 12 min; an empty queue gives 0; a broken-down lift reports Stopped; a peak of 18 min at 11:00 is still 18 at 14:00 and 0 after the next opening; riders who waited 4 and 16 min give an average of 10.
  - Note: decision (design open question, after game-play-real-time-motion): waits are in **motion minutes** (real minutes at Play). A lift's capacity is people per motion hour (carriers move in motion seconds), so 120 people at 600 p/h = 12 min stays true; `QueuedAt` and the measured waits use `VisitorSystem.MotionSeconds`. The wait estimate uses the network lift's capacity at its set line speed (the same figure the carriers are spaced for); a lift is Stopped when its carriers do not board (broken down, closed, switched off) or before `LiftOpenHour`. Schedules stay in game time: peaks reset at lift opening, and the day's waits close at the 21:00 night sweep (not at lift opening as design §1 had it) so the midnight resort value reads the day just played.
- [x] 1.2 Raise the long-queue Warning with the base station location after one continuous game hour at 20 min or more, and re-arm below 10 min (design §5). Verify with edit-mode tests: a lift at 24 min from 10:00 to 12:30 raises exactly one "Queue at <name>: 24 min" warning at 11:00; falling to 8 min and holding 22 min for an hour raises a second; a stopped lift raises none.
  - Note: the spell is one continuous **game** hour (a schedule; one real minute at Play) at 20 motion minutes or more; Stopped ends a spell but does not re-arm. Thresholds are `VisitorTuning.LongQueueMinutes` / `QueueRearmMinutes` / `LongQueueHoldHours`. Shares the commit with 1.1 (one `LiftQueueStats.Update`).
- [x] 1.3 Save and load `QueuedAt` and the queue statistics, bump `SaveFormat.Current` to the next free version, and load older saves with empty statistics (design §7). Verify with tests: a round trip keeps an 18 min peak and the warned flag; an older-format save loads with empty statistics; the `[NotSaved]` reflection test passes; same-commands runs at normal and fastest speed end with the same peaks and average.
  - Note: save format 14 (`V13ToV14`: queued visitors get `QueuedAt` = the saved motion clock, no statistics); fixture `v14.mgl`. The speed check extends `ReferenceResortBalanceTests` (Play vs Hyper): both runs give peaks [1: 7 min, 2: 0 min, 3: 0 min] and an average of 3.141 min over 116 boardings (after the 3.1 follow-up: peaks [1: 9 min, 2: 0 min, 3: 0 min], 3.499 min over 128 boardings, still equal at both speeds).

## 2. Queue positions

- [x] 2.1 Add `QueuePlaces` (lanes of 10 places 1.2 m apart, lanes 1.5 m apart, snaking from the loading point; overflow in one line behind the entrance) and queue-area sizes per lift type in `VisitorTuning` (tow 40, chair 60, detachable 80), and set queued visitors' positions to their place each step (design §2). Verify with edit-mode tests: ten queued visitors stand on ten distinct places with the first nearest the loading point; after one boarding each moves one place forward; 50 at a tow lift give 40 in the area and 10 behind the entrance.
  - Note: lanes run across the lift axis, the first place one spacing behind the loading point and lane 0 to the lift's right, so the front is nearest; the overflow line goes straight back from the area's last place. Queued visitors walk to their place at walking speed each step (instead of jumping), so the line shuffles forward smoothly and newcomers walk in from the base node.
- [ ] 2.2 Check in a play-mode scene that queued visitors are drawn in lanes with the standing pose and shuffle forward smoothly as riders board, and that the frame-rate target holds with 500 visitors (visitor-movement "Visitors are drawn where they are"). Record the frame time in the task notes.

## 3. Queue-aware lift choice

- [x] 3.1 Replace nearest-lift choice with travel time plus wait, filtering lifts at 20 min or more or Stopped unless every candidate is, tie-breaking by distance then lift id, both at zones/lift exits and from buildings and lots (design §3). Verify with edit-mode tests: lift A at 20 m and 15 min vs. lift B at 150 m and 2 min → B; equal waits → the nearer lift; a single lift at 25 min is still chosen; the existing visitor-movement tests still pass.
  - Note: cost = walk time (edge length ÷ walking speed; connections are walked too) + wait in seconds, where the wait is estimated from the queue's length at the moment of choosing (so visitors deciding in the same step see each other). Zones have no wait. A lift counts as Stopped for the choice only when its carriers do not run; before the lifts open, visitors still head for the lift they will queue at (otherwise day visitors arriving before 08:30 walked to a zone instead).
  - Note (follow-up from the 6.1 scenario): the wait at choice time counts the queue plus visitors already walking to that lift (a per-step cache), otherwise a crowd arriving together all picked the nearer lift. Whether to walk to a zone or a lift keeps the old nearest rule; the cost choice runs among lifts only (counting walkers made zones win and riders fell from 116 to 30 in the reference day).

## 4. Resort value

- [x] 4.1 Add the queue multiplier curve to `ResortValueTuning`, pass yesterday's average wait into the valuation, multiply Lift service, and add the long-queue reason text (design §6). Verify with edit-mode tests: base 80 and 20 min gives 56; 4 min leaves it unchanged; no complete day gives 1.0; a resort with ample capacity and 25 min average whose Lift service is a top reason reads "Lift queues are too long (average wait 25 min)"; the existing resort-value tests still pass.
- [x] 4.2 Update `docs/resort-value.md` (Lift service formula, reason texts, a worked example line) and `docs/lifts.md` §5 (queue lanes and area sizes, wait estimate, badge, notification, what is not built yet). Verify that the text matches `specs/resort-value` and `specs/lift-queues` and the links resolve.

## 5. UI

- [x] 5.1 Add Queue, Wait now and Peak wait today rows to `LiftDetailsContent`, refreshed every frame. Verify with edit-mode UI tests: the open panel goes from Queue 60 / 6 min to Queue 120 / 12 min without reopening; a broken-down lift reads Stopped; the panel still fits at 1280×720 without overlapping the HUD.
  - Note: verified as play-mode tests instead (the panel needs the game scene): `LiftQueueUiTests.TheOpenPanel_FollowsTheQueue_WithoutReopening_AndAStoppedLiftReadsStopped` (6 → 12 min without reopening, Stopped after a breakdown, the peak stays); the existing `HudLayoutTests` 1280×720 details-panel check still passes with the three extra rows.
- [ ] 5.2 Add `LiftWaitBadges`: a pooled 44×44+ button per lift at 5 min or more, positioned over the base station each frame, with band icon and "N min" text in design-system tokens, hidden behind the camera and for stopped lifts; clicking or tapping selects the lift and opens its panel (design §4). Verify with edit-mode UI tests: a badge appears at 12 min with the 10–19 icon and disappears at 3 min; a click opens the lift's details panel; the laid-out size is at least 44×44 reference pixels. Check the badge contrast in day and night themes and record it in the task notes.

## 6. Integration check

- [ ] 6.1 In a play-mode scenario, build two tow lifts from the same slope end zone, one short and one long, spawn enough visitors to overload the nearer one, and run a day. Verify: queues stand in lanes; badges appear; visitors spread to the second lift; a one-hour 20+ min queue raises one Warning whose Show me centres the base station; the next night's resort value shows the lowered Lift service when the average wait was long.

## Workflow follow-up

- Coordinate with #59 (map overlays): its queue-time overlay should read the wait from `LiftQueueStats`.
- Whichever open change lands later takes the next free save-format version.
- Archive the change after review and implementation, and sync the specs to `openspec/specs/`.
