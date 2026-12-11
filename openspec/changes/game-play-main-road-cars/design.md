# Design

## Context

See proposal.md for the motivation. Current state, after `game-play-parking-roads-shuttle` (archived 2026-12-11):

- `InfrastructureTuning.ValleyRoad` is three points at x = 2048 m, z 0, 130 and 260 m. `GameSession.Roads` lays it with `RoadNetwork.SetFixed` on new game, and `RestoreInfrastructure` lays it again on load. Only player roads are saved.
- `RoadNetwork` has one `MapEdgeNode` (the fixed road's first point). Reachability for lot connection and the car routes start from it. `CheckRoadStart` needs the first tap within 4 m of a road (`Width / 2 + SnapM`). The road tool snaps the first point onto a road within 12 m.
- `InfrastructurePresenter` draws roads in packed snow (0.78, 0.80, 0.84) while the valley has snow and grey tarmac otherwise. On a snowy map that is close to the snow's own colour.
- `VisitorSystem.DayVisitors` caps the day's groups by the free visitor capacity of `world.ParkingLots`, and assigns each group a lot (`HomeId`) at generation, first lot with room. `CarSystem.Step` spawns a car for every day group whose lot is known, drives it from `MapEdgePoint` to the lot and back out the same way. A car with no free bay stands at the entrance (`Bay = -1`).
- `VisitorTuning.GroupSizeWeights` = {15, 35, 20, 30} for sizes 1 to 4, shared by stay and day groups.
- The start area is x 1448–2648 m, z 150–1350 m. The service road (terrain cover) starts at x = 2650 m. The base map is 4,096 m square, with the valley in the south and the mountain to the north.
- Warnings are raised through `Visitors.RaiseFor(severity, title, message, time, location)`, as the unconnected-lot warning on load does.

## Goals / Non-Goals

**Goals:**
- One fixed main road with two map-edge ends that players can see and start roads from.
- Cars stay lightweight polyline agents with no traffic interaction. They now carry a model, a colour, and an entry and exit end.
- The choice of lot moves from generation time to the moment the car enters, so "full" is decided by real bays and drive-through is natural.

**Non-Goals:**
- Traffic: queues, junctions, overtaking, collisions.
- A reputation or mood effect for turned-away visitors.
- Changing stay guests (they still appear in their accommodation, groups of 1 to 4).

## Decisions

### D1. Main road points live in tuning, picked from the committed map

`InfrastructureTuning.MainRoad` replaces `ValleyRoad`: a polyline from the west map edge to the south map edge. It is picked once at apply time from the committed base map by an editor helper or a one-off audit. It has to meet these constraints: every segment at most 5° along its length, turns smoothed into arcs of at least 60 m radius (sampled every 10 m), at least 1 km inside the start area on valley-floor cells, at least 30 m clear of the service road's start, and no crossing of the start area's 400 m apron band where the first lift goes. An EditMode test checks every constraint against the committed map, so a later map edit that breaks the road fails a test.

*Applied (task 1.1):* the base map has a 37 m side-ridge terrace along the west edge (x 150–300 m, up to about 19°), so a straight entry cannot stay at 5°. The road enters on the terrace heading east, bends left onto a ramp that runs north down the ridge towards the mountain, and then makes the two right turns. The ramp needs about 435 m of northward run at a 5° target; its steepest 3 m stretch is 5.9°, so the tested limit is `MainRoadMaxDegrees` = 6° (below the 7° limit of player roads). The valley floor parts are flat. Turns are generated at a 72 m radius and tested at ≥ 60 m over 20 m stretches. The road runs along z = 465 m, turns south at x = 2,560 m and ends at (2560, 0); about 1.39 km lies in the start area.

*Alternative:* bake the road into the base map's cover passes. Rejected for the same reason as before (`base-terrain` keeps the valley floor empty, and changing the generator changes the committed map).

### D2. Two map-edge nodes

`RoadNetwork` gets `MapEdgeNodes` (two: the fixed road's first and last points), with `MapEdgePoint` kept as the first for callers that don't care. Reachability is computed from both (they are on one road, so the result is the same, but a later broken fixed road would not hide either half). `Route(from, to)` is unchanged. Cars ask for the route from their entry node.

### D3. Migration of the old stub

`RestoreInfrastructure` lays the main road. For a save without the new format marker, it checks whether any player road point or lot entrance lies within `SnapM + Width / 2` of the old stub's polyline. If so, it adds the stub as a second fixed road, extended by a straight segment from its top point (2048, 260) to the nearest main road point, and flags it `Fixed` so it is free and not removable. Otherwise the stub is dropped. The connector is saved by marking it in the infrastructure snapshot (`LegacyStub = true`), so it is re-laid the same way on later loads.

### D4. The car picks its lot when it enters

`DayVisitors` stops reading lot capacity. It creates groups up to the day's demand (catchment × phase × weekday × reputation) with `HomeKind = ParkingLot` and `HomeId = -1` (no lot yet), each with a car spawn time worked out from a nominal drive (the route length from the entry end to the start area centre). `CarSystem.Step` spawns the car at that time:

1. Draw the entry end (50/50), the model (by group size) and the colour from the visitor generator's seeded stream. Drawing at spawn keeps the stream order deterministic.
2. Among connected lots, order by road distance from the entry node. Take the first with a free bay (bays held by cars not `DrivingOut`) and visitor room for the day (`DayVisitorsAt(lot) + size ≤ Capacity`). Reserve the bay and set the group's `HomeId`.
3. If none: set state `DrivingThrough`, route = the main road from the entry node to the other end, remove the group from the registry, add its size to `TurnedAwayToday` and raise the right warning (D6).

When a car takes longer than planned to reach a farther lot, the group arrives a little late, as today. Season-pass holders go through the same path.

### D5. Car models and colours

`CarModel` is an enum: `Hatchback` (small, 4), `Estate` (small, 4), `Van` (large, 8). Placeholder low-poly meshes are drawn by `InfrastructurePresenter`, instanced per model and coloured per instance through a material property block. `InfrastructureTuning.CarPalette` holds eight colours taken from the design system (`tokens.json`, a new `car` palette group), and the colour index is saved. Day group sizes use a separate weight array: {15, 35, 20, 30, 4, 3, 2, 1} for 1 to 8, tunable in `balance.json`. Stay groups keep {15, 35, 20, 30}.

### D6. Warnings once per day

`ParkingWarnings` keeps `LastNoLotDay` and `LastFullDay`. When a car drives through, the reason is *no lot* if no connected lot exists, and *full* otherwise. The matching warning is raised when its last day is not today. The "No parking lot" location is the main road point inside the play area nearest the start area's centre. The "Parking full" location is the full connected lot nearest by road to the car's entry end. Both day numbers are saved.

### D7. Road look and start highlight

Roads are drawn as a dark asphalt surface (a new design token `road-surface`, Day and Night variants) with a 1 m snow bank mesh on each side and edge posts every 25 m. The look is the same with and without snow, apart from a light snow dusting on the banks. While `InfrastructureBuildMode` waits for the first road point, it draws an outline highlight (the design system's selection colour, pulsing) over every road segment inside the play area. It shows the hint row with **Show road**, which calls the camera's existing focus-move (the one Show me uses) on the main road point inside the play area nearest the current focus point.

*Alternative:* rely on the Roads overlay of #117. Rejected as the only fix: an overlay the player has to know about doesn't fix the first road. The two can share the road colour token.

*Applied (task 4.3):* the camera's start bounds (focus z 800–1350 m) kept the main road out of reach, so Show road could not show it. The south edge moved to z 420 m, the smallest change that brings the road along z 465 m into view; recorded as a delta to the camera-navigation spec.

## Risks / Trade-offs

- [Slopes drawn from the mountain to the village may cross the main road] → Nothing forbids it today. `game-play-walkways-bridges-tunnels` adds ski bridges and tunnels for slope–road crossings. The route keeps clear of the apron band (D1) so the first lift and nursery slope never need to cross it.
- [Uncapped demand adds drive-through cars] → At most the day's demand (catchment 300 visitors, about 100 cars). Cars stay cheap, instanced agents.
- [Day groups of 5 to 8 change lesson groups, lockers and inspection lists] → Lesson groups already hold 8. The visitor inspection list and lockers are checked by tests for an 8-member group.
- [Moving lot choice to car spawn changes existing tests that expect `HomeId` at generation] → Tests that need a lot at once use the development spawn command, which keeps assigning a lot directly.
- [The main road may cross objects in older saves] → As with the old valley road: it is laid regardless, objects stay, and the overlap is ignored for fixed roads only.

## Migration Plan

- Save format version +1. New fields: car model, colour index, entry and exit end, `DrivingThrough` state, turned-away count today, the two warning days, and the legacy stub marker.
- Older saves: the main road is laid, and the old stub is kept as a connector when something was joined to it (D3). Cars get a model that fits their group and a random palette colour. Cars that were driving in count as having entered at the west end.
- Rollback: older builds refuse the newer save version, as with earlier bumps.

## Open Questions

- Should turned-away visitors lower reputation or ratings once a mood model covers access?
- Should the road colour token be shared with the Roads overlay (#117)?
- Should cars spread across lots instead of always taking the nearest one with room?
