# Tasks

## 1. Road network (simulation)

- [x] 1.1 Add `Mogul.Simulation.Infrastructure.RoadNetwork` (nodes, 6 m edges, snapping a new road onto an existing edge, joining at crossings, shortest route, reachability from the map-edge node). Verify with EditMode tests for split, crossing join, shortest route and reachability.
- [x] 1.2 Add the fixed valley road points to tuning data (chosen from the committed base map: map edge to the valley floor's centre, 5° or flatter) and create the valley road in `GameSession` on new game and on load when missing. Verify with a test that a new game and an older save both have the valley road, and that the balance is unchanged.
- [x] 1.3 Add road placement checks (valley floor, play area, at most 7° along the length, no building, lot, stop, lift station or corridor, or slope in the way) with the reason texts from the `roads` spec. Verify with one test per reason.
- [x] 1.4 Add the road price per metre and the running cost per metre per hour (labelled snow clearing) to `DefaultPrices` and `PriceList`, add a `BuildRoadCommand` that re-checks, quotes and charges, and register roads as a running-cost source. Verify with tests for the quote, the charge, not enough money, and hourly booking.

## 2. Sized and connected parking lots (simulation)

- [x] 2.1 Give `BuiltParkingLot` a size (default 40 × 25 m), with `Spaces = floor(area × 0.06)` and `Capacity = floor(Spaces × 2.5)`. Pass the size through `CheckParkingLot`, `QuoteParkingLot` and `BuildParkingLotCommand`, and check the side limits (20 to 100 m, 5 m steps). Verify with tests that the default lot has 60 spaces and 150 visitors and that the limits clamp.
- [x] 2.2 Switch parking prices to per space (build Tl 670, run Tl 0.135 per hour, booked as snow clearing). Verify with tests that a 60-space lot costs about today's price and that a 120-space lot runs at twice the cost.
- [x] 2.3 Derive road connection for lots (entrance within 5 m of a road reachable from the map edge), recomputed on every road or lot change, and make the day visitor cap and the lot assignment use connected lots only. Verify with tests for an unconnected lot taking no visitors, connecting later, and two connected lots capping at 450.
- [x] 2.4 Add road and stop footprints to the lot placement overlap check. Verify with a test that a lot over a road is invalid.

## 3. Cars (simulation and presentation)

- [x] 3.1 Add car agents per day visitor group: spawn at the map edge so the group steps out at its arrival time (never before 06:00), drive the road route to a free bay, park, and drive out to the map edge when the whole group is back. Verify with tests that a group arrives at the lot entrance within 08:00 to 10:00, that the bay is freed after leaving, and that the car is removed at the map edge.
- [x] 3.2 Draw driving and parked cars (instanced low-poly models in the design system's palette) and draw lots at their size with bays and the entrance sign. Verify in Play mode that 12 parked groups show 12 cars and that a resized lot shows the right number of bays.
- [x] 3.3 Update `docs/visitors.md` §6 (arrival by car, connected lots, capacity) and verify that it matches the `visitor-arrivals` delta.

## 4. Shuttle bus (simulation)

- [x] 4.1 Add bus stops (12 × 4 m, beside a road within 10 m, no overlap) with price, running cost and a `BuildBusStopCommand`. Verify with tests for a valid stop, "Must stand by a road" and charging.
- [x] 4.2 Add shuttle lines (an ordered list of at least two stops joined by roads, a looped route polyline with stop offsets, 1 to 4 buses with a purchase price and a running cost, even spacing, Add bus, Remove bus and Delete line). Verify with tests for line creation, "No road between these stops", the loop route back to the first stop, and running cost doubling and halving.
- [x] 4.3 Add the bus system (8.33 m/s, 30 s dwell, 40 seats, service 07:30 to 18:30, finish at the next stop and return to the first stop after hours), driven by game-time ticks. Verify with tests for the dwell, a full bus leaving visitors waiting, and end-of-service behaviour at 1× and at the fastest game speed with identical results.
- [x] 4.4 Add `Bus` edges to `ResortNetwork` (ride time plus dwell plus half the headway) and `Walk` edges from places and lift bases to stops within 150 m, and switch edge costs to seconds. Verify with a regression test that route choices without a shuttle are unchanged, and with the `shuttle-bus` and `visitor-movement` scenarios (quicker by bus, quicker on foot, far-away apartment reachable).
- [x] 4.5 Make visitors walk to the stop, queue, board the first bus of the line with a free seat, hide while riding and appear at the target stop. Delete line drops riders at the next stop. Verify with tests for boarding and getting off, and for deleting a line with riders.
- [x] 4.6 Fill in `research.infrastructure.shuttle-bus` with `infrastructure.bus-stop` and `infrastructure.shuttle-line` if `game-research-tree` has landed (set planned to false and leave `research.infrastructure.roads` planned). Otherwise make both items available from the start. Verify with the research tree consistency test, or with a test that a new game offers both cards.

## 5. Resort value

- [x] 5.1 Add the Lift access item to the Services checklist (beds and spaces within 300 m of a lift base, or within 150 m of a stop on a line that also stops within 150 m of a lift base; left out with no beds and no spaces) and the reason text "Homes are far from the lifts". Verify with tests for the `resort-value` delta scenarios.
- [x] 5.2 Update `docs/resort-value.md` (Services checklist, reason texts, worked example) and verify that the documented formula matches the tests.

## 6. Tools and UI

- [x] 6.1 Add resize handles (44 × 44 reference pixels) to the parking lot preview in `ServiceBuildTool`, working with mouse drag and touch drag, with live spaces, price and the "Not connected to a road" note. Verify in Play mode by mouse and with the touch simulator.
  - Note: handles live in `ServiceBuildTool.Lot.cs` (UI Toolkit pointer capture covers mouse and touch); the drag keeps the opposite corner fixed and snaps to 5 m. Covered by the PlayMode test `ParkingLot_ResizeHandles_ChangeSpacesAndPrice`; the by-eye check with mouse and touch simulator was not done in this unattended run.
- [x] 6.2 Add the Road card and road tool (start on a road, add points, per-segment validity colours and reasons, length and price, Undo last point, Confirm and Cancel, optional Enter, Esc and Backspace). Verify in Play mode by mouse and by touch alone that a road can be drawn, undone, confirmed and cancelled.
  - Note: one `InfrastructureBuildMode` (Tools/Services) serves the Road, Bus stop and Shuttle line cards; `ServiceBuildTool` adds it when the scene has none. The first point snaps onto a road within 12 m. Previews are placeholder boxes in the marker material. Covered by `InfrastructureBuildModeTests` (driven through the public TapMap/Undo/Confirm methods); the by-eye check with mouse and touch alone was not done in this unattended run.
- [x] 6.3 Add the Bus stop card (placement with snap to road, Confirm and Cancel) and the Shuttle line card (stop picker with eligible stops highlighted, chosen stop list, Undo last stop, Confirm and Cancel). Verify in Play mode by mouse and by touch alone.
  - Note: in `InfrastructureBuildMode` (committed with 6.2). The stop preview snaps beside the nearest road; mouse hover moves it and a click places it, while a touch tap only moves it and Confirm places it. The line picker colours stops blue when chosen, green when they can come next and grey otherwise; one bus is bought with the line. Tested in `InfrastructureBuildModeTests`; the by-eye mouse and touch check was not done.
- [x] 6.4 Add details panel contents for the parking lot (size, spaces, cars parked, visitors today, connected), the bus stop (lines, visitors waiting) and the line (stops, buses with Add bus and Remove bus, passengers today, Delete line with confirmation). Verify in Play mode that each panel opens on tap and on click, and that every action works without hover or right-click.
  - Note: new `SelectionKind` values ParkingLot, BusStop and ShuttleLine. Lots and stops are picked on the ground under the tap, the way slopes are, and a line opens from its button in the stop panel. "Visitors today" counts the members of today's arrived day groups that call the lot home. Delete line goes through the panel's ConfirmDialog. Tested in `InfrastructureDetailsTests`; opening the panels by eye on tap and click was not checked.
- [x] 6.5 Add road, bus stop and bus models in the design system's palette, with the packed-snow road look after snowfall. Verify in Play mode at the default camera distance that roads, stops and buses are distinguishable.
  - Note: placeholder shapes drawn from code by `InfrastructurePresenter`. Roads are packed snow (0.78, 0.80, 0.84) while the valley has snow and grey tarmac otherwise. A stop is a blue platform, a shelter and a sign post. A bus is an orange 2.5 × 3 × 12 m box facing along its loop. The draw counts are covered by `InfrastructureViewTests`; whether they are distinguishable at the default camera distance was not checked by eye in this unattended run.

## 7. Saving and migration

- [x] 7.1 Bump the save format version and save player roads, lot sizes, cars (bay and state, or distance along the route), bus stops, lines, buses with positions and riders, and the passengers carried today. Verify with round-trip tests for each `Round trip` scenario in the specs.
  - Note: format 35. `InfrastructureSnapshot` holds the player roads, stops (with their road point), lines (stops, passengers today, waiting riders) and buses (place, dwell, stop index, phase, riders), plus the cars (group, lot, bay, state, distance along). `ParkingLotSnapshot.Size` holds the lot size. The V34ToV35 step is empty, as in format 34: older saves migrate on restore. Added the v35 fixture (the Refused fixtures were rewritten by WriteFixtures), the engine.md note and the completeness mapping. The save test world's lot helper now joins its lot by a road. Fixed on the way: a car that started during a step moved twice in that step.
- [x] 7.2 On loading an older save: give lots the 40 × 25 m size, lay a free road from each unconnected lot to the nearest road point when the placement rules allow it, raise one Warning notification with Show me for each lot that stays unconnected, and give visitors already parked a car in a bay. Verify with tests for the free road, the cannot-connect notification, and an older save with day visitors on the mountain.
  - Note: `MigrateInfrastructure` (in the 7.1 commit) runs when a save has no infrastructure section. Lots load at 40 × 25 m. `TryConnectLotForFree` lays a free straight road when the road rules allow it. Day visitor groups already there get `Cars.Park`. Lots that stay unconnected raise one Warning with Show me (WorldFocus = the lot) through the visitor feed at the first step after loading, so the HUD is already listening. Tested in `InfrastructureSaveTests`.

## 8. Docs and integration

- [x] 8.1 Update `docs/accomodations.md` (Getting there, Ski shuttle) and `docs/financial.md` (infrastructure prices per space, per metre, per stop and per bus). Verify that the values match `DefaultPrices`.
  - Note: values checked against `InfrastructurePrices.Default` and the `infrastructure` section of `balance.json` (150, 0.02, 670, 0.135, 15,000, 2, 120,000, 30).
- [ ] 8.2 Play a season day in a test resort with a far-away hotel, two lots and a shuttle line, by mouse and by touch alone. Verify that cars arrive and leave, buses carry guests to the lift, Lift access rises after the line is created, and saving and loading mid-day keeps everything in place.
