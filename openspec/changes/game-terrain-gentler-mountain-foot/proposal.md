# Proposal

> GitHub issue: [#121 [Game] - Gentler starting terrain: smooth out the foot of the mountain so the two steep rock areas become buildable](https://github.com/hexmasternl/mogul/issues/121)

## Why

The start area (x 1448–2648 m, z 150–1350 m) is the only ground a new game can build on, and two large patches of it are steep, rocky ground beyond what tow lifts (30°) and most slopes allow. They take a big share of an already small area, so the opening game feels cramped and the first lifts and slopes have few good places. The upper mountain is fine as it is; only the foot of the mountain in the start area is too abrupt.

## What Changes

- **Foot reshaping step:** the base-map generator gets a new step, run with the valley-and-apron levelling after erosion and the summit pass. It reshapes only a band at the foot of the mountain across the start area's width, plus a blend zone. The foot moves at most 80 m south into the valley, and the climb from the valley up to the old rock areas is spread over a longer distance. Ground above the band keeps its exact heights.
- **New settings:** `BaseMapSettings` gets foot-reshaping settings (band extent, valley shift, target grade, blend widths). With them at zero, the generator gives the old map. `GeneratorVersion` goes from 1 to 2.
- **New rule and audit check:** `base-terrain` gets a *Buildable start area* requirement: at least 85% of the start area is 30° or flatter, and no connected patch steeper than 35° inside it is larger than 2,500 m². `MapAudit` gets a matching check, and the before and after values are recorded.
- **Regenerated map:** the committed base map is regenerated with the generator and committed again. Forest, rocks, shacks, paths and the service road are placed again by the generator's own passes. All existing `base-terrain` rules (valley floor, apron, steepness mix, rock walls, easy corridor) must still pass.
- **Older saves:** saves refer to the base map by the CRC of its heights, so saves made on the old map are refused on load with the existing "it was made for a different map" message. The game is pre-release, so the new map is for new games only. **BREAKING** for saves made before this change.

Out of scope: changes to the upper mountain, the summit or the play-area outlines; the terrain editor; a second map or map selection; migrating terrain under lifts, slopes and buildings in older saves.

This reworks an existing MVP feature (the one mountain, game plan §15) so the first drag lift and nursery slope have room; it adds no new gameplay.

## Assumptions & open questions

Carried over from the issue:

- "Buildable" means 30° or flatter (the tow lift limit), measured along the fall line over 30 m as `base-terrain` does. The targets (85% of the start area at 30° or flatter; no connected patch steeper than 35° larger than 2,500 m²) are first guesses. At apply time the current map is measured first; if the targets turn out too easy or impossible without touching the upper mountain, they are adjusted in the spec delta before the map is committed. **Open:** are these the right targets?
- The foot moves at most 80 m south into the valley, only across the start area's width, blended back outside it. The valley floor keeps well over its 1.2 km² minimum and the valley road stub (z ≤ 260 m) stays on flat valley floor.
- The step runs after erosion and the summit pass, so nothing above the band changes. A test compares the map with and without the step above the band.
- Older saves are refused with the existing message, as the game is pre-release. **Open:** is that acceptable, or should the old map ship alongside for a while so older saves still load?
- Interaction with `game-play-main-road-cars` (#120), which picks a main road along the foot of the mountain from the committed map: if this change lands first, that road is picked on the new map. If #120 lands first, its route test is run against the regenerated map, and the route is picked again where it fails. Either way, the reshaped band must leave a valley-floor strip for the road across the start area.
- The area-unlock outlines are fixed coordinates and do not move. Lower slopes still starts at z 1350 m.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `base-terrain`: a new requirement that most of the start area is buildable and holds no large steep rock patches, and that the reshaping leaves the upper mountain unchanged.

## Impact

- Generator: `Simulation/Terrain/Generation/BaseMapSettings.cs` (new settings, `GeneratorVersion` 2), `LandformPasses.cs` (foot reshaping in or next to `ValleyAndApron`), `BaseMapGenerator.cs` (step order), `MapRegions.cs` (valley edge shift across the start area, if the shift is modelled there), `MapAudit.cs` (Buildable start area check).
- Assets: the committed base map (heights, splat, objects, `BaseMapDefinition`), regenerated with `Editor/Maps/BaseMapGeneratorWindow.cs` and `BaseMapWriter.cs`, and the settings asset (`BaseMapSettingsAsset`).
- Tests: base terrain EditMode audit tests, `PlayMode.Tests/BaseMapGameTests.cs`, and any test with fixed positions or heights on the start area.
- Saves: older saves no longer load (CRC check in `SaveService.Load`); no code change, documented.
- Docs: none needed beyond this change; the generator passes are documented in code and in the archived base terrain design.
- Related: `game-play-main-road-cars` (#120) main road route; `game-play-parking-roads-shuttle` (archived) valley road stub.
