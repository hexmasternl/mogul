# Design

## Context

See proposal.md for the why. The map overlays (`map-overlays`, from `game-ui-map-overlays`) are built around `MapOverlayService` (one active overlay, registration order = button order), `IMapOverlay`, and the shared `TerrainOverlayRenderer` that draws an `OverlayClassGrid` (up to 8 classes including class 0 = no tint) over the terrain with a Day and a Night palette taken from the legend bands. `TerrainTintOverlay` is the base for the tint overlays (Steepness, Snow depth, Guest density, Locked areas); `AmenitiesOverlay` is a non-tint overlay registered after them in `MapOverlayPresenter`.

Roads come from two places:

- The **road network** (`Simulation/Infrastructure/RoadNetwork.cs`): the fixed valley road plus player roads, each a polyline 6 m wide (`RoadNetwork.Width`), with a `Changed` event raised when a road is added. `game-play-main-road-cars` (in progress, #120) replaces the valley road stub with a longer main road; this change only reads the network and works with either.
- The **service road** from the base map cover (`MapFeatures` tracks of `TrackKind.Road`, read by `ITowTerrain` through `MapCover.Road`): 5.5 m wide, fixed for the map, never changes during a game.

## Goals / Non-Goals

**Goals:** make every road clearly visible on demand, reuse the overlay machinery, stay inside the overlay budget (1 ms per frame, no per-frame allocation).

**Non-Goals:** the in-world road look, road selection, traffic display, walking paths.

## Decisions

### 1. A `TerrainTintOverlay` on a 2 m grid

`RoadsOverlay : TerrainTintOverlay` with id `MapOverlayIds.Roads = "roads"`, title "Roads", icon `hud-icon--road`. The existing tint overlays use 8 m cells, which would smear a 6 m road into a 8–16 m band. A 2 m grid over the 4096 m map is 2048 × 2048 = 4 MiB of classes, allocated once on first activation; the renderer already uploads only the dirty rectangle. *Alternative:* a mesh or line renderer along the road polylines (crisper, but it does not dim the rest of the map and needs a second drawing path next to the renderer); rejected for consistency with the other overlays. If the 4 MiB texture upload on activation turns out too slow, fall back to 3 m cells (the road stays at least two cells wide).

### 2. Classes

| Class | Meaning      | Tint                                    |
|-------|--------------|-----------------------------------------|
| 0     | (unused)     | none                                    |
| 1     | Dimmed       | `overlay-dim` token, about 25 % opacity |
| 2     | Road         | `road` token, about 85 % opacity        |
| 3     | Service road | `service-road` token, hatched           |

Every cell starts as Dimmed, so the whole map (not only the play area) is dimmed; the overlay ignores `PlayMask`. The Dimmed band is not shown in the legend (the legend lists the Road and Service road bands only); if the renderer takes the palette from the legend list, the overlay hands it a palette list with the dim entry first and a legend list without it.

### 3. Rasterising polylines

A new `RoadRaster` next to `AreaRaster` (Simulation/Viewing, no Unity types beyond `Unity.Mathematics`) marks the cells of a polyline with a given width: for each segment, walk the cells of its bounding box grown by the half-width and mark those whose centre lies within the half-width of the segment; then walk the centre line with a DDA so every cell it passes through is marked (rule from the spec, so thin diagonals never break). Service road cells are drawn first, road network cells after, so a junction shows as Road. It is pure and tested in edit mode.

### 4. Updates

- The service road is rasterised once per grid (it never changes).
- The road network is rasterised on activation and again when `RoadNetwork.Changed` fires while the overlay is on (subscribed in `OnBind`, unsubscribed in `OnUnbind`). Changes while off set a dirty flag that is honoured on activation. The rebuild writes into a scratch array and copies changed cells with `Grid.Set`, like `LockedAreasOverlay`, so only changed cells reach the upload.
- A rebuild of the whole network is cheap (a few km of road, a few thousand cells per km); no per-frame work while nothing changes, so the 1 ms budget holds.

### 5. Tokens

`road`, `service-road` and `overlay-dim` are added to `design-system/tokens.json` with Day and Night values and documented in `mogul-design.md`; the USS token file is regenerated the usual way. Proposed starting values: `road` a dark asphalt grey-blue with a warm edge in Night (contrast ≥ 3:1 against `snow` in both themes, checked by a token test), `service-road` an amber/ochre so it is told apart from Road by hue as well as by hatch, `overlay-dim` `ink` at 25 %. Final values are picked at apply time and recorded in the task notes. `game-play-main-road-cars` may reuse `road` for the in-world surface (open question in the proposal).

### 6. Button order

`MapOverlayPresenter` registers Roads after Amenities, so the button is last in the column. The column's layout rule (fits from 1280×720 to 3840×2160 at every UI scale) already applies to any number of registered overlays; the fit test is re-run with seven buttons.

## Risks / Trade-offs

- **Texture size** – 2048² single-channel texture (4 MiB) on activation. Mitigation: measure in the play-mode test; fall back to 3 m cells (design §1).
- **Main road outside the play area** – `game-play-main-road-cars` lets the main road leave the play area; the overlay tints the whole map, so it still shows.
- **Overlap with #120** – both make roads easier to see. This change is the on-demand planning view; #120 changes the permanent look. They don't share code paths except the `road` token.

## Open Questions

- Should the service road be shown at all, or share the Road band? (from triage)
- One `road` token for the overlay and the in-world road surface?
