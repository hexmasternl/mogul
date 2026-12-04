# Tasks

## 1. Documentation and tuning

- [x] 1.1 Update `docs/visitors.md` §5 (stay length 3–14 days drawn with reputation, same-day arrival between 10:00 and 20:00; move the stay-type table to "later, with advance bookings"), §6 (day visitors need a parking lot, arrive 08:00–10:00, leave 16:00–18:00), §7 (the lift-and-slope loop rule, 16:00 home, evening venues) and §12 (MVP now includes stay guests). Verify that every rule in specs/ is reflected and that the links resolve.
- [x] 1.2 Add `VisitorTuning` (code defaults from design.md §3–§5) and `VisitorSettingsAsset` under `Content/Settings/`. Verify with an edit-mode test that the default asset equals the code defaults.

## 2. Records, network and saving

- [x] 2.1 Add `Visitor`, `VisitorGroup` and `VisitorRegistry` (stable ids, free list) in `Mogul.Simulation.Visitors`. Verify with edit-mode tests that ids are stable after removal and reuse, and that a group's members share home and stay.
- [x] 2.2 Add `ISlopeSource`, `ResortNetwork` and `ResortNetworkBuilder` (nodes, edges, zone connection rules, rebuild on lift, slope or building change), `HasSkiLoop` and `easiestWayDown`. Verify with edit-mode tests on a fake slope source: a lift without a slope gives no loop; a lift plus a slope from its exit to its base gives a loop; a red-only lift top needs red; a green slope into a junction with only red needs red.
- [ ] 2.3 Save visitors, groups, both random states, queues, the price book, refusal rings, parking lots and the stuck-monitor state in `SaveSnapshot`, and bump the format version. Verify with a round-trip test (a rider stays at the same point of the ride with the same stay and passes), an older-save test (no visitors, default prices), and the `[NotSaved]` reflection test passing.

## 3. Parking lots

- [x] 3.1 Add `ParkingLotDesign` and `ParkingLotRegistry`, placement through `ServiceBuildingPlacement` (valley only, at most 5°, no overlap), and the price-list entries. Verify with edit-mode tests: valid on flat valley ground, "Too steep" above 5°, refused on overlap, build cost charged, capacity 150 visitors.
- [ ] 3.2 Add the Parking lot entry to the Services build row, its preview and its view (terrain-conforming quad, bay decal, entrance sign, snow like the ground). Verify with play-mode tests: place by touch with Confirm, Cancel leaves no trace and removes no tree, and the buttons are at least 44 × 44 px.

## 4. Pricing and passes

- [ ] 4.1 Add the `PriceBook` (default = rounded nightly value, range 0–9,999) and the accept rule. Verify with tests: a new hotel at value Tl 75 is priced Tl 75; at price Tl 300 / value 75 / reputation 50, all 20 groups refuse; at price = value, most accept.
- [ ] 4.2 Add the stay payment (price × guests × nights) and `RefusalMonitor` (3 in 7 days, one Warning with location, re-raised only after a price change or 7 days). Verify with tests: a group of 2 for 7 nights at Tl 80 adds Tl 1,120 as accommodation income; the third refusal raises exactly one Warning; a price change re-arms it.
- [ ] 4.3 Add `PassPlanner.Cheapest` and pass sales for day visitors and stay guests through the economy ledger. Verify with tests for 1–14 days at the default prices (10 → 7 + 3 for Tl 370, 14 → 7 + 7 for Tl 500, 4 → 3 + 1 for Tl 165), the fewest-passes tie-break, and the price at purchase being kept.
- [ ] 4.4 Add the nightly price row (− / + / field, nightly value beside it, shortcut suppression) to the accommodation details panel. Verify with play-mode tests: three taps on + take Tl 75 to Tl 78, buttons are at least 44 × 44 px, typing digits does not move the camera.

## 5. Generator

- [ ] 5.1 Implement the daily generator: season phase demand with the fixed opening day, weekday factors, the reputation factor, stay-guest candidates per accommodation with groups that fit the free beds, stay length from the reputation-weighted draw, and day visitors capped by parking capacity and only with a ski loop. Verify with tests: nothing in November or with demand 0; nothing when all beds are full; no day visitors without a parking lot; stays always 3–14 days with a longer mean at reputation 90 than at 10; more arrivals at reputation 90 than at 10; arrival and leave times in their windows.
- [ ] 5.2 Make the generator deterministic on its own saved stream. Verify with a test that two runs from the same save to noon give the same visitors, appearances and positions.
- [ ] 5.3 Add the development-build spawn command. Verify in a play-mode test that it spawns a stay group in a hotel and a day group at a parking lot on 2 November.

## 6. Agents and movement

- [ ] 6.1 Implement the state machine and the daily routine: start times, staying in without a loop, no going out after a 16:00 arrival, the 16:00 homeward rule with queue and ride completion, evening venue visits, and departure on day start + N. Verify with edit-mode tests for each scenario in `visitor-day-routine`, using a fake network and a stepped clock.
- [ ] 6.2 Implement movement: walking to the nearest allowed node, queues with boarding at capacity, riding on carriers (or along the line where there is no carrier hook), skiing along the centre line with an offset at skill speed, slope choice at start zones, and the skill rule. Verify with tests: the nearest of two lifts is chosen; a beginner never queues for a red-only lift; both slopes from one exit get used; a loop runs ride → ski → queue.
- [ ] 6.3 Implement stuck detection, `StuckMonitor` (one Urgent notification per node with count and location, re-armed when the node is clear) and the 18:00 return home. Verify with tests: 12 visitors at one dead end give one notification saying 12; a new lift at the end zone frees them; a visitor still stuck at 18:00 is home and counted.

## 7. Show me and rendering

- [ ] 7.1 Add the optional `WorldFocus` on `Notification`, `CameraRig.FocusOn`, and the Show me button in the open drawer. Verify with play-mode tests: Show me centres the location and marks the notification read; no button appears without a location; the button is at least 44 × 44 px.
- [ ] 7.2 Add `VisitorRenderSource` feeding `VisitorRenderer` with interpolated positions, poses and palette indices, with visitors inside buildings hidden. Verify in a play-mode test that a skiing visitor is drawn on the slope and a guest in a hotel is not drawn.

## 8. Integration check

- [ ] 8.1 In a play-mode scenario with a hotel, a parking lot, one tow lift and one slope loop, run a game day from 06:00 to 21:00. Verify that guests leave the hotel, ride and ski, stop at 16:00, walk home, day visitors leave from the lot by 18:00, and balance and income rise by the expected accommodation and pass amounts.
- [ ] 8.2 Profile 500 visitors on the Medium tier with the Mono profiling player. Verify the frame-rate target is kept and record the numbers in the change's notes.

## Workflow follow-up

- Archive the change after review and implementation are complete, and sync the new specs to `openspec/specs/`.
