# Tasks

## 1. Catalogue and trip profile

- [x] 1.1 Add `CableCarType` and `CableCarCatalogue` in `Mogul.Simulation/Lifts/CableCar/` with Cable car 80, 100 and 150, pinned ids `lift.cablecar.80/100/150`, the shared motion values, line limits, tower heights, comfort 85, exposure 0.1, wind limit 80 km/h, up only and the Cable car research id (design §1). Verify with edit-mode tests: exactly three types, ids match, every value in `specs/cable-car-catalogue`, all three carry the same research id, all unlocked without a research system.
  - Note: one `CableCarType` struct (id, name, cabin size) with the shared values as catalogue constants, like the gondola catalogue; the line speed setting's lower bound is 2.0 m/s (`cable-car-operation`) and the stop deceleration 1.0 m/s² lives here too. Research id `research.lifts.cable-car`, the existing node in `research-tree.json`; the node stays `planned` with no unlocks (as the gondola node), so research never locks cable cars yet and `IsLiftUnlocked` answers yes for all three.
- [ ] 1.2 Add `CableCarProfile` (travel time, trip time, capacity, `s(t)`, triangular case) and `CableCarFigures` (design §2). Verify with edit-mode tests: 2,500 m at 12 m/s → travel 232.3 s, Cable car 100 trip 352.3 s and ≈ 1,022 p/h; at 6 m/s → travel 428.7 s and ≈ 656 p/h; Cable car 150 on 1,000 m → ≈ 2,375 p/h; Cable car 80 on 3,500 m → ≈ 661 p/h; a 200 m path uses the triangular profile; `s(t)` continuous in position and speed; two figure computations of one line equal.

## 2. Line solver

- [ ] 2.1 Add `CableCarLine` (stations, towers with distance and height, tracks 12 m apart) and the sagging cabin path (chord minus 4 % parabola, saddle heights) (design §3). Verify with edit-mode tests: a 2,000 m span sags 80 m at mid-span; the path meets platforms and saddles exactly; tracks are 12 m apart.
- [ ] 2.2 Add `CableCarLineSolver` checks in the spec order: on the map, uphill, length, station and tower ground (base 10°/2 m, top 45°/25 m, tower 45°), span, gradient over 10 m, bend over a tower, clearance (15 m ground, 5 m tree crowns, outside the 60 m approaches), obstacles in footprints and approaches, crossing other lifts with 15 m clearance, each with the spec's reason text and a marked place. Generalise `ITowTerrain` into a shared lift terrain interface if needed and keep the tow solver tests passing. Verify with edit-mode tests on fake terrain for every scenario in `specs/cable-car-line`.
- [ ] 2.3 Add the tower suggestion (fewest towers 0–3, lowest total height, earliest positions; fewest problems when none passes) and height choice for player layouts, with the 2–3 tower search runnable off the main thread and cached per station pair (design §3). Verify with edit-mode tests: free span over a valley → 0 towers; convex 3,000 m slope → ≥ 1 tower and valid; same input twice → same towers; moving a tower re-chooses heights; no fourth tower; a 3,500 m worst-case suggestion finishes within 200 ms in the job.
- [ ] 2.4 Add cable cars to `LiftRegistry` and its occupancy (footprints and approaches only), clearing of trees and rocks in them, and a `BuildCableCarCommand` charging the price (design §4, §8). Verify with edit-mode tests: building removes exactly the marked trees and rocks; trees under the open line stay; a later tow line through a cable car footprint fails with "Another lift is in the way.", while a slope under the line is allowed; the balance drops by the quoted price.

## 3. Operation and riders

- [ ] 3.1 Add `CableCar`, `CableCarState` and `CableCarSystem`: two cabins on the haul rope, phases travel/dwell, doors, bullwheel rate, stop at 1.0 m/s² and resume, speed latched at the next trip, swing ≤ 5° settling within 10 s (design §2). Verify with edit-mode tests: cabins at opposite ends, passing at the middle, stopping exactly at the platforms, 120 s dwell with doors open, doors closed while moving, stop from 12 m/s within 12 s and resume to finish the trip, speed change from the next trip, 30 vs 144 Hz same positions within 1 cm.
- [ ] 3.2 Add batched boarding and unloading in `VisitorSystem` and the cable car's `NetworkLift` (capacity, effective speed, entrance, exit, slope start zone connection) (design §5). Verify with edit-mode tests: 230 in the queue → 100 board in order; a group of four that doesn't fit waits; riders ride for the travel time and leave by the exit; the down cabin is empty; a slope starting at the top exit is reachable in routing.
- [ ] 3.3 Add `DefaultPrices` entries and `LiftWearTable` wear for the three types, and the running cost per hour (design §8). Verify with edit-mode tests: price of a 2,500 m Cable car 100 = 2 × station + 2,500 × per metre + trees; running cost booked each game hour while running.
- [ ] 3.4 Save and load cable cars in a `CableCarSnapshot`, bump `SaveFormat.Current` to the next free version (design §10). Verify with tests: round trip 600 m into a trip with 70 riders restores line, speed, phase and the same riders; an older save loads with no cable cars; the `[NotSaved]` reflection test passes.
- [ ] 3.5 Update `docs/lifts.md` §2 (cable car row: cabins 80/100/150, 12 m/s, 0–3 towers, spans up to 2,500 m, top station on rock), §3 (trip time with acceleration and the 120 s dwell, worked example matching the catalogue tests) and §4 (cable car build steps and the Towers step). Verify the text matches `specs/cable-car-catalogue` and `specs/cable-car-build-tool` and the links resolve.

## 4. Summit stations

- [ ] 4.1 Add the `MapAltitude` summit band (2,600 m), `SummitStations` with the query, the `FirstSummitLiftBuilt` event and the saved `SummitReached` flag, and the Summit view mark for Panorama restaurants within 200 m (design §6). Verify with edit-mode tests for every scenario in `specs/summit-stations`, including a chairlift at 2,450 m (not summit), a restaurant built before the lift, an Alpine hut (no mark), and load without a second event.

## 5. Models

- [ ] 5.1 Build the cable car kit in `art/blender/lifts/cablecar/cablecar.blend` (LFS) through the Blender MCP server with saved `build_*.py` scripts: base station (boarding hall, platforms, drive room with bullwheel, counterweight shaft, entrance, name board), top station body (platforms, rope anchorage, viewing terrace, exit), lattice tower sections and crossarm with saddles, three cabins with carriage, hanger, doors open and closed and standing points, LOD1 for every part (design §9). Verify with a script report: cabin floors 26–28 / 32–35 / 48–52 m², 80 / 100 / 150 standing points, tracks 12 m apart, station ≤ 12,000, 60 m tower ≤ 3,000, cabin ≤ 1,500 triangles, LOD1 ≤ 30 % of LOD0, only palette, snow, cable and cover-glass materials; and `look` renders close up and from the default camera next to a detachable terminal, self-reviewed for "base and top told apart" and "told apart from other lifts".
- [ ] 5.2 Export FBX to `game/Assets/Mogul/Content/Models/Lifts/CableCar/`, create prefabs and a `CableCarModelInfo` asset. Verify with editor asset tests: every part and pose exists, standing points per cabin, triangle caps per part and LOD, allowed materials only, FBX files in LFS.

## 6. Presentation and sandbox

- [ ] 6.1 Add the cable car view: stations, towers, the generated top-station plinth from terrain samples, track and haul ropes along the cabin path, two cabins with doors, swing and standing riders, the turning bullwheel, snow on the roofs (design §9). Verify in play-mode tests: plinth meets the ground with no gap on 40°/22 m ground; ropes pass over saddles; a 3,500 m line with 3 towers stays within 45,000 triangles at full detail.
- [ ] 6.2 Add `CableCarSandbox.unity` with one hand-made line per type (one with no towers over a valley, one with three towers, one to the summit). Verify by running it: cabins shuttle, pass halfway, dwell with doors open, swing on arrival; record a short self-review in the task notes.

## 7. Build tool and panels

- [ ] 7.1 Extend the lift type choice with Cable car 80/100/150, their capacity "at 2 km", and locked types with "Requires research: <name>" (`specs/tow-lift-build-tool`). If `game-play-gondola-lift` has landed, merge both type lists. Verify with edit-mode UI tests: five (or more) cards in order, a locked cable car does nothing when chosen, Cable car 100 starts the cable car tool.
- [ ] 7.2 Add `CableCarBuildTool` steps 1 and 2 with the live line preview (towers, ropes, cleared trees and rocks, length, rise, steepest gradient, towers, longest span, trip time, capacity, "Summit station", reasons and marks) and the price, Confirm, Back and Cancel (design §7). Verify with edit-mode and play-mode tests for every scenario in `specs/cable-car-build-tool` steps 1–2, Confirm, price and previews.
- [ ] 7.3 Add the Towers step (Add, Remove, Reset, Done, drag along the line, tower count, 44 × 44 hit targets at any zoom) and keyboard submit/cancel. Verify with tests: add puts a tower mid-longest-span, remove joins spans, reset restores the suggestion, touch-only build with an extra tower, Escape leaves the Towers step, then Back, then Cancel.
- [ ] 7.4 Add the cable car facts (type, cabin size, line speed, trip and ride time, towers, "Summit station") to the lift details panel and "Summit view" to the food-and-drink panel. Verify with edit-mode UI tests for the panel scenarios in `specs/cable-car-operation` and `specs/summit-stations`.

## 8. Integration check

- [ ] 8.1 In a play-mode scenario on the base map, with enough money: build a Cable car 100 from the valley to the summit band, a slope from its top exit back down, and a Panorama restaurant next to the top station; open the resort and run a game day. Verify: the line is valid with 0–3 towers; visitors queue, board in cabin loads, ride up and ski the slope; the summit query reports the lift and the first-summit-lift event fires once; the restaurant shows "Summit view"; saving and loading mid-trip resumes the cabins and riders.

## Workflow follow-up

- Archive the change after review, then close issue #39 and move it to Done on the board.
