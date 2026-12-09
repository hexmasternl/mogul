# Design

## Context

See proposal.md for the why. Today the resort is only visible through `CameraRig`. The data a piste map needs already exists and is read-only from the UI's point of view: `SlopeNetwork` (slopes with centre lines and colours, zones), the lift systems per family (stations and names), building placements per kind, `PlayArea` (revealed and locked areas), `LiftCondition` statuses, `LiftQueueStats` waits, the resort's open state and slug (`resort-opening`, `resort-identity`). Selection goes through `WorldSelectionHub.Select`, and `ICameraControls.FocusOn` eases the camera to a map point (used by Show me on notifications). Resort menu entries are added with `ResortMenu.AddEntry` in `GameSceneController`.

## Goals / Non-Goals

**Goals:** a map that is cheap to keep open (no per-frame terrain render), crisp at any zoom, and fed only from existing read-only state.

**Non-Goals:** a new world representation, saved map state, a HUD minimap, rendering 3D models on the map.

## Decisions

### 1. Raster backdrop plus vector overlay

The terrain backdrop is rendered **once** into a 4096×2304 render texture by a disabled orthographic camera placed south of the play area, pitched 40° down and facing north (up the mountain from the village), framing the bounding box of the revealed areas. It uses a replacement "map" material on the terrain: hillshade from a fixed north-west light, white snow above the snow line, `ink-muted` stipple for forest cells from `terrain-cover`, grey for rock, a flat warm tone for the valley floor, and a grey hatch for locked areas. Trees and buildings are not rendered into it.

Lifts, slopes, badges, icons and labels are drawn on top in UI Toolkit with `Painter2D` (lines, badges) and pooled `Label`/icon elements, using the same camera's world-to-viewport matrix to project points. This keeps lines and text sharp at 4× zoom and lets status and queue layers change without re-rendering the terrain.

*Alternatives:* drawing everything into one render texture each frame (blurry text, costly); a pure top-down 2D map (loses the "piste map" look and hides vertical layout); hand-painted art (does not follow the player's terrain).

### 2. Map model and dirty flags

`PisteMapModel` (Simulation, no Unity types beyond `Unity.Mathematics`) holds map items: id, kind, name, world polyline or point, colour, category. It is rebuilt from the sources when a source raises its changed event (slope built/removed/recoloured, lift built/removed/replaced, building placed/removed/moved, area revealed). The backdrop is marked dirty on terrain edits and area reveals and re-rendered next time the map is visible. Status and waits are read by a 1 Hz tick while the map is open; nothing runs while it is closed.

### 3. Status rules in one place

A `PisteMapStatus` helper answers "open or closed, and why" for a lift or slope: resort closed → closed; lift status Broken down / Closed for safety / being serviced → closed; player closure (`slope-lift-closures`, when present) → closed. Code from `game-play-avalanche-control` registers its closure query through an optional interface, so this change compiles and works without it.

### 4. Hit testing

Hit testing is done in map space on the projected polylines and icon points with a tolerance of 22 reference px (scaled by the UI scale), so a 44 px target holds at every zoom. Candidates within tolerance are collected; one candidate opens the card, several open the Which one? list sorted by distance. A press that moves more than the drag threshold used by `camera-navigation` is a pan.

### 5. Slope badges and slope names

Badge shapes per colour (circle, square, diamond, double diamond) are vector shapes, so they also work in the export. The display name is "Slope <id>" until a slope-naming change exists; the name comes from one `SlopeDisplayName` function shared with the avalanche change's slope panel if that lands first.

### 6. Export

Export re-uses the backdrop texture and draws the vector layer into a 3840×2160 `RenderTexture` via a second UI Toolkit `PanelSettings` targeting that texture (title, date and legend laid out for the image), reads it back with `AsyncGPUReadback`, encodes with `ImageConversion.EncodeToPNG` off the main thread and writes to `Application.persistentDataPath/Screenshots`. Errors are caught and reported as a warning notification.

### 7. Placement in the UI

`UI/Game/PisteMap` contains the panel (UXML/USS from design tokens): title bar with close, zoom column (+, −, Fit) on the right edge, layer toggles and Save image on the top edge, legend collapsible on the left edge, info card anchored bottom-centre. Opening the panel blocks world input the same way other full-screen panels do and sets `WorldSelectionHub.Blocked`. `M` is registered as an optional shortcut and suspended while a text field has focus.

## Risks / Trade-offs

- [Backdrop render cost on large maps] → Render only on open after a dirty flag, at most once per second while open, and at a fixed resolution; record the time in the task notes.
- [Oblique view hides lifts behind ridges] → The vector layer is always drawn on top, so nothing is hidden; only the terrain shading is occluded.
- [Many labels overlap in a big resort] → Labels are placed with a simple greedy collision pass and lower-priority labels (buildings) are dropped first; badges are always shown.
- [Avalanche change not yet applied] → Closure query is optional; player closures simply never happen until it lands.

## Migration Plan

No saved data changes. Layer choices are kept in memory only. Rollback is removing the menu entry.

## Open Questions

- Exact colours and stipple patterns of the backdrop, to be tuned against the design system during implementation.
