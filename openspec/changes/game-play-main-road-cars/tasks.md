# Tasks

## 1. Main road (simulation)

- [x] 1.1 Pick the main road points from the committed base map (west map edge → right turn along the foot of the mountain → right turn → south map edge, turns of at least 60 m radius sampled every 10 m) and store them as `InfrastructureTuning.MainRoad` in place of `ValleyRoad`. Verify with an EditMode test that checks every design D1 constraint against the committed map: at most 5° per segment, at least 1 km inside the start area on the valley floor, clear of the service road and the apron band, and both ends on the map edge.
- [x] 1.2 Give `RoadNetwork` two map-edge nodes (the fixed road's first and last points), compute reachability from both, and lay the main road in `GameSession` on new game and on load. Verify with tests for the `roads` scenarios *New game*, *Two ends* and *Joined road*.
- [x] 1.3 Keep the old valley road stub as a fixed connector on older saves when a player road or lot entrance is joined to it, extended straight to the nearest main road point, and save the legacy marker. Verify with tests for *Road joined to the old stub* and *Nothing on the stub*.

## 2. Cars (simulation)

- [x] 2.1 Add separate day group size weights (1 to 8, default {15, 35, 20, 30, 4, 3, 2, 1}) to `VisitorTuning` and `balance.json`, and stop capping day groups by parking capacity in `DayVisitors` (groups start with no lot). Keep stay groups at 1 to 4. Verify with tests for *A new day visitor group*, *Large groups are rare* and an unchanged stay group size.
- [x] 2.2 Add car models (Hatchback, Estate, Van), the car palette (at least six colours, from a new `car` group in `design-system/tokens.json`), and the entry and exit end to `Car`, drawn from the seeded generator stream at spawn. Verify with tests for *Small group*, *Large group*, *Variety*, *Colours vary*, *Both ends used* and determinism after a reload.
- [x] 2.3 Move the lot choice to car spawn: pick the nearest connected lot by road with a free bay and visitor room, reserve the bay, and set the group's home. Verify with tests for *Nearest lot by road*, *Reserved bays are not shared*, *Morning wave* and *Two lots*.
- [x] 2.4 Add the `DrivingThrough` state: route along the main road to the other end, remove the group, and add its size to the day's turned-away count. Leaving cars use a random end. Verify with tests for *No room*, *No parking*, *Lot not connected*, *Turned-away count* and *Leaving*.
- [x] 2.5 Make sure 8-member day groups work with lessons, lockers, the shuttle and the visitor inspection list. Verify with an EditMode test that plays a day for an 8-member group.

## 3. Parking warnings

- [x] 3.1 Add `ParkingWarnings` (once per game day each, saved): "No parking lot" with its two message variants and Show me at the main road in the start area, and "Parking full" with Show me at a full lot. Verify with tests for *No lots at all*, *Lots but none connected*, *Once a day*, *All lots full*, *Room left* and *Load after a warning*.

## 4. Presentation and tools

- [x] 4.1 Draw roads as a dark asphalt surface (a new `road-surface` token, Day and Night) with snow banks and edge posts, the same with and without snow. Verify in Play mode at the default camera distance, on a snowy map in Day and Night, that the main road is clearly visible, and with a view test that a built road draws its banks.
  - *Applied:* `MainRoadReview` (explicit PlayMode test) renders the start-area stretch at noon and 22:00 from about the default camera distance (~170 m) with a temporary camera, because the new-game camera looks north past the road; the road reads clearly in both. The old road ribbon was wound back to front and culled from above, which is why roads were hard to see; the surface now sits 0.4 m over the sampled ground because the terrain LOD draws a little above it. Edge posts are instanced draws and do not appear in an off-loop `Camera.Render()`, so the view test counts them instead.
- [x] 4.2 Draw the car models, instanced per model and coloured per car. Verify in Play mode that a busy morning shows small and large cars in several colours, and that a car keeps its colour from arrival to departure.
  - *Applied:* `CarMeshes` builds the Hatchback, Estate and Van from boxes (body submesh in the car's colour, dark trim submesh); `InfrastructurePresenter` draws one instanced batch per model and colour. `MainRoadReview` renders a lot with 18 parked cars of all three models and eight colours and four cars on the main road (`Builds/Review/main-road-cars-day.png`). Colour from arrival to departure is checked by `VisitorCarTests.ACar_EntersAtItsEnd_AndKeepsItsColourFromArrivalToDeparture`; the review captures now render during normal frames so instanced draws appear.
- [x] 4.3 In `InfrastructureBuildMode`, highlight every road inside the play area while the tool waits for its first point, and show the hint "Tap a road to start" with a Show road button of 44 × 44 reference pixels that moves the camera to the nearest main road point inside the play area. Verify with PlayMode tests for *Highlight on start*, *Show road by touch* and *Start on the main road*, by mouse and by touch alone.
  - *Applied:* `RoadStartPlayTests` covers the highlight (only pieces inside the play area, 20 m each, pulsing in `brand`), the hint, Show road (44 × 44) by mouse and touch, and starting on the main road by simulated mouse and by touch alone. The start camera bounds stopped the focus at z 800 m, so the main road (z 465 m) could not be brought into view; the south edge is now z 420 m (`CameraBounds.Start`, `CameraSettings.asset`, delta spec `camera-navigation`). #122 (free camera movement) will replace these bounds.

## 5. Saving

- [ ] 5.1 Bump the save format version. Save car model, colour, entry and exit end, the `DrivingThrough` state, the turned-away count, the warning days and the legacy stub marker. Give cars from older saves a fitting model and a random colour. Verify with round-trip tests for the *Round trip* and *Older save* scenarios of `visitor-cars`, and add the new format fixture.

## 6. Docs and integration

- [ ] 6.1 Update `docs/visitors.md` §6 (main road with two ends, choosing a lot on entering, drive-through, turned-away visitors, warnings, day groups of 1 to 8) and `docs/accomodations.md` (Getting there). Verify that both match the specs.
- [ ] 6.2 Play a season day in a new game: build a road from the main road to a 40 × 25 m lot by touch alone, and let a busy day fill it. Verify that cars come from both ends in several models and colours, that the lot fills, that later cars drive through, that one "Parking full" warning appears with a working Show me, and that saving and loading mid-morning keeps every car in place.
