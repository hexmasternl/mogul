# Tasks

## 1. Forest model

- [ ] 1.1 Add `Simulation/Terrain/Forest` (base-map trees plus appended planted trees, kinds, planting dates, removed set, `IsStanding`, `Query`) and `TreeGridIndex.Add`. Verify with edit-mode tests that planted indices follow the cover count, are never reused, and are found by `Query`.
- [ ] 1.2 Move the season-year helper from `ResearchSystem.Budget` to a shared calendar utility and add `Forest.Stage(i, today)`. Verify the research budget tests still pass and a new test gives sapling, young and grown across 1 November 2027 and 2028 for a tree planted on 15 January 2027.
- [ ] 1.3 Switch every tree reader (`MapTowTerrain`, flatten `CoverToClear`, apartment, lodging, service, ski school and ski garden placements, gondola and cable car line checkers, slope planner) to `Forest`. Verify with one test per path that a planted tree is marked, priced at `PerTreeTaler` and removed, and that all existing placement tests pass.

## 2. Clear trees and Plant trees

- [ ] 2.1 Add `ClearTreesPlan` and `PlantTreesPlan` (6 m map-aligned grid, hashed offset and kind, planting rules, 4 m spacing) plus `DefaultPrices.PerPlantedTreeTaler = 150` and `CostCalculator` quotes. Verify with edit-mode tests: same spots for the same pin, nothing above 2,200 m or on ground steeper than 40°, none on roads, paths, near shacks, in slopes, zones, lift corridors or building footprints.
- [ ] 2.2 Add `GameSession.ClearTrees` and `GameSession.PlantTrees` (re-plan on Confirm, charge through `Ledger.Charge`, raise `TreesCleared` / `TreesPlanted`). Verify with tests that the charge equals the quote, rocks and ground are unchanged by clearing, and an unaffordable plan is refused.
- [ ] 2.3 Extract the flatten mask input into a shared `SquareMaskInput`, and add the Clear trees and Plant trees options to the terrain editor options bar with step-bar figures, disabled reasons ("No trees here", "Trees don't grow here") and Confirm / Cancel. Verify with play-mode tests for the option order, the wheel resizing without zooming, touch pinning, Escape and Enter, and with the existing flatten play-mode tests still passing.
- [ ] 2.4 Teach `TerrainTreeRenderer` to add planted instances at stage scale, rescale them when the day changes, and show sapling previews and clearing marks. Verify in a play-mode test that planted trees appear and grow, and check it in the editor gallery.

## 3. Glade slopes

- [ ] 3.1 Add `Slope.IsGlade` and glade thinning (6 m lane, zones cleared, 10 m spacing, ascending index) and the forest-share check to `SlopePlanner`, and skip smoothing for glades. Verify with edit-mode tests for spacing, stable thinning, the 30% rule, no smoothing, and the colour being unchanged by the flag.
- [ ] 3.2 Add the Glade switch and the "trees kept" cost line to the Draw slope step bar. Verify with play-mode tests that the switch is disabled with "Not enough forest for a glade", toggles by touch, and updates the price.
- [ ] 3.3 Add `MinSkill` to network slope edges and use it in `SlopeAllowed`, `CanGetDown` and `EasiestWayDown`. Make glades count as enjoyed for Advanced and Expert. Verify with tests: an intermediate visitor skips a glade, an expert weighs it as enjoyed, and existing routing tests are unchanged.
- [ ] 3.4 Draw glades with a dotted edge and a start-zone tree mark. Verify in a play-mode or gallery check that a glade and a normal slope of the same colour look different.

## 4. Saving and docs

- [ ] 4.1 Add the `PlantedTrees` snapshot section and `IsGlade` on slope records, bump `SaveFormat.Current` to the next free version, and add the migration. Verify with round-trip tests (planted, cleared and glade state identical after save, load and save) and an older-save fixture that loads with no planted trees and no glades.
- [ ] 4.2 Update `docs/slopes.md` (§2 forest management, §4 glades, §9 the forest-consequences question with links to this change). Verify the doc renders and links resolve.

## 5. Integration

- [ ] 5.1 Play-through check: clear a patch, plant it, build a T-bar through the young trees, build a glade, let an expert visitor ski it, save and load. Verify that everything matches and works with touch input alone.
