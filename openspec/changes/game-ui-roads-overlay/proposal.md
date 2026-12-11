# Proposal

> GitHub issue: [#117 [Game] - Roads map overlay: highlight the road network from the Overlays column](https://github.com/hexmasternl/mogul/issues/117)

## Why

Roads are now part of the game: the fixed valley road, the roads the player draws with the road tool (`roads` spec) and the service road the base map generator lays up the mountain (`terrain-cover` spec "Service road"). On a snowy map, from the default game camera, they are shown in packed-snow colour and are hard to pick out. Players need them when they place parking lots and bus stops (which must be reachable by road), valley buildings and lift base stations (station levelling fails when the service road is in the way). The map overlays (`map-overlays` spec) are the planning tool for exactly this kind of question, but there is no overlay for roads.

## What Changes

- A new **Roads** overlay in the Overlays column, after the existing buttons (Steepness, Snow depth, Guest density, Queue times, Locked areas, Amenities), with its own icon, at least 44 × 44 reference pixels.
- It is a terrain tint: every cell of the road network (valley road and player-built roads) is drawn in a strong **road** colour; the service road from the base map gets its own **service road** colour and hatch; the rest of the map is dimmed slightly so the roads stand out. The whole map is covered, not only the play area, so the player sees where the valley road enters the map.
- A legend with two bands: **Road** ("drivable, 6 m") and **Service road** ("groomers only"), each with swatch, icon and label, so nothing depends on colour alone.
- New design tokens `road` and `service-road` with Day and Night values in `design-system/tokens.json` and the generated USS.
- The overlay follows every existing overlay rule: one at a time, choosing it again turns it off, click/tap only, legend collapse and close, theme switching in the same frame, the performance budget, and never saved.
- The tint follows the road network: a road built, or a road network rebuilt (for example by `game-play-main-road-cars`), shows within one second while the overlay is on.

Out of scope: changing how roads look in the world without the overlay (that is `game-play-main-road-cars`), road labels or names, car traffic shown on the overlay, the walking paths from `terrain-cover` (they are not roads), and selecting a road from the overlay. This goes beyond the MVP scope (game plan §15 has neither roads nor a roads overlay); it builds on the archived `map-overlays` and `roads` capabilities.

## Assumptions & open questions

- The issue describes "the valley road network from the base map generator's cover passes". The base map's cover pass lays the **service road** up the mountain, while the valley road and player roads are the `RoadNetwork` of `roads`. Triage assumes the overlay shows both, in two bands, because both block placement and the player needs to tell them apart: cars and buses only use the road network. The issue asked for a single "Road" band; the second band is a triage addition. **Open:** should the service road be left out, or share the Road band?
- "Dims the rest of the terrain slightly" is a dark tint of about 25 % opacity over every non-road cell, in Day and Night. The exact opacity is tuned at apply time against the screenshots.
- The overlay uses a 2 m grid so a 6 m road is at least three cells wide; a cell counts as road when its centre lies within the road's half-width of the centre line, and the nearest cell on the centre line always counts so thin or diagonal stretches never break up.
- The overlay is always available (every game has the valley road and the service road).
- The overlay's button goes after Amenities, at the end of the column.
- **Open (shared with #120 / `game-play-main-road-cars`):** should the in-world road colour and the overlay's `road` token be the same token? This change adds `road` as an overlay token; `game-play-main-road-cars` may reuse it for the road surface.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `map-overlays`: adds the Roads overlay (button, tint of road and service road cells, dimming, legend, live update).

## Impact

- Simulation: `Simulation/Viewing/MapOverlays.cs` (`MapOverlayIds.Roads`), `Simulation/Viewing/OverlayLegends.cs` (the Roads legend), a road rasteriser that marks the cells of polylines of a given width on an `OverlayClassGrid` (next to `AreaRaster`). The service road's centre line is read from the base map cover (the same source `ITowTerrain.RoadWithin` uses).
- Presentation: `Presentation/Overlays/RoadsOverlay.cs` (a `TerrainTintOverlay`), registered in `MapOverlayPresenter`; it listens to `RoadNetwork.Changed`.
- UI: the Roads icon in the HUD icon set and its USS class; the button appears in `MapOverlayControl` through registration.
- Design system: `road` and `service-road` tokens (Day and Night) in `design-system/tokens.json` and `design-system/mogul-design.md`, plus the generated USS tokens.
- Tests: edit-mode tests for the rasteriser and the legend, play-mode tests in `Tests/PlayMode.Tests/MapOverlayTests.cs` for registration, on/off and the tinted cells of the committed base map.
- Related: #120 / `game-play-main-road-cars` (replaces the valley road with a longer main road and makes roads visible in the world; the overlay follows whatever road network exists), `game-ui-piste-map` (may show roads later with the same tokens).
