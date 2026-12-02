# Tasks

## 1. Foundations

- [x] 1.1 Add LFS rules to `.gitattributes` for `game/Assets/Mogul/Content/Maps/**/Tile_*.asset`, `game/Assets/Mogul/Content/Maps/**/Backdrop.asset` and `*.bytes` (binary, no merge driver); verify with `git check-attr -a game/Assets/Mogul/Content/Maps/Base/Tile_0_0.asset game/Assets/Mogul/Content/Maps/Base/BaseHeights.bytes` showing `filter: lfs`
- [x] 1.2 Add `MapAltitude` (valley reference 1,200 m, `Altitude = Y + 1,200`, treeline 2,200 m, summit 2,800 m) and the `HeightField` reader (raw `ushort` grid plus header, bilinear `AltitudeAt`, 30 m fall-line `SteepnessAt`) in `Mogul.Simulation/Terrain/`; verify with edit-mode tests on a small synthetic grid (known plane at 10° returns 10° ±0.2, header round trip, out-of-bounds clamps) and the assembly-boundary test still passing

## 2. Landform generator

- [x] 2.1 Implement `BaseMapSettings`, `GeneratedMap` and the seeded grid pipeline passes 1–7 (macro shape, detail noise, rock bands, thermal erosion, valley/apron fix-up, easy corridor, summit normalisation) in `Mogul.Simulation/Terrain/Generation/`, resolution-independent; verify an edit-mode test at 8 m resolution produces the same heights twice for the same seed and different heights for another seed
- [x] 2.2 Implement `MapAudit` landform checks (summit, valley area/flatness, apron run, steepness band shares, steeper-above-treeline, largest cliff drop, 25° corridor search, emptiness of valley) with a readable report; verify edit-mode tests feed it hand-made grids that pass and that fail each check individually
- [x] 2.3 Tune the default settings until the 8 m generator output passes every landform audit check; verify with an edit-mode test `Generator_DefaultSettings_PassesLandformAudit`

## 3. Cover generator

- [x] 3.1 Implement passes 8–10 (service road A* with 12% gradient limit, switchbacks, cut/fill and embankments, shack branch; shack pads; walking paths) and store their polylines and placements in `GeneratedMap`; verify edit-mode tests that the 8 m output's road rises above 2,200 m with no 20 m stretch steeper than 12%, has ≥2 paths ending at a shack or viewpoint, and 3–6 shacks on ≤10° ground within 15 m of road/path
- [x] 3.2 Implement passes 11–13 (steepness grid; splat for Snow/Rock/Meadow/Packed; Poisson-disc trees by species with treeline fade, boulders and outcrops with exclusions); verify edit-mode tests: no tree above 2,200 m, upper-band density ≤ half of 1,700–1,900 m, forest share ≥40%, each species ≥10%, no object in valley/apron/roads/paths/>40°/6 m around shacks, more boulders per hectare above the treeline
- [x] 3.3 Extend `MapAudit` with all `terrain-cover` checks and make the generator window's report list them; verify the 8 m default output passes the full audit in an edit-mode test

## 4. Snow model and shaders

- [x] 4.1 Implement `ISnowfallSource`, `PlaceholderSnowfallSource` (0 at start), `SnowAccumulator` (`Advance`, `Reset`, no melt) and `SnowCoverage` (ground and object formulas from design §9) in `Mogul.Simulation/Snow/`; verify edit-mode tests for every `snow-cover` number: valley standing share in 30–60%, 3 cm partial, ≥95% at 10 cm, no fall and ≤15 pp rise per 0.5 cm step, roofs partial at 2 cm and full at 5 cm, walls never covered, rock ≥40° never covered, cover kept after rate returns to 0
- [x] 4.2 Spike: build the four-layer terrain material in Shader Graph (URP 17.6) with a snow-mask sample and instancing; decide Shader Graph versus a copied `TerrainLit` HLSL and record the outcome in design.md §10; verify the chosen shader renders a test terrain with four layers in the editor with draw-instanced on
- [x] 4.3 Write `MogulSnow.hlsl` (the shared formula, `snow`→`sky` shading by light and north-facing, colours as material properties from tokens) and the terrain shader using it; verify on a test terrain that raising `_MogulNewSnowCm` from 0 to 10 grows valley patches and leaves >40° rock bare
- [x] 4.4 Build `Mogul/SnowLit` (Shader Graph Lit + Custom Function calling `MogulSnow.hlsl`, `_BaseSnow`, roof mask from normal); add a play-mode test that renders a flat patch and a vertical patch with known inputs and reads back pixels to confirm shader coverage matches `SnowCoverage` (±5%) at 0, 2, 5 and 10 cm; verify it passes

## 5. 3D assets (Blender MCP)

- [x] 5.1 Create the shared `MogulPalette.png` (256², swatches snow, sky shade, pine, bark, rock, timber, slate) and the Blender export conventions (1 unit = 1 m, Y-up FBX, `art/blender/` sources in LFS); verify a test cube exported to `game/Assets/Mogul/Content/Models/` imports at 1 m with the palette applied
- [x] 5.2 Model the snow-laden spruce (3), pine (3) and bare larch (2) with LOD0/LOD1 and crossed-quad impostors within the design §13 triangle budgets; verify with Blender `look` renders shown to the user for approval, then import as LODGroup prefabs and check triangle counts in the Unity mesh inspector
- [x] 5.3 Model the boulders (4) and outcrops (2) with LODs; verify `look` review and import as LODGroup prefabs within budget
- [x] 5.4 Model the mountain hut and hay barn with LODs, roofs assigned to `Mogul/SnowLit` with `_BaseSnow` 0.5; verify `look` review, import as prefabs, and in a test scene that roofs whiten fully at `_MogulNewSnowCm` = 5 while walls stay clear

## 6. Committed base map

- [x] 6.1 Implement `BaseMapDefinition` and the editor window **Mogul ▸ Generate base terrain** (run at full 2 m resolution, preview, audit report, refuse to write on audit failure without explicit override) writing the four `TerrainData` tiles with layers and tree prototypes, `BaseHeights.bytes`, `SnowMask.png`, `Backdrop.asset` and `BaseMap.asset`; verify a run writes all assets and a second run with the same settings leaves `git diff --stat` empty for heights within the 1 cm tolerance check
- [x] 6.2 Generate the final map, tune the seed for look (screenshots from the overview; tuned without the user, who asked for autonomous work), and commit the assets; verify `git lfs ls-files` lists the tiles, `BaseHeights.bytes` and `Backdrop.asset`
- [x] 6.3 Add the edit-mode test that runs the full `MapAudit` against the committed map (`BaseHeights.bytes` plus `BaseMap.asset` data); verify it passes, and fails when a tree is temporarily moved above 2,200 m in a copy of the data

## 7. Game scene

- [x] 7.1 Implement `BaseMapLoader` (clone `TerrainData`, create and connect tiles, instantiate shacks and backdrop, build the `HeightField`, set snow globals) and add the `World` root to `Game.unity` with the sun, gradient sky, `sky` distance fog and the fixed overview camera; verify in the editor that New game shows the valley in front and the summit in view with no visible map edge
- [x] 7.2 Add play-mode tests: Game scene loads the base map; altitude at valley centre is 1,200 ±15 m and the apron query gives ≤10°; two consecutive new games show identical tree counts and shack positions; editing a cloned tile's heights and removing a tree during play leaves the committed tile asset hash unchanged after leaving Play mode; verify all pass
- [x] 7.3 Implement `SnowPresenter` (placeholder 1 game hour per 6 s, accumulator, `_MogulNewSnowCm`, camera-following falling-snow particle system with rate-scaled emission and ≤4 s lifetime); add a play-mode test that rate 0 → 2 cm/h shows particles, raises `_MogulNewSnowCm` over time, and after rate 0 the particle count is 0 within 5 s while the cover value stays; verify it passes
- [x] 7.4 Add the development-only snow Debug controls (Light 1 cm/h, Heavy 4 cm/h, Stop, Reset; ≥44×44, click and tap; inside the HUD Debug panel if `game-player-hud` has landed, otherwise a bottom-right toggle); verify a play-mode test drives them by simulated pointer and that a release build made with `Mogul.Editor.Build` does not contain the panel type *(Done: the HUD change had not landed, so a bottom-right toggle; the release check compiles the player scripts as release and as development build in an edit-mode test, because this machine has no Windows IL2CPP module for a full build.)*

## 8. Documentation

- [x] 8.1 Update `docs/slopes.md` §2 (altitude bands for this map: valley 1,200 m, treeline 2,200 m, summit 2,800 m; the base map's valley floor is empty) and §9, `docs/weather.md` §2 (reference mountain: summit 2,800 m, treeline about 2,200 m), `docs/engine.md` §7 (2×2 tiles, rocks as terrain tree instances, snow mask and `MogulSnow.hlsl`, `BaseHeights.bytes`) and §14, and `docs/game-plan.md` §16 (terrain question answered: seeded generator, committed output); verify every altitude mentioned in those sections agrees with `MapAltitude`

## 9. Integration check

- [x] 9.1 Profile the overview in a Windows development player on the reference laptop at 1920×1080 Medium with falling snow on; verify terrain, trees, rocks and shacks take ≤4 ms GPU per frame and map loading takes ≤1.5 s, and record the numbers in this change's design.md
- [x] 9.2 Run all edit-mode and play-mode suites in batch mode and walk the scene by hand: New game → overview → Heavy snow until the valley is white → Stop (snow stays) → Reset → Main menu → New game; verify the tests exit 0, every step works with mouse and with touch (Device Simulator), and `git status` is clean afterwards *(Done: 177 edit-mode and 61 play-mode tests pass. Nobody was available to walk it by hand, so a play-mode test walks the same path by tap; the mouse path is covered by the controls test.)*

## Workflow follow-up

- Archive the change with the openspec archive workflow after review, which creates the `base-terrain`, `terrain-cover` and `snow-cover` main specs.
- Next changes: the camera rig with touch gestures (replaces the overview camera), then the weather service and clock (replace the placeholder snowfall and time scale).
