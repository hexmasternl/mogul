# Design

## Context

See proposal.md for the motivation. The code assumes one map in several places:

- `Mogul.Simulation.Terrain.MapAltitude` holds `ValleyFloor` (1,200), `Treeline` (2,200), `SummitBand` (2,600), `Summit` (2,800), `MapSize` (4,096), `StoredMin` / `StoredMax` (1,150 / 2,850) and `ToWorldY` as constants. About 60 files use them (`ToWorldY` 47 times, `ValleyFloor` 33 times).
- `BaseMapLoader` has one serialized `BaseMapDefinition` (`Content/Maps/Base/BaseMap.asset`). `SaveService.MapReference()` already returns the loaded map's id and a CRC32 of its height bytes, and the save header already stores `MapId`.
- Weather: `WeatherPhysics.VillageAltitude` (1,200 m) is the climate table's reference, and temperature and precipitation are computed from absolute altitude. `WeatherHeights.BaseMap` fixes Valley / Mid / Top at 1,200 / 1,800 / 2,400 / 2,800 m.
- The generator (`BaseMapGenerator`, `BaseMapSettings`, `LandformPasses`, `CoverPasses`) and `MapAudit` read the `MapAltitude` constants.
- Play areas come from one `PlayAreaSettingsAsset`; the start camera view comes from the camera settings asset.
- Main menu **New game** calls `_app.Navigator.LoadGame()` with `SaveHub.PendingLoad = null`.

## Goals / Non-Goals

**Goals:**
- Any catalogue map can be played with no code path that assumes the base map's numbers.
- The base map plays exactly as before (same heights, checksum, weather for a seed), so existing saves and tests keep working.
- Adding a fourth map later is content work: a settings asset, a generator run, a catalogue entry.

**Non-Goals:**
- Different map sizes or tile counts.
- Runtime generation, random seeds, user-made maps.
- Scenario, difficulty or sandbox options on the New game screen (#81).

## Decisions

### 1. A `MapProfile` value replaces the altitude constants

`MapProfile` (plain C# in `Mogul.Simulation.Terrain`) holds valley floor, treeline, summit band, summit, stored min/max, weather heights and the climate preset. `MapProfile.Base` returns today's numbers. `GameSession` owns the profile of the map it was created for, and every simulation system takes it from the session (or as a constructor argument for pure helpers such as the generator and audit).

`MapAltitude` keeps only true constants (`MapSize`, `SteepnessBaseline`). `ToWorldY` becomes `profile.ToWorldY`, so the valley floor stays at world Y = 0 on every map; this keeps the camera rig, the backdrop and the snow shader's world-space assumptions as they are.

*Alternative:* a mutable static `MapAltitude.Current` set at load. Fewer edits, but it hides a global that tests and the editor generator would have to reset, and it breaks the simulation's "no hidden state" rule (engine.md §6). Rejected; the refactor is mechanical and can be done in one task with the compiler finding every use.

### 2. Stored height range per map

The height field is stored as 16-bit values over `StoredMin`..`StoredMax`. Each profile sets its own range (valley − 50 m to summit + 50 m), so precision stays about the same (about 2.6 cm for a 1,700 m range, about 2.9 cm for the glacier range's ~1,900 m). Save terrain deltas are in whole centimetres against the map's own base heights, so the save format does not change.

### 3. Map catalogue as an asset; each map as today's folder layout

`MapCatalogue` (ScriptableObject, `Content/Maps/MapCatalogue.asset`) lists `MapEntry` items: id, name, description, preview `Texture2D`, difficulty hint, climate preset, the `BaseMapDefinition`, the `BaseMapSettings` (seed and generator settings, which carry the profile), the `PlayAreaSettingsAsset` and the start view. Every map lives in `Content/Maps/<Id>/` with the same files as `Content/Maps/Base/`. The base map's folder and id stay `Base` / `base`.

The editor menu **Mogul ▸ Generate base terrain** becomes **Mogul ▸ Generate map…** with a map picker (or one item per catalogue entry), and writes into that map's folder. A preview image is rendered by the existing thumbnail tooling from the map's start view, so it stays in step with the terrain.

*Alternative:* Addressables per map. Not needed yet: three maps are loaded one at a time from scene references, and the build size is dominated by LFS data either way. Revisit when the catalogue grows.

### 4. Generator and audit parametrised by profile

Landform and cover passes take altitudes from the profile (tree line, rock walls mostly above the treeline, valley flat at the valley floor). The two new maps get their character from settings: the low range has lower relief, wider forest and fewer rock walls; the glacier range has higher relief, more steep ground and a bare upper zone. `MapAudit` checks the spec's playability rules against the profile. The base map's steepness-mix percentages are only required for `base`; new maps report their mix but are not held to it, because a low range with 2% ground over 45° is fine.

### 5. Climate preset on top of the table

`ClimatePreset { TemperatureOffset, PrecipitationFactor }`. `WeatherPhysics` keeps its table at 1,200 m and its lapse rate; the offset is added to the high and low, and the factor scales the precipitation chance's amounts and the fresh-snow figure. Because the lapse rate already uses absolute altitude, a village at 800 m is automatically 2.4 °C warmer than one at 1,200 m; the preset only adds the regional character (mild and wet for the low range, cold for the glacier range). The base map's preset is neutral, so the weather service gives the same weather for the same seed. `WeatherHeights` comes from the profile.

Starting presets (tuned during implementation): base 0 °C / 1.0; low range +1.5 °C / 1.15; glacier range −2 °C / 1.1.

### 6. Passing the chosen map to the Game scene

`MapChoice.Pending` (a small static hand-off next to `SaveHub.PendingLoad`) carries the chosen map id from the main menu to the Game scene. On a new game, `GameSceneController` resolves it in the catalogue (default `base`) and hands the entry to `BaseMapLoader` before `Awake` loads, through the existing `Map` setter and new `PlayArea` / `StartView` setters. On Continue, the map id comes from the save's header: `FileSaveCatalog` already reads headers without loading the body.

### 7. Save compatibility

No format change. The header's `MapId` and checksum pick the map. A save whose id is not in the catalogue, or whose checksum differs from that map's, is refused with the existing message panel (new text for the unknown-map case). Saves made before this change have id `base` and the base checksum, which do not change.

### 8. New game screen

A UI Toolkit panel on the main menu (`NewGamePanel`), built from design-system tokens: a `dusk` title bar "New game", a horizontally scrolling row (vertical list on narrow windows) of map cards, and a bottom bar with Back and Start. Each card: preview image, name, a one-line description, chips for climate and difficulty, and "Valley 800 m · Summit 1,900 m". The selected card has a ring and a check mark. #81 can add its options as a second section in the same panel.

## Risks / Trade-offs

- [Refactoring ~60 files that read altitude constants can change base-map behaviour by accident] → do the refactor first with `MapProfile.Base` only, and require the existing test suite plus a base-map regeneration check (same heights, same checksum) to pass before any new map is added.
- [Repository and build size grow by about two base maps of LFS data] → measure after generation; report it in the task; lower backdrop resolution for new maps if needed.
- [A new map fails the audit or the frame budget (for example a forested low range draws more trees)] → tune generator settings until it passes; tree density is a setting, and the tree renderer's budget is already measured per cell.
- [Systems written by other open changes (area unlocks, tutorial, snowmaking) may read the old constants] → whichever change lands second switches its uses to the profile; tasks list the known ones.
- [Other open changes' specs reference the base map's numbers (e.g. 1,200 m)] → those numbers stay valid on the base map; spec text says "on the base map" where it matters.

## Migration Plan

1. Land the `MapProfile` refactor with only the base map; verify the base map regenerates bit-identically and all tests pass.
2. Add the catalogue with only `base`; New game screen shows one card.
3. Generate and commit the two new maps; add them to the catalogue.
Rollback: removing the new catalogue entries returns the game to one map; saves on removed maps are refused with the unknown-map message and stay on disk.

## Open Questions

- Final names, seeds and exact altitudes of the two new maps (tuned against the audit; the spec only fixes the ranges).
- Whether a twin-valley map with a second village is wanted later (a separate change).
- Per-map unlock tables for `game-play-area-unlocks`: until tuned, the new maps copy the base map's requirements and prices.
