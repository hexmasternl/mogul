# Design

## Context

See proposal.md for the motivation. What exists today (observed in `game/Assets/Mogul`):

- `Presentation/Slopes/SteepnessOverlayView` builds four translucent meshes (one per `PisteColour`) on an 8 m grid in a ±600 m square around a point, classifying each cell with `HeightField.SteepnessAt(..., SlopeLimits.SteepnessWindow)` and `SlopeProfile.Classify` (green ≤ 12°, blue ≤ 20°, red ≤ 28°, black above; `SlopeLimits.MaxSteepness` 38° is the limit for a slope). `Tools/Terrain/DrawSlopeOption` owns one instance, shows it around the drawing point and invalidates it when the ground changes.
- `Simulation/Viewing.PlayArea` holds the areas and the revealed set with `Contains`, a reveal event and the outlines (`play-area-bounds` spec: "Build tools and the locked-areas overlay use this"). #36 moves it into `GameSession` and adds the offered area and the expansion panel.
- Visitors live in `Simulation/Visitors` (`VisitorRegistry`, `VisitorSystem`), each with a position and a state; `Presentation/Visitors/VisitorRenderSource` draws them.
- The HUD is UI Toolkit (`UI/Game/GameHud.uxml`, `UI/Hud/*`). Top-left: money pill and (with `game-hud-time-controls`) speed controls; top-right: Resort, Time, Weather, Visitors pills; top centre: notification drawer; bottom centre: Build button and row; bottom right: camera controls (`CameraControls.uss`, collapsible).
- Snow: `ResortStatus` gives the Top and Valley depths for the weather pill (placeholder now, #43 weather service later); #42 adds a per-slope snow base and a natural-depth-by-height rule.
- Performance budget (`docs/engine.md` §10): 60 fps at 1080p Medium on a 2022 integrated-graphics laptop; terrain 4 ms, UI 1 ms.

## Goals / Non-Goals

**Goals:**
- One overlay service that owns which overlay is on, so the HUD control, the slope creator and later overlays (#44) never fight.
- Overlays that cost at most 1 ms per frame together with their labels, and do no per-frame allocation.
- Overlays that read existing simulation state only: no new saved state and no save-format change.

**Non-Goals:**
- Avalanche, snow surface, wind, visibility, effective-colour and per-segment crowding overlays.
- A minimap or a top-down map view.
- Changing how the simulation computes waits, snow or areas.

## Decisions

### 1. `MapOverlayService` with an `IMapOverlay` registry

A presentation-layer `MapOverlayService` (`Presentation/Overlays`) holds the registered overlays and the active one. `IMapOverlay` has `Id`, `Title`, `Icon`, `IsAvailable` (e.g. Queue times is false until #40's statistics exist), `Legend` (a list of bands: colour token, icon, label), `Activate()`, `Deactivate()` and `Refresh(float realDeltaTime)`. `SetActive(id)` deactivates the current one first, so at most one is ever on; `SetActive(null)` turns all off. The service raises `ActiveChanged`, which the HUD and the slope creator listen to.

A **temporary override** (`PushOverride(id)` / `PopOverride()`) lets the slope creator force Steepness and restore what was on before, without the HUD losing track of the player's own choice. While an override is active, the HUD shows the overridden overlay as active; tapping another overlay ends the override and leaves that overlay on when drawing ends.

*Alternative:* each feature owns its own overlay toggle (as #44 plans for avalanche). Rejected: two overlays would draw at once and the "one at a time" rule couldn't be enforced.

### 2. One terrain tint renderer, fed by a classification texture

Steepness, snow depth, guest density and locked areas are all "a colour per ground cell". They share one `TerrainOverlayRenderer`: the terrain material gets an overlay pass (shader keyword) that samples a small `R8` class texture covering the map and a palette of up to eight colours, blended at ~35 % opacity with a thin band outline, and an optional hatch pattern per class. Each overlay only writes class indices into the texture.

- **Steepness:** classes computed once per game on an 8 m grid from the height field (green, blue, red, black, too steep over 38°), and recomputed only in the rectangle of a terrain edit (slope Confirm, flatten). Ground outside the play area is not classified (class 0, no tint).
- **Snow depth:** class per cell from the natural depth at the cell's height; recomputed when the Top or Valley depth changes by 1 cm or more, at most once a second. Height bands make this cheap: depth only depends on height, so the class texture is a lookup of a precomputed height texture against five band thresholds on the GPU.
- **Guest density:** a 25 m grid (`GuestDensityGrid` in `Simulation/Visitors`, read-only) counts visitors on the ground (skiing, walking, queueing; not riding, not inside buildings) every 0.25 s real time; the overlay smooths the counts over a 3×3 kernel and maps them to five bands (0, 1–2, 3–5, 6–10, 11+ per cell). Only the changed cells are uploaded.
- **Locked areas:** classes from `PlayArea`: revealed (no tint), locked (grey with hatch), offered (grey with `ember` hatch, only with #36). Recomputed on the reveal event.

This replaces the mesh-based `SteepnessOverlayView`, which only covers a 1.2 km square and rebuilds geometry. The terrain pass costs one texture sample per pixel, inside the terrain budget.

*Alternative:* keep per-overlay meshes around the camera. Rejected: geometry rebuilds on camera moves, z-fighting on steep ground, and four copies of similar code.

### 3. World-anchored labels for slopes and lifts

Snow depth (slope labels) and Queue times (lift labels) need text at a place in the world. A pooled `OverlayLabelLayer` in `UI/Game` places UI Toolkit buttons at the projection of a world point each frame, hides them behind the camera or off-screen, and refreshes their text at most four times a second. Labels are ≥ 44×44 reference pixels, carry an icon per band and text, and tapping one calls the existing selection path (the same as tapping the lift or slope). Labels draw below the HUD and panels and never consume taps outside their bounds. Locked area names use the same layer, anchored at each area's centroid.

#40's `LiftWaitBadges` and the queue-time labels both sit over the base station: while the Queue times overlay is on, the wait badges are hidden so there is one label per lift.

### 4. Snow depth at a height

`SnowDepthAtHeight(height, valleyHeight, valleyCm, topHeight, topCm)` interpolates linearly and clamps, plus the snow-cover build-up (`SnowAccumulator.NewSnowCm`), the rule #42 defines for a slope's natural snow. If #42 lands first, its helper is reused rather than duplicated. A slope label shows the slope's snow base (natural + made) when #42 is present, otherwise the natural depth at the slope's lowest point; below 30 cm the label gets the thin-snow icon.

Bands: < 30 cm (thin, `invalid`-tinted), 30–60, 60–100, 100–150, ≥ 150 cm (a white-to-`brand` ramp).

### 5. HUD control and legend

- **Overlays button:** bottom-left, inset `space-6` from the safe area, ≥ 44×44, icon + "Overlays" label. While an overlay is on, the button shows that overlay's icon and a selected ring.
- **Column:** unfolds upwards above the button, one ≥ 44×44 button per available overlay with icon and name; the active one is marked by fill and ring (not colour alone). Buttons for unavailable overlays are not shown. Folding the column does not turn the overlay off.
- **Legend:** a panel on the left edge, above the column's space, with a `dusk` title bar (overlay name), one row per band (swatch with the band icon, label, numbers), a collapse button and a close button (turns the overlay off). Collapsed, only the title bar stays.
- Focus navigation: the button, column and legend are in the HUD's focus order after the Build button, as the build menu does.
- Colours come from tokens; overlay palettes have Day and Night variants (`piste-*` for steepness, `invalid`/`sky`/`brand` for snow, an `ember` ramp for density, `ink-muted` hatch for locked areas) and switch with the theme.

### 6. Slope creator

`DrawSlopeOption` drops its own `SteepnessOverlayView` and calls `MapOverlayService.PushOverride("steepness")` when Draw slope opens and `PopOverride()` when it ends. Its `Invalidate` after a terrain change becomes a dirty rectangle on the steepness overlay.

### 7. Not saved

The active overlay is UI state, kept for the session only. Loading a game starts with none. No save-format change.

## Risks / Trade-offs

- [The terrain shader pass changes a shared material] → it is behind a keyword and disabled while no tint overlay is on, so the normal terrain cost is unchanged. Verified with the Profiler in tasks.
- [Several open changes touch the same places (#36 PlayArea in session, #40 wait badges, #42 snow base, #44 overlay)] → this change reads them behind `IsAvailable` and small adapters; whichever lands later adapts. #44's overlay can register as an `IMapOverlay`.
- [Density grid over 500+ visitors] → counting is O(visitors) every 0.25 s on a fixed array, no allocation; well inside the simulation budget.
- [Labels for many lifts and slopes] → pooled, refreshed at most 4 Hz, hidden off-screen.
- [An 8 m class grid is coarser than the height field] → each cell uses the slope creator's 30 m steepness window, so the overlay gives the same answer the slope creator gives.

## Migration Plan

No save migration. `SteepnessOverlayView` is removed once the slope creator uses the service.

## Open Questions

- Should #44's avalanche overlay become a sixth button once both land?
- Should guest density and queue times be hidden in the off-season build phase, when they are empty?
