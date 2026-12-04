# Design

## Context

- The build menu's Slopes entry already starts `TerrainEditorTool` (`Mogul.Tools.Terrain`), registered under `BuildCategory.Slopes`. The tool owns states, step bar and input and delegates the mask, preview and figures to an `ITerrainEditOption`; `FlattenSurfaceOption` is the only one. The `terrain-editor` spec still calls the entry "Terrain"; this change aligns it with the build menu's "Slopes".
- `GameSession` holds the `HeightField`, the tree and rock cover (`TreeGridIndex`, removed-tree set), `LiftRegistry` (tow, chair, detachable lifts with oriented station rectangles), building registries and the flatten pipeline (`PlanFlatten` → `CheckFlatten` → `CoverToClear` → `Flatten`). Terrain changes already propagate to tiles, camera, snow and other tools after a flatten.
- The open `game-play-economy` change adds `CostCalculator` quotes, the `Ledger` (`CanAfford`, `Charge`) and the shared affordability rule; this change adds a slope quote to it.
- `com.unity.splines` is already in the project.
- Rules for slopes are in `docs/slopes.md` §1, §3–5; network ideas in `docs/simulator.md` §4.

## Goals / Non-Goals

**Goals:**
- A pure, testable slope model and planner in `Mogul.Simulation` (no Unity scene types), so #24 can route over it.
- The preview and the built slope agree exactly on outline, cleared cover, smoothing and price.
- Draw slope reuses the terrain editor's shell (options bar, step bar, wheel capture, Close).

**Non-Goals:**
- Visitors on slopes, grooming, snow base, slope names and details panel, editing or demolishing slopes, mid-slope junctions, regrading, per-point width, crossings.

## Decisions

### 1. Draw slope is a second terrain editor option with its own steps

`ITerrainEditOption` is built around a single pinned mask. Rather than bend that interface, it gains an optional richer contract: `IStepwiseTerrainOption` (steps, Back, Undo, pointer-down/drag/up hooks, step bar content). `TerrainEditorTool` checks for it and forwards input; Flatten surface keeps working unchanged.
*Alternative:* a separate `SlopeCreatorTool` under its own build category. Rejected: the build menu spec fixes the categories, and the issue and `docs/slopes.md` place slope drawing and shaping in one tool.

### 2. Model: zones, path, segments

- `SlopeZone { Id, Centre (float2), Diameter, Lifts connected }`, `Slope { Id, StartZoneId, EndZoneId, ControlPoints (float2[]), Width, Segments, Colour }`.
- The centre line is a centripetal Catmull-Rom spline through start centre, bend points and end centre, evaluated in map space and draped on the height field. Catmull-Rom passes through the control points, which is what "drag the line here" means. The Splines package is used only in Presentation for drawing; the simulation evaluates its own curve so it stays free of Unity object types.
- Sampling every 1 m along the curve gives heights; segments are 10 m; each segment's steepness is the fall along the line over a 30 m window centred on it (docs/slopes.md §3). Uphill = any 30 m window rising more than 0.5 m (tolerance against height noise).
*Alternative:* polyline with straight pieces. Rejected: the issue asks for curves.

### 3. Validity and occupancy

The outline is a polygon from offsetting the sampled line by ±width/2. Checks run against: building footprints (`BuildingFootprints()`), lift station and tower rectangles (`LiftRegistry.Occupied`), tow lift track corridors, the play-area bounds, and the 38° limit. Chair lift cables are not obstacles. Built slope outlines are added to the occupancy used by the placement checks of other build tools (slope-network "Slopes block other buildings").

### 4. Lift connection

A lift's top-station exit and base-station entrance are points derived from the station rectangle and line direction (the exit is the downhill-facing side of the top station, the entrance the queue side of the base station). A zone connects when the point lies inside its circle. Connections are recomputed whenever a lift or slope is built and after loading, never stored as the source of truth (only zone geometry is saved).

### 5. Smoothing

Inside the outline, a target surface is computed by a separable Gaussian blur (radius ≈ 6 m) of the height field. Points where |height − target| > 0.5 m move toward the target, clamped to 2 m; a blend band of 6 m outside the outline eases the change to zero (same blending as Flatten). The change is applied to a copy first; the colour is recomputed on the smoothed copy and must not change (if it would, the smoothing is reduced for the affected segments). Charged area = m² of points that moved; earth moved = Σ|Δh| × cell area.
*Alternative:* flatten across the width. Rejected: changes difficulty and costs far more than "slightly".

### 6. Price

`CostCalculator.QuoteSlope(plan)` = length × price per metre of slope (new price list entry, Tl 30/m covering preparation and markers; tunable) + trees × per-tree + rocks × per-rock + reshaped m² × per-m² + earth moved m³ × per-m³ (existing economy entries). Cover counts come from the same `CoverToClear`-style query the build uses, so price and removal match. Confirm goes through the session's build call, which re-checks affordability and charges in the same call.

### 7. Presentation

- Preview strip: a ground-draped mesh generated from the sampled outline (white base, translucent blue overlay material), edge ribbons coloured per segment, a line renderer for the blue centre line, bend point handles as screen-sized discs (44 px at mobile scale), zone rings with a link icon when connected, and a marker at the steepest stretch.
- Built slopes: the same strip mesh with the prepared-snow material, offset slightly above the ground to avoid z-fighting, rebuilt when the ground changes.
- Floating amount: a world-anchored UI Toolkit label positioned each frame from the slope midpoint, animated up 40 px with opacity to 0 over 2 s, `picking-mode: ignore`, colour from the design system's danger token.

### 8. Input

Pointer-down on a bend point or within 2 % of screen height of the centre line starts a line drag and suppresses the camera pan for that gesture; otherwise the gesture goes to the camera. Tapping a handle without moving selects it. Wheel capture follows the terrain editor rule, active in steps 1 and 2.

### 9. Saving

`SaveSnapshot` gains `Slopes` (zones and slopes with control points and width). Segments, colour and connections are derived on load. The save version goes up by one; older saves migrate with empty lists. The ground and cleared cover are already saved by the existing height and removed-cover data.

### 10. Other open changes

- `game-play-economy` must be applied first (quotes, ledger). If it is still open when this change is applied, apply it before this one.
- `game-play-structure-details` / `game-play-lift-maintenance` add world selection; selecting a built slope is not part of this change.
- #24 (visitor spawning) consumes the network query from slope-network.

## Risks / Trade-offs

- [Preview cost per drag frame (sampling, cover queries, smoothing)] → Sample and check on drag at reduced resolution (every 5 m), full sampling and smoothing estimate after the pointer is released; profile against the 1 ms tool budget in `docs/engine.md`.
- [Height noise flags short uphill bits] → 30 m window and 0.5 m tolerance; tests on the base map's corridor.
- [Smoothing changes the colour] → colour checked on the smoothed copy; smoothing reduced where needed.
- [Blue mask confused with blue difficulty] → difficulty always shown with name and icon; open question for the team.
- [Thin strip mesh fights with the terrain] → small depth offset; rebuilt after ground edits.

## Migration Plan

Save version +1; migration adds empty slope and zone lists. Rollback: older builds cannot read the new version (as with every save bump).

## Open Questions

1. Should the planning colour differ from the blue difficulty colour (for example the design system's accent)?
2. Should the floating spent amount become a rule for every build tool?
3. Is Tl 30 per metre of slope the right preparation price? Tuning only.
