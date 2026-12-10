# Design

## Context

Each lift line solver checks its station footprints on its own: `TowLineSolver.CheckStationGround` (12°, 1.5 m relief around a best-fit plane), `CableCarLineSolver` (base 10° / 2 m, top plinth 45° / 25 m) and `GondolaLineChecker` (16° / 1.5 m). The manual Flatten surface tool (`TerrainFlatten`, `FlattenCheck`, `FlattenOperation`) levels an axis-aligned square to the mean height, builds a blend band (half the side, min 6 m, wider with depth, band steepness max 30°) and refuses more than 8 m of cut or fill. Terrain edits are saved as height differences.

## Goals / Non-Goals

**Goals:** level a failing station automatically within the flatten tool's limits; show and price it before Confirm; apply it atomically with the lift; keep every line check's limits unchanged.

**Non-Goals:** levelling towers or poles; automatic levelling for buildings; grading pistes; restoring ground on demolition; changing the manual Flatten surface tool.

## Decisions

### Oriented levelling plan on top of TerrainFlatten

Stations are oriented rectangles, the flatten tool works on north-aligned squares. Add a `StationLevelling` planner that takes an `OrientedRect` (footprint extended by the apron) and produces a plan with the same shape as `FlattenPlan` (region, new heights, cut, fill, deepest change, reshaped area, trees and rocks affected). Distance to the area becomes the distance to the oriented rectangle; the band rule (half the shorter side, min 6 m, wider with depth, max 30° in the band) and the 8 m limit come from `FlattenLimits.Default`. Refactor `TerrainFlatten` so the square case and the oriented case share the height and band code, rather than duplicating it.

*Alternative considered:* the smallest axis-aligned square covering the rotated footprint. Rejected: much more earth moved for diagonal stations, and a visibly misaligned mask.

### When to level

A station is levelled only when its existing ground check fails. The flat height is the mean of the untouched ground in footprint plus apron. If the plan's deepest change exceeds 8 m the station fails with the new `...TooSteepToLevel` issue kind and "Ground too steep to level for the base station." (top / mid). The cable car top station is excluded: its plinth check stays as is.

### Apron

8 m deep, as wide as the footprint: on the side away from the line for a base station (where the queue forms) and beyond a top station (where riders ski away). A gondola mid-station gets an apron on both long sides of its hall (across the line), where riders board and leave. Obstacle checks (rocks, road, buildings, other lifts) cover footprint and apron; trees in footprint, apron and band are cleared.

### Line checks on the levelled ground

The solvers read heights through their terrain interface (`ITowTerrain` and the cable car / gondola equivalents). Wrap it in a view that returns the planned levelled heights inside any planned levelling region and the base terrain elsewhere. Station levellings are planned first, then the line (poles, cable heights, gradient, clearance) is solved against the wrapped terrain. Gradient limits are never relaxed.

### Conflicts

A levelling (area plus band) is invalid when it touches a built lift's footprint or corridor, a building, the road, a parking lot, a built slope outline, or leaves the revealed play area; reasons reuse the terrain editor's texts ("A lift is in the way.", "A building is in the way.", "Outside the area you can build in.") plus "A slope is in the way.". Two levellings of the same new lift can overlap on a very short line. They are planned in order (base, then mid, then top), each on the ground produced by the previous one, so an overlap re-levels the shared ground for the later station; the line checks then run on the result.

### Price

`BuildCosts` already prices a `FlattenPlan` (m³, m², trees, rocks). The levelling plan is priced the same way and returned as a separate `TerrainWork` part of the lift price; the clearing part keeps covering the corridor and footprint trees only, so nothing is counted twice (trees inside the levelling region are charged under Terrain work).

### Apply on Confirm

The lift build command takes the levelling plans; it applies them through the same path as `FlattenOperation` (height field, tiles, snow, steepness caches, terrain edit record for saving), removes the marked trees and rocks, then builds the lift. Charging happens once for the shown total.

## Risks / Trade-offs

- Levelling near a station changes the ground a later-built neighbour reads; that is the same as a manual flatten and handled by the same caches.
- Blend bands can be wide on steep ground (up to 30 m), which makes conflicts with nearby slopes likelier. Accepted; the reason text tells the player why.
- Solving the line on a wrapped terrain view per preview update adds cost; the levelling plans are only recomputed when a station moves or turns.

## Open Questions

- Should stations allow more than 8 m of cut or fill?
- Apron size per lift type?
- Allow the band over a built slope and re-derive its difficulty?
