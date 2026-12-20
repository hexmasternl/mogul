# Tasks

## 1. Injuries in the visitor simulation

- [x] 1.1 Add `InjuryTuning` and `InjuryModel` (chance from the named factors, severity roll, injury point) with `IInjuryConditions` (snowfall rate, effective avalanche danger returning null until avalanche danger exists, surface factor 1.0) (design §3). Verify with edit-mode tests: expert on black without snowfall gives 0.0325%; beginner on green at 3 cm/h gives 0.013% × 2.5 × 1.5 × 1.3; advanced on green gives 0.013% × 0.6; avalanche danger 3 on an exposed slope multiplies by 1.5 and null leaves it unchanged; 10,000 severity rolls give 57–63% minor.
- [x] 1.2 Roll injuries once per slope run in `VisitorSystem.Travel` with the seeded random, store the injury point, and calibrate the base chance (design §3). Verify with edit-mode tests: three runs give three rolls; a long fake-world simulation of 20,000 skier days on green, blue and red slopes gives 1–3 injuries per 1,000; same commands at normal and fastest speed injure the same visitors at the same places. Record the measured rate in the task notes.
- [x] 1.3 Handle minor injuries: half speed to the end of the slope, then walk to the nearest medical centre (new walk-to-clinic path like `WalkToVenue`) or home, no more skiing today. Verify with edit-mode tests: with and without a medical centre, matching the `visitor-injuries` "Minor injury" scenarios; the rest of the group keeps skiing.
- [x] 1.4 Handle moderate injuries: `VisitorState.Injured` at the point, alarm to the rescue system, group stop for the day. Verify with edit-mode tests: the visitor stays at the point; the other two group members stop joining queues and head home after finishing their current ride or run.
- [x] 1.5 Count today's minor and moderate injuries, rolled at lift opening, and raise the Info / Warning injury notifications with world location (design §7). Verify with edit-mode tests matching the `visitor-injuries` notification and statistics scenarios.

## 2. Ski patrol

- [x] 2.1 Add `RescueSystem` and `RescueState` with patrollers, hire (max 2 per station, spots 0 then 1), wage Tl 200 per day through `IWageSink`, and dismiss (design §1, §2), stepped by `GameSession`. Verify with edit-mode tests: first hire, full station unchanged, Tl 10,000 → Tl 9,600 after hire plus one day start, dismiss during a rescue reopens it with the same alarm time and puts a carried patient down.
- [x] 2.2 Implement alarm, claiming by ground distance, the activity cycle (ride at 30 km/h, step off, 10 min treatment, step on, ride to the nearest medical centre or own station, 5 min hand-over, next rescue or return) and work through the night (design §1, §4). Verify with edit-mode tests: nearest of two patrollers claims; 1,000 m ride takes 2 game minutes; treatment ends 10 min 20 s after arrival; with a waiting rescue the patroller goes straight on; without a medical centre the patient leaves the resort after hand-over; a rescue open at 16:30 is completed after closing.
- [x] 2.3 Add the valley rescue for alarms with no patroller employed (design §5). Verify with edit-mode tests: an 11:00 injury without patrol is taken away at 12:00 with a 60-minute response; a patroller hired at 11:10 does not claim it.
- [x] 2.4 Track response times and today's rescue statistics, and apply the nightly rescue reputation penalty after `Reputation.Night` (design §6). Verify with edit-mode tests: responses of 6 and 14 min average 10; rescues of 8, 25 and 45 min lower reputation by 2; four valley rescues lower it by 5; reputation never goes below 0; the existing reputation tests still pass.
- [x] 2.5 Raise the "Injured skier still waiting" Warning once per rescue after 20 minutes without a patroller on the way (design §7). Verify with edit-mode tests: a busy single patroller gives one warning for the second rescue; a valley rescue gives none; a rescue a patroller reached within 20 minutes gives none.

## 3. Medical treatment

- [x] 3.1 Add patients at the medical centre (`VisitorState.Carried`, `InTreatment`, treatment 2 h / 30 min, no capacity limit), the fee booking (Tl 400 / Tl 80) and the per-centre day statistics (design §4). Verify with edit-mode tests: a hand-over at 11:20 ends at 13:20; one moderate and two minor patients book Tl 560; statistics read 2 patients and Tl 480 for one moderate and one minor.
- [x] 3.2 Send treated visitors home and end the stay early for moderate injuries (also for valley rescues and station hand-overs). Verify with edit-mode tests: a stay guest with 3 more nights leaves with their group the next morning and their beds become free; a minor walk-in skis again the next day; a day visitor's group leaves the same day.

## 4. Visuals

- [x] 4.1 Add `PatrollerPresenter`, `PatrollerView` and `PatrollerFigure` (the medic figure of game-art-detail-staff-uniforms: white ski suit with a red cross on the back, red helmet) with the snowmobile-with-rescue-sled model, parked in their spot when idle and hiding the included vehicle in that spot, interpolated while riding, kneeling while treating (design §2, §8). Check that the sled model fits spot 1 inside the footprint and record the result (shift in the presenter if not). Verify in a play-mode scene at the fastest speed that the ride is smooth, on the terrain and facing its direction, and compare the patroller with a mechanic and visitors at the default camera distance; record screenshots in the task notes.
- [x] 4.2 Add the visitor poses lying in the snow (skis or board beside) and lying on the sled, and the half-speed minor-injury run. Verify in a play-mode scene that a forced moderate injury shows the lying visitor until loading and then on the sled until hand-over, and that the frame-rate target with 500 visitors holds.

## 5. UI and debug control

- [x] 5.1 Add `RescueStationDetailsContent` (patrollers with activity texts and Dismiss with Confirm / Cancel, Hire patroller disabled at 2, wage, waiting rescues, today's injuries, rescues and average response or a dash) and `MedicalCentreDetailsContent` (patients in treatment, today's patients and fees), refreshed while open (design §9). Verify with edit-mode UI tests matching the `object-details-panel` scenarios; every control is at least 44×44 reference pixels and the panel fits at 1280×720 without overlapping the HUD.
- [x] 5.2 Add the "Injure a visitor" Debug control for development builds and the editor. Verify with tests: it injures one skiing visitor where they are and raises the alarm; it does nothing with no one skiing; it is stripped from release builds (checked like the snowfall debug controls).

## 6. Saving

- [x] 6.1 Add `RescueSnapshot` and the visitor injury fields and states to the save, bump `SaveFormat.Current` to the next free version, and load older saves with no patrollers, rescues or injuries (design §10). Verify with tests: a patroller riding down with a patient continues to the same medical centre after save and load; an injured visitor still lies at the same point with the alarm open; a patient with 40 minutes left finishes 40 minutes later with one fee; an older-format save loads empty; the `[NotSaved]` reflection test passes.

## 7. Docs and integration

- [x] 7.1 Add a "What is built" note to `docs/emergency-services.md` §2 with the numbers chosen here (chance and factors, severities, 2 patrollers per station, Tl 200, timings, fees, valley rescue, reputation penalty). Verify that the text matches the specs and the links resolve.
- [ ] 7.2 In a play-mode scenario, build a slope loop, a rescue station with one patroller and a medical centre, spawn visitors and use "Injure a visitor" twice in quick succession. Verify: two Info notifications with Show me; the patroller rescues the first, then the second without returning; the second raises the waiting Warning if it waits 20 minutes; both patients are treated and fees booked; the station panel shows 2 rescues and their average; the next night's reputation reflects slow rescues.
