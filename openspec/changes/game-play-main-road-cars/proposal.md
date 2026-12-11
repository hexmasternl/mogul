# Proposal

> GitHub issue: [#120 [Game] - Main valley road with two entrances, visitor cars and parking warnings](https://github.com/hexmasternl/mogul/issues/120)

## Why

The valley road of `game-play-parking-roads-shuttle` is a 260 m stub at the south map edge (x = 2048 m, z 0 to 260 m). Only its top 110 m lies inside the start area, and it is drawn in packed-snow colour, so on a snowy map players can't find it. The road tool needs its first tap on an existing road, so road building always fails with "Start on a road", and without roads there are no connected parking lots and no day visitors. Cars also come and go at one point, all look the same, and when parking runs out the visitors silently never come, so the player can't tell that parking is what holds the resort back.

## What Changes

- **Main road:** the valley road stub is replaced by a long, fixed, free, two-way main road. It enters at the west map edge, runs towards the mountain, turns right along the foot of the mountain across the start area, and turns right again back to the south map edge. At least 1 km of it lies inside the start area on the valley floor. **BREAKING** for the `roads` valley road requirement: it now has two map-edge ends.
- **Visible roads:** roads are drawn as a cleared, dark surface with snow banks and edge posts, in Day and Night and after snowfall, instead of the packed-snow look.
- **Easier road start:** while the road tool is active, the roads it can start from are highlighted. The hint "Tap a road to start" has a **Show road** button that moves the camera to the nearest main road point.
- **Two-way arrivals:** every day visitor car enters at either end of the main road, chosen at random. When it enters, it picks the connected lot with room that is nearest by road and reserves a bay there. At the end of the day it leaves through a randomly chosen end.
- **Drive-through:** when no lot is connected or every connected lot is full, the car drives on to the other end and leaves. Its visitors are lost and counted as turned away for the day. Day visitor demand is no longer capped by parking capacity in advance. **BREAKING** for the `visitor-arrivals` lot assignment.
- **Car types and colours:** at least two small car types (up to 4 visitors) and one large type (up to 8), each with a random colour from a fixed car palette. Day visitor groups can now have 1 to 8 members.
- **Parking warnings:** a *No parking lot* warning when a car drives on because no lot is connected, and a *Parking full* warning when every connected lot is full. Each is raised at most once per game day and has Show me.
- **Saving:** car model, colour, entry end, drive-through cars and the turned-away count are saved (save version bump). Older saves get the main road. When player roads or lots were joined to the old stub, the stub stays as a fixed connector to the main road.

Out of scope: traffic simulation (queues, junctions, collisions), parking fees, a reputation or mood penalty for turned-away visitors, stay guests arriving by car, removing or editing the main road, the Roads map overlay (#117), and more than one map. This goes beyond the MVP (game plan §15), which has no roads or cars, but builds directly on the archived `game-play-parking-roads-shuttle` change.

## Assumptions & open questions

Carried over from the issue:

- "Left edge of the level" means the west map edge as seen from the default camera, which looks north. "Back to the level edge" means the south map edge, east of the start area. The exact points are chosen at apply time from the committed base map: valley floor or gentle ground of 5° or less, turn radius at least 60 m.
- The main road may run outside the play area. Player roads still start on a road point inside the play area.
- Slopes and lifts may cross the main road, as nothing forbids it today. `game-play-walkways-bridges-tunnels` will add ski bridges there.
- Older saves: when player roads or lots were joined to the old stub, the stub stays as a fixed connector, extended straight to the nearest point of the main road, so nothing gets disconnected.
- Day visitor demand is no longer capped by parking capacity in advance. Groups beyond the free room come by car and drive through. Total arrivals stay capped by the connected lots, as before.
- Group sizes for day visitors grow from 1–4 to 1–8. A small share of groups have 5 to 8 members, with tunable weights. Groups of 5 to 8 need a large car.
- Turned-away visitors are only counted and reported in the warning for now. **Open:** should they lower reputation or ratings once a mood model covers access?
- **Open:** should the road colour be one design token shared with the Roads overlay (#117)?
- **Open:** should cars prefer the nearest lot by road, or spread across lots? This change assumes the nearest lot with room.

## Capabilities

### New Capabilities

- `visitor-cars`: the cars of day visitor groups: car types and sizes, random colours, entering and leaving at either end of the main road, choosing and reserving a lot, driving through when there is no room, and saving.

### Modified Capabilities

- `roads`: the valley road becomes the two-ended main road, roads get a visible look, and the road tool highlights where a road can start and offers Show road.
- `visitor-arrivals`: day visitors are no longer assigned a lot when generated. Their car picks a lot on entering, groups have 1 to 8 members, and visitors without room are turned away.
- `parking-lots`: the *No parking lot* and *Parking full* warnings.

## Impact

- Simulation: `Simulation/Infrastructure/InfrastructureTuning.cs` (main road points, car palette and types), `RoadNetwork` (two map-edge nodes, route from either end), `Cars.cs` (entry and exit end, model, colour, lot choice on entering, drive-through), `VisitorSystem.Generator` (no up-front lot assignment, group sizes 1 to 8), `VisitorTuning` (group size weights), notifications through the visitor feed, save snapshot and format version, migration of the old stub.
- Tools: `Tools/Services/InfrastructureBuildMode.cs` (road highlight, hint, Show road).
- Presentation: `Presentation/Infrastructure/InfrastructurePresenter.cs` (road look, car models and colours).
- Docs: `docs/visitors.md` §6.
- Related: #50 / `game-play-parking-roads-shuttle` (archived 2026-12-11), #117 Roads map overlay (shares the goal of visible roads), `game-play-walkways-bridges-tunnels` (ski bridges over roads), `game-play-lift-pass-types-periods` (season-pass holders also come by car).
