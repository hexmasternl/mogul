# Tasks

## 1. Map profile refactor (base map only)

- [ ] 1.1 Add `MapProfile` and `ClimatePreset` in `Mogul.Simulation.Terrain` with `MapProfile.Base` holding today's values (valley 1,200, treeline 2,200, summit band 2,600, summit 2,800, stored 1,150–2,850, weather heights 1,200 / 1,800 / 2,400 / 2,800, neutral climate); verify with an EditMode test that `MapProfile.Base` equals the old `MapAltitude` constants.
- [ ] 1.2 Give `GameSession` the profile of its map and replace every use of `MapAltitude.ValleyFloor`, `Treeline`, `SummitBand`, `Summit`, `StoredMin`, `StoredMax` and `ToWorldY` with the session's or a passed-in profile (design §1); keep `MapSize` and `SteepnessBaseline` as constants; verify the project compiles with the removed constants and the whole EditMode and PlayMode suites pass.
- [ ] 1.3 Make `BaseMapGenerator`, `BaseMapSettings`, `LandformPasses`, `CoverPasses` and `MapAudit` take the profile from the settings (design §4), with the base map's steepness-mix rule kept for `base` only; verify regenerating the base map gives byte-identical `BaseHeights.bytes` (same CRC32) and the same objects, and `MapAudit` still passes.
- [ ] 1.4 Make `WeatherPhysics` and `WeatherService` take the climate preset and `WeatherHeights` from the profile (design §5); add tests for the spec scenarios "Climate preset applied" and "Base map weather unchanged" (same weather for a fixed seed as before the change).

## 2. Map catalogue

- [ ] 2.1 Add the `MapCatalogue` asset and `MapEntry` (id, name, description, preview, difficulty hint, climate preset, map definition, generator settings, play-area settings, start view) under `Content/Maps/MapCatalogue.asset`, holding only `base`; verify with a test that ids are unique and every entry has all fields set (spec "Catalogue contents", "Unique ids").
- [ ] 2.2 Move play areas and the start view per map: the base map's existing `PlayAreaSettingsAsset` and start view become its catalogue entry's; verify the play-area-bounds tests still pass and a new game on `base` opens on the same view as before.
- [ ] 2.3 Let `BaseMapLoader` load the entry handed to it (map, play areas, start view) and `SaveService.MapReference()` report that entry's id and checksum; verify a base-map game saves with id `base` and the same checksum as before the change.
- [ ] 2.4 Replace **Mogul ▸ Generate base terrain** with **Mogul ▸ Generate map…** that generates any catalogue entry into `Content/Maps/<Id>/`, and render each map's preview image from its start view with the thumbnail tooling; verify generating `base` through the new item gives the committed files unchanged.

## 3. New maps

- [ ] 3.1 Create the low range: settings asset with its profile (valley about 800 m, summit below 2,200 m), seed, climate preset (about +1.5 °C / 1.15), play areas with a start area holding the valley and apron, start view, preview, name, description and hint Easy; generate and commit it (LFS); verify `MapAudit` passes for it and regenerating gives the same heights.
- [ ] 3.2 Create the glacier range the same way (valley at or above 1,500 m, summit above 3,200 m, about −2 °C / 1.1, hint Hard); verify `MapAudit` passes and regeneration is stable.
- [ ] 3.3 Add a catalogue test for spec "Low and high ranges" and a weather test for "A lower village is warmer" (200 seasons on base vs low range).
- [ ] 3.4 Profile each new map's start view on the reference laptop at 1080p Medium and record GPU time and load time next to the base map's in `docs/engine.md` §10; verify terrain and objects take ≤ 4 ms GPU and load time is within 25% of the base map's, tuning tree density or backdrop resolution if not. Record the repository size added by the new maps.

## 4. New game screen

- [ ] 4.1 Build `NewGamePanel` (UI Toolkit, design-system tokens, design §8): title bar, scrolling card list, Back and Start; cards show preview, name, description, climate, difficulty, valley and summit altitudes as text; the selected card has a ring and a check mark; base selected on open; verify with a UI test that it lists one card per catalogue map and selects `base`.
- [ ] 4.2 Route main menu **New game** to the panel, Back to the main menu, and Start through `MapChoice.Pending` to the Game scene, where `GameSceneController` resolves the entry (default `base`) before the map loads; verify with a PlayMode test that Start on the low range loads it with only its start area revealed (spec "Start on the low range").
- [ ] 4.3 Add the keyboard extras (arrows move selection, Enter starts, Escape goes back), 44 × 44 px minimum targets and scrolling at 1280 × 720; verify by playing the screen with touch simulation only and with the keyboard only.

## 5. Loading saves on their map

- [ ] 5.1 Make Continue and save loading pick the map from the save header's map id through the catalogue, and refuse unknown ids with a "This save's map is not available" message and changed checksums with the existing message, leaving the file untouched; verify with tests for "Save on another catalogue map", "Unknown map" and "Map changed", and that a save made before this change still loads on `base`.

## 6. Integration and docs

- [ ] 6.1 Play a short game on each map (build a T-bar on the apron, draw a slope, save, Continue) and check that the treeline, summit lifts, piste colours and the weather pill's Valley / Top read that map's profile; note any system that still assumes base-map numbers and fix it.
- [ ] 6.2 Update `docs/game-plan.md` §3 and §16 (multiple maps decided; scenarios stay with #81), `docs/engine.md` §7 (Terrain and Saving rows: map catalogue, per-map folders, the Generate map menu) and `docs/weather.md` (climate presets); verify the docs name the three maps and their profiles.
