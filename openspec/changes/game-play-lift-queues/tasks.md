# Tasks

## 1. Wait statistics in the simulation

- [ ] 1.1 Add `LiftQueueStats` (wait now, Stopped, peak wait today, today's and yesterday's wait sums and boardings) and `QueuedAt` on visitors; update it after `Board` each step and roll the day at lift opening (design §1). Verify with edit-mode tests on the fake world: 120 people at 600 p/h gives 12 min; an empty queue gives 0; a broken-down lift reports Stopped; a peak of 18 min at 11:00 is still 18 at 14:00 and 0 after the next opening; riders who waited 4 and 16 min give an average of 10.
- [ ] 1.2 Raise the long-queue Warning with the base station location after one continuous game hour at 20 min or more, and re-arm below 10 min (design §5). Verify with edit-mode tests: a lift at 24 min from 10:00 to 12:30 raises exactly one "Queue at <name>: 24 min" warning at 11:00; falling to 8 min and holding 22 min for an hour raises a second; a stopped lift raises none.
- [ ] 1.3 Save and load `QueuedAt` and the queue statistics, bump `SaveFormat.Current` to the next free version, and load older saves with empty statistics (design §7). Verify with tests: a round trip keeps an 18 min peak and the warned flag; an older-format save loads with empty statistics; the `[NotSaved]` reflection test passes; same-commands runs at normal and fastest speed end with the same peaks and average.

## 2. Queue positions

- [ ] 2.1 Add `QueuePlaces` (lanes of 10 places 1.2 m apart, lanes 1.5 m apart, snaking from the loading point; overflow in one line behind the entrance) and queue-area sizes per lift type in `VisitorTuning` (tow 40, chair 60, detachable 80), and set queued visitors' positions to their place each step (design §2). Verify with edit-mode tests: ten queued visitors stand on ten distinct places with the first nearest the loading point; after one boarding each moves one place forward; 50 at a tow lift give 40 in the area and 10 behind the entrance.
- [ ] 2.2 Check in a play-mode scene that queued visitors are drawn in lanes with the standing pose and shuffle forward smoothly as riders board, and that the frame-rate target holds with 500 visitors (visitor-movement "Visitors are drawn where they are"). Record the frame time in the task notes.

## 3. Queue-aware lift choice

- [ ] 3.1 Replace nearest-lift choice with travel time plus wait, filtering lifts at 20 min or more or Stopped unless every candidate is, tie-breaking by distance then lift id, both at zones/lift exits and from buildings and lots (design §3). Verify with edit-mode tests: lift A at 20 m and 15 min vs. lift B at 150 m and 2 min → B; equal waits → the nearer lift; a single lift at 25 min is still chosen; the existing visitor-movement tests still pass.

## 4. Resort value

- [ ] 4.1 Add the queue multiplier curve to `ResortValueTuning`, pass yesterday's average wait into the valuation, multiply Lift service, and add the long-queue reason text (design §6). Verify with edit-mode tests: base 80 and 20 min gives 56; 4 min leaves it unchanged; no complete day gives 1.0; a resort with ample capacity and 25 min average whose Lift service is a top reason reads "Lift queues are too long (average wait 25 min)"; the existing resort-value tests still pass.
- [ ] 4.2 Update `docs/resort-value.md` (Lift service formula, reason texts, a worked example line) and `docs/lifts.md` §5 (queue lanes and area sizes, wait estimate, badge, notification, what is not built yet). Verify that the text matches `specs/resort-value` and `specs/lift-queues` and the links resolve.

## 5. UI

- [ ] 5.1 Add Queue, Wait now and Peak wait today rows to `LiftDetailsContent`, refreshed every frame. Verify with edit-mode UI tests: the open panel goes from Queue 60 / 6 min to Queue 120 / 12 min without reopening; a broken-down lift reads Stopped; the panel still fits at 1280×720 without overlapping the HUD.
- [ ] 5.2 Add `LiftWaitBadges`: a pooled 44×44+ button per lift at 5 min or more, positioned over the base station each frame, with band icon and "N min" text in design-system tokens, hidden behind the camera and for stopped lifts; clicking or tapping selects the lift and opens its panel (design §4). Verify with edit-mode UI tests: a badge appears at 12 min with the 10–19 icon and disappears at 3 min; a click opens the lift's details panel; the laid-out size is at least 44×44 reference pixels. Check the badge contrast in day and night themes and record it in the task notes.

## 6. Integration check

- [ ] 6.1 In a play-mode scenario, build two tow lifts from the same slope end zone, one short and one long, spawn enough visitors to overload the nearer one, and run a day. Verify: queues stand in lanes; badges appear; visitors spread to the second lift; a one-hour 20+ min queue raises one Warning whose Show me centres the base station; the next night's resort value shows the lowered Lift service when the average wait was long.

## Workflow follow-up

- Coordinate with #59 (map overlays): its queue-time overlay should read the wait from `LiftQueueStats`.
- Whichever open change lands later takes the next free save-format version.
- Archive the change after review and implementation, and sync the specs to `openspec/specs/`.
