# Design

## Context

See proposal.md for the motivation. Current state:

- `Simulation/Visitors/ResortNetwork.cs` builds the routing graph from lift bases and exits, slope zones and places (buildings, parking lots). `Walk` edges join places, lift bases and valley zones when both ends are in the valley or within `VisitorTuning.WalkRadius` (300 m), weighted by straight-line length. Walking speed is `VisitorTuning.WalkSpeed` (1.2 m/s) everywhere. A zone up the mountain never walks.
- The slope creator refuses overlaps with buildings, lift stations, towers and tow tracks, and allows a slope to overlap another slope. It warns "Dead end" when the end zone holds no lift entrance.
- Accommodation nightly value comes from `lodging-guests` / the hotel and apartment catalogues; `accommodation-pricing` compares the nightly price with it on arrival. Nothing computes location.
- The daylight cycle gives sunrise and sunset per game day (`daylight-cycle`).
- Open changes nearby: `game-play-parking-roads-shuttle` (#50) adds `Simulation/Infrastructure` with a `RoadNetwork` polyline graph, a point-by-point road tool, and switches network edge costs to seconds; its `roads` spec forbids roads crossing slopes. `game-play-visitor-inspect` (#60) adds visitor mood and thoughts. `game-play-demolish-move-structures` (#65) adds demolition. `game-play-area-unlocks` adds an `InPlayArea` check.

## Goals / Non-Goals

**Goals:**
- One walkway graph in the simulation, used by placement checks, routing, ski-in/ski-out and the presentation.
- Crossings are found by one shared geometry routine, used by the walkway tool, the slope creator and the road tool.
- Walkways plug into `ResortNetwork` as more `Walk` edges with time-based cost, so route planning stays one shortest-time search and nothing changes for resorts without walkways.

**Non-Goals:**
- Terrain edits at crossings (cuts, embankments, ramps in the heightmap).
- Pedestrian crowding or collisions on walkways.
- Road-over-road bridges, stairs, escalators.

## Decisions

### D1. Walkways are a polyline graph next to roads

`Mogul.Simulation.Infrastructure.WalkwayNetwork` holds nodes (points on the ground plane) and straight 3 m edges, like `RoadNetwork` from #50. A new walkway snaps its points onto existing edges within 5 m (splitting them) and joins any walkway or road it crosses at grade with a shared node. Connections (building, parking lot or lift entrance within 10 m; slope zone containing a point) are stored on nodes and recomputed when any of those change. If #50 has not landed, the two graphs share a small base type introduced here and #50 adopts it, or the other way round; the shapes are the same.

Alternative: one combined graph for roads and walkways. Rejected: cars must not use walkways, and walkway rules (12°, anywhere in the play area) differ from road rules (7°, valley floor).

### D2. Time-based walk cost, with walkway edges added to the network

Walk edges get a cost in seconds: `length / speed + 6 s × metres climbed` (Naismith-style), with 1.2 m/s off-path and 1.5 m/s on a walkway. The existing straight `Walk` edges keep their reachability rules; their cost moves from metres to seconds, which keeps their ordering when there is no climb and gives the same choices on the valley floor. A regression test pins route choices without walkways (the "No walkways" scenario); if a climb term changes an existing choice, the climb term only applies to walks that use a walkway.

Walkway nodes join the network as `WalkwayNode` nodes. Places, lift bases and zones within 50 m of a walkway node get off-path `Walk` edges to it (zones only where they are connected or within the radius, so a mountain zone does gain a way down when a walkway leaves it, which is intended). `ComputeEasiestWayDown` treats walkway edges as green, both ways.

If #50 has already switched edge costs to seconds, this change reuses that and only adds the climb term and walkway speeds.

### D3. Visitors walk the polyline

A walking visitor whose route uses walkway edges follows the walkway polyline (with a small sideways offset per visitor, like skiers on a piste), and goes straight over the ground for off-path legs, as today. Walking is the existing `Walking` state; only the path source changes.

### D4. One crossing routine

`CrossingFinder` intersects a preview's outline (walkway 3 m, slope strip at its width, road 6 m) with built outlines of the other kinds and returns crossings with position, angle and span (`length of the upper way over the lower outline + 4 m`). The upper way is fixed per type (Footbridge: walkway; Walkway tunnel: slope; Ski bridge: slope; Ski tunnel: road). Each tool keeps a list of crossings with the chosen type, matched to the new set by position after every preview change so a choice survives small edits. Built crossings are stored in a `CrossingRegistry` with references to both ways.

For the road tool of #50, the "slope in the way" rule is replaced by a crossing. This is a delta to the `roads` spec, which only exists once #50 is archived: when this change is applied after #50, add a MODIFIED delta for *Road placement rules* in `specs/roads/` (task 6.1). Before #50, the Road × Slope rows of the crossing table have no effect.

### D5. Crossings do not touch the terrain

The heightmap is not edited at crossings. The upper way is drawn on a model (bridge deck or ramps) that rises about 4.5 m above the lower way over the span; tunnels draw portals and hide visitors in between. The simulation keeps both ways at their ground length and colour. This avoids changing slope colours (which come from the heightmap) and keeps saves small.

Alternative: cut the lower way into the ground. Rejected for now: it changes steepness and colours, and would need terrain-edit pricing.

### D6. Ski-in/ski-out is derived

`SkiInSkiOut` computes, per accommodation entrance, the walking distance (D2 metric without time, in metres) to the nearest slope end zone edge and the nearest start zone edge or lift base entrance, using straight distance or walkway distance plus off-path legs. It is recomputed on network rebuild (the same triggers) and cached per accommodation. The nightly value calculation multiplies by `1 + SkiInSkiOutBonus` (0.15). The placement preview calls the same routine for the preview's entrance.

### D7. Mood hook

The Long walk event is raised by the walking state when the walk's elapsed game time first passes 8 minutes, once per walk. It plugs into the mood event list of #60. If #60 has not landed, task 5.3 waits for it.

### D8. Prices and running costs

New price list entries: `infrastructure.walkway` Tl 80 per metre, running Tl 0.01 per metre per game hour (snow clearing and lighting); crossings per metre of span: footbridge Tl 1,500, walkway tunnel Tl 3,000, ski bridge Tl 4,000, ski tunnel Tl 6,000, each with a running cost of Tl 0.05 per metre of span per game hour. All tunable in `DefaultPrices`.

### D9. Saving

The save format version goes up by one. Walkways (points, joins, connections) and crossings (type, position, span, way references) are saved; ski-in/ski-out is derived and not saved. Older saves load with empty registries.

## Risks / Trade-offs

- [Time-based cost changes existing routing] → Regression test on a resort without walkways; apply the climb term only to walkway routes if needed.
- [Walkways down the mountain bypass skiing] → Intended (a walk down is a valid way home), but the 12° limit and walk time keep it rare. The network health list still flags real dead ends.
- [Bridges without terrain edits can look odd on uneven ground] → Ramps are part of the model and sized to the span; spans are capped at 60 m.
- [Overlap with #50 on the network cost and road rules] → D2 and D4 name both orders of landing; task 6.1 handles the roads delta.
- [Many lamps at night cost frame time] → Lamps are instanced, and only lamps near the camera cast light; the rest use an emissive material.

## Migration Plan

Save version bump with empty walkway and crossing registries for older saves. No rollback beyond loading an older build with an older save.

## Open Questions

- Should an at-grade slope crossing have a simulation effect (falls, crowding) once collisions exist?
- Should lighting matter to visitors walking after dark (après-ski)?
- Should walkways and crossings be removable with the demolition tool of #65?
