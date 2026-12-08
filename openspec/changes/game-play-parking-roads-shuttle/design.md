# Design

## Context

See proposal.md for the motivation. Current state:

- `Simulation/Visitors/ParkingLots.cs` defines `ParkingLotDesign` as a fixed 40 × 25 m, 60-car `ServiceBuildingDesign`, placed through `ServiceBuildingPlacement` with its own 5° limit. `ParkingLotRegistry` is a running-cost source at one flat hourly price, and `BuildParkingLotCommand` charges one flat build price (`DefaultPrices.ParkingLotTaler` = 40,000, `ParkingLotRunningPerHourTaler` = 8).
- `BuiltParkingLot.Entrance` is the middle of the front edge, and day visitors spawn there on foot (`VisitorSystem.Generator`, `VisitorSystem.Agents`).
- `ResortNetwork` builds the routing graph from lift bases and exits, slope zones and places (buildings, parking lots). `Walk` edges join places to lift bases and zones in the valley, or within `VisitorTuning.WalkRadius` (300 m) outside it. Walking speed is `VisitorTuning.WalkSpeed` (1.2 m/s).
- The resort value's Services factor is a checklist mean (`docs/resort-value.md` §3). Visitors have no individual mood yet.
- The only road is the generated service road up the mountain (`terrain-cover`). The base map's valley floor holds no roads. There is no demolition tool for any object.
- Open changes nearby: `game-research-tree` holds planned nodes `research.infrastructure.shuttle-bus` and `research.infrastructure.roads` for this issue. `game-play-area-unlocks` adds an `InPlayArea` test to placement checks. `game-visitor-park-evaluation` reworks which Services checklist items count.

## Goals / Non-Goals

**Goals:**
- One road graph in the simulation, used by placement checks, cars, buses and connection checks.
- Cars and buses are lightweight agents that follow polylines. They do not interact with each other.
- The shuttle bus plugs into the existing `ResortNetwork` as a new edge kind, so route planning stays one shortest-time search.

**Non-Goals:**
- Traffic simulation: no lanes, junction priority, congestion or collisions between vehicles.
- Roads off the valley floor, bridges and tunnels.
- Changing how stay guests arrive (they still appear in their accommodation).

## Decisions

### D1. Roads are a polyline graph in `Simulation/Infrastructure`

A new `Mogul.Simulation.Infrastructure` namespace holds `RoadNetwork`: nodes (points in metres on the ground plane) and edges (straight segments, 6 m wide). Adding a road snaps its first point onto an existing edge (splitting it) and joins it to any edge it crosses at a new node. The valley road is edge chain 0, flagged `Fixed`. Shortest routes use A* on segment length.

*Alternative:* a grid of road cells. Rejected because cars and buses need smooth polylines and the grid would fight free rotation of lots and stops.

### D2. The valley road is placed by the game, not by the base map

The `base-terrain` spec says the generated valley floor holds no roads, and the base map is committed. Changing the generator would change every committed map. Instead, a fixed list of points (chosen once from the committed map: from the map edge where the valley opens, on ground of 5° or flatter, to the valley floor's centre) lives in tuning data. `GameSession` creates the valley road on new game and on load when it is missing.

### D3. Parking lot size is a `float2` on the lot

`BuiltParkingLot` gets `SizeM` (default 40 × 25). `Spaces = floor(SizeM.x × SizeM.y × 0.06)` and `Capacity = floor(Spaces × 2.5)`. Placement keeps using `ServiceBuildingPlacement` with a per-call footprint instead of the fixed `ParkingLotDesign.FootprintM`. The resize handles live in `ServiceBuildTool` for the parking lot only. Each handle drag moves the opposite corner's anchor, then snaps both sides to 5 m within [20, 100]. `PriceList` gets per-space entries: build Tl 670 and run Tl 0.135 per hour, which keeps a 60-space lot at about today's Tl 40,000 and Tl 8/h. Running costs are booked under a *Snow clearing* label.

### D4. Connection is derived, not stored

`IsConnected(lot)` is true when the lot's entrance is within 5 m of a road edge that is reachable from the valley road's map-edge node. It is recomputed whenever a road or lot is added, and cached in a `HashSet<int>` on the registry. Only connected lots feed `TotalCapacity` for the day visitor cap and the lot assignment.

### D5. Cars are visual agents attached to a visitor group

A `Car` has a route (polyline from the map edge to its bay), a speed (50 km/h on roads, 10 km/h inside the lot) and a state: driving in, parked, driving out. The generator still decides the group's arrival time between 08:00 and 10:00. The car spawns at the map edge `routeLength ÷ speed` earlier, so the group steps out at its arrival time. A car spawns no earlier than 06:00; groups whose drive would need that arrive slightly late. Bays are assigned in fill order from the entrance. Cars are saved with the group (bay index and state). A car in transit is saved as its distance along the route.

### D6. The shuttle adds `Bus` edges to `ResortNetwork`

For each line, every ordered pair of stops (i, j) gets a `Bus` edge. Its cost is the ride time along the loop from i to j, plus 30 s per intermediate stop, plus half the headway (loop time ÷ buses) as the expected wait. Places and lift bases within 150 m of a stop get `Walk` edges to it, even outside the valley and beyond `WalkRadius`. This is what lets a bus reach far-away homes (`shuttle-bus` spec). Route choice already minimises time, so visitors take the bus only when it is quicker. Edge costs therefore switch from distance to seconds: walk length ÷ `WalkSpeed`. The existing lift choice by walking distance is unchanged in order, because time is distance ÷ a constant.

At run time, a visitor whose next edge is `Bus` walks to the stop, joins the stop's queue for that line, boards the first bus of that line with a free seat, is hidden, and is released at the target stop.

### D7. Buses run on a fixed loop schedule

Each line's loop is precomputed as a polyline with stop offsets. Buses are spaced evenly when the line is created, and again whenever a bus is added or removed. Each bus advances at 30 km/h (8.33 m/s) and dwells 30 s at each stop. At 18:30, buses finish to their next stop and then go back to the first stop, without passengers. At 07:30 they start again from the even spacing. Service runs on game-time ticks, so it is deterministic at every game speed.

### D8. Lift access item in Services

`LiftAccess = 100 × (beds near + spaces near) ÷ (beds + spaces)`. *Near* means within 300 m straight-line distance of a lift base station (the same approximation `WalkRadius` uses), or within 150 m of a stop on a line that also has a stop within 150 m of a lift base station. The item is added to the Services checklist mean and is left out when beds + spaces = 0. A new reason text, "Homes are far from the lifts", is used when Lift access is the lowest checklist item. If `game-visitor-park-evaluation` lands first, its research-aware rules apply as usual: Lift access is always attainable, because a nearby lift is.

### D9. Research hook

Bus stop and Shuttle line become catalogue items `infrastructure.bus-stop` and `infrastructure.shuttle-line`. If `game-research-tree` has landed when this is applied, its `research.infrastructure.shuttle-bus` node is filled in with those two items and is no longer planned. Road and Parking lot stay in the start set, and `research.infrastructure.roads` stays planned (its future meaning is roads beyond the valley floor). If the tree has not landed, the items are available from the start.

### D10. UI flows reuse the existing patterns

- Road tool: the same pointer path as slope drawing (click or tap to add points, the preview and validity colours of `slope-creator`), with a bottom panel showing length, price, Undo last point, Confirm and Cancel.
- Bus stop: the service-building placement flow with a snap-to-road step.
- Shuttle line: a stop picker that highlights eligible stops and lists the chosen ones in a side panel.
- Details panels: new content classes for parking lot, bus stop and line, following `object-details-panel`.

All buttons are at least 44 × 44 reference pixels, nothing uses hover, and keyboard shortcuts (Enter to confirm, Esc to cancel, Backspace to undo) are optional.

## Risks / Trade-offs

- [Switching network edge costs from metres to seconds could change routes] → Walk-only routes keep their order, because all walk edges share one speed. Ski and ride edges already have speeds. A regression test compares route choices before and after on the existing test resorts with no shuttle.
- [The valley road's fixed points may collide with objects in existing saves] → On load, the valley road is laid regardless. Objects stay where they are, and road placement ignores the overlap for the fixed road only. A save with a building on the valley road is unlikely, because the road enters at the valley edge.
- [Per-space prices change the cost of very large lots a lot] → The values are tunable in the price list. The open question about Tl 3,000 per space stays in the proposal.
- [Cars and buses add many moving objects] → Cars are instanced, low-poly and parked cars are static. Buses are few (at most 4 per line).
- [Overlap with `game-visitor-park-evaluation` in the Services checklist] → Lift access is a separate item, and the merge order only affects which reason text is chosen.

## Migration Plan

- Save format version +1. New sections: roads (player roads only, since the valley road is recreated), lot sizes, cars, bus stops, lines, buses and riders, and daily passenger counts.
- On loading an older save, lots get size 40 × 25 m. Then each lot that is not connected gets a free straight road from its entrance to the nearest road point, if that road passes the placement rules. Otherwise one Warning notification names the lot, with Show me. Day visitors already in the resort are given a parked car in their lot's bays.
- Rollback: older builds refuse the newer save version, as with earlier save bumps; there is no downgrade path.

## Open Questions

- Should parking fees (per car per day) come with this change or later? This would add a price row only, so it can follow later without changing these specs.
- Should a full lot turn late visitors away with a satisfaction loss once a visitor mood model exists?
- Should roads, stops and lots become removable once a demolition tool exists?
- Final balance of the per-space prices (Tl 670 here, against Tl 3,000 in `docs/accomodations.md`).
