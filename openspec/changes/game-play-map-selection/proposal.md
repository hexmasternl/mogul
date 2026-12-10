# Proposal

> GitHub issue: [#82 [Game] - Map selection: more mountain ranges to choose from on a New game screen](https://github.com/hexmasternl/mogul/issues/82)

## Why

Every game starts on the same committed base map, so every resort grows on the same mountain and the same 1,200 m valley. Game plan §16 still leaves "fixed map or multiple maps" open, while §3 makes altitude the thing that decides snow, cost and access. A few mountain ranges with their own altitude and climate give the player a reason to start again and a real choice of difficulty: a low, mild range where snow is the challenge, or a high glacier range where steep ground and cost are. The generator that made the base map already exists, so new maps cost seeds, settings and checks, not a new pipeline.

## What Changes

- **Map catalogue:** one list of the shipped maps. Every map has an id, name, short description, preview image, climate preset, difficulty hint (Easy / Normal / Hard), an altitude profile (valley floor, treeline, summit band, summit, stored height range), its weather heights (Valley / Top), its named play areas with the start area, and its start view.
- **Two new maps** next to the base map (id `base`, unchanged): a **low range** (valley about 800 m, summit about 1,900 m, forested and gentle, mild and wet climate, hint Easy) and a **glacier range** (valley about 1,600 m, summit about 3,400 m, steep and rocky, cold climate, hint Hard). Names and exact numbers are tuned during implementation.
- **Same pipeline per map:** each map is generated in the editor from its own fixed seed and settings, committed (heavy data in Git LFS) and checked by a map audit that uses the map's own altitude profile. Nothing is generated at runtime. All maps keep the 4,096 × 4,096 m size and the 2 × 2 tile layout.
- **Altitude rules follow the map:** the treeline, the summit band and every altitude-based rule read the current map's profile instead of fixed 1,200 / 2,200 / 2,600 / 2,800 m values.
- **Climate preset:** weather keeps working on real altitudes with the existing lapse rate, plus a per-map temperature offset and precipitation factor. The base map's preset is neutral, so its weather is unchanged.
- **New game screen:** main menu **New game** opens a screen with one card per map (preview, name, description, climate, difficulty, valley and summit altitude), the base map selected, plus **Start** and **Back**. Start begins a new game on the selected map. Touch-ready: tap to select, buttons for every action, no hover-only information.
- **Saves:** the save already records the map id and checksum; loading now opens the save's own map. A save for an unknown map, or for a map whose checksum changed, is refused with a message and left unchanged. The base map keeps its id and checksum, so existing saves keep loading.

Out of scope: scenarios, difficulty settings and sandbox mode (#81, which can add its options to the New game screen), a twin-valley map with a second village, random-seed or user-made maps, runtime generation, summer maps.

This is post-MVP work (game plan §15 asks for one mountain).

## Capabilities

### New Capabilities

- `map-catalogue`: the list of shipped maps, their metadata, altitude profile, climate preset, play areas and start view, the per-map generation and audit rules, and the per-map frame budget.
- `map-selection`: the New game screen, choosing a map, and starting a new game on the chosen map.

### Modified Capabilities

- `base-terrain`: "Every game uses the same base map" is replaced by "every game keeps the map it started on"; "Generated once and committed" now applies to every map in the catalogue.
- `continue-game`: "Saves for another map are refused" becomes: a save loads on its own map, and only saves for an unknown or changed map are refused.
- `weather-service`: adds "Climate follows the map": the climate preset is applied on top of the climate table, and Valley / Top heights come from the map. The existing climate curve is unchanged.
- `play-area-bounds`: the named areas and the start area come from the current map; the default numbers stay those of the base map.

## Impact

- **Simulation:** `MapAltitude` constants (about 60 files use them) become values of the current map's profile; `WeatherPhysics` / `WeatherHeights` take the profile and climate preset; `BaseMapGenerator`, `BaseMapSettings` and `MapAudit` take the profile instead of constants.
- **Presentation:** `BaseMapLoader` loads the chosen `BaseMapDefinition` from the catalogue; `SaveService.MapReference` reports the loaded map; play-area settings and the start view come per map.
- **UI:** main menu gains the New game screen (UI Toolkit, design-system tokens); `MainMenuController.StartNewGame` passes the chosen map to the Game scene.
- **Content:** two new map folders under `Content/Maps/` (tiles, height field, snow mask, backdrop in Git LFS), preview images, a map catalogue asset. Repository size grows by roughly two base maps.
- **Saves:** no format change; the header's existing map id is now used to pick the map.
- **Related changes:** `game-play-area-unlocks` (its unlock table is per map once both land), `game-play-first-lift-tutorial` (must work on every map's apron), `game-play-snowmaking` (matters most on the low range), #81 new game setup (extends the New game screen).

## Assumptions & open questions

- Assumed: two new maps; the twin-valley idea is left for later because a second village is a bigger change (game plan §3).
- Assumed: all maps keep 4,096 m and 2 × 2 tiles.
- Assumed: a climate preset is a temperature offset and a precipitation factor on the existing climate table, on top of the lapse rate.
- Assumed: the first-lift tutorial runs on every map, because every map must have a gentle apron next to its valley.
- Assumed: area unlock requirements and prices are per map; until tuned, the new maps copy the base map's table.
- Open: final names, seeds and altitudes of the new maps; whether the low range needs snowmaking to be fun; whether a twin-valley map is wanted later.
- Open: when implemented, game plan §16 "Fixed map or multiple maps/scenarios?" should be marked decided (maps: yes; scenarios: #81).
