# Tasks

## 1. Catalogue and prices

- [x] 1.1 Add `Mogul.Simulation.Accommodation.Lodging` with `LodgingType`, `LodgingSize`, `LodgingDesign` and `LodgingCatalogue`: the 9 designs with ids, guests, units, footprints, levels, included services, allowed regions and budget mix (design §1). Verify with edit-mode tests for every scenario in `specs/lodging-catalogue` except the price list.
  - Note: `LodgingDesign` also carries `Units`, `ValleyOnly` and a `BudgetMix` struct (four whole-percent shares, `PercentOf(VisitorBudget)`, in `Mogul.Simulation.Accommodation.Lodging`); included services are a `LodgingService` flags enum, regions a `LodgingRegions` flags enum. Verified by `LodgingCatalogueTests`.
- [x] 1.2 Add the 9 lodging designs to `DefaultPrices` (build and running cost per hour). Verify with edit-mode tests that every lodging id has a price, bigger sizes cost more, and a Small chalet books Tl 30 per game hour.
  - Note: verified by `LodgingPriceTests` (every id priced, spec table, bigger costs more, Small chalet books Tl 30 per game hour).

## 2. Placement and building

- [x] 2.1 Implement `LodgingPlacement` on the shared apartment slope, pole and tree logic, with the valley-only region rule and the reason order (design §2). Verify with edit-mode tests for every scenario in `specs/lodging-placement`, and that all existing `apartment-placement` tests pass unchanged.
  - Note: the apartment terrain check is now footprint-based (`ApartmentPlacement.EvaluateFootprint`, the design overloads delegate, apartment results unchanged: all apartment placement and overlap tests pass and `SameFootprint_GivesTheApartmentResult` pins it). `LodgingPlacement` returns the shared `ApartmentPlacementResult`; `PlacementIssue.OutsideValley` is new (appended). The valley test samples the rotated outline every 2 m, as `HotelPlacement`. Verified by `LodgingPlacementTests`.
- [x] 2.2 Make overlap checks see every built accommodation, venue and service building in both directions (an apartment preview on a chalet is "space taken" and vice versa). Verify with edit-mode tests.
  - Note: lodging footprints joined `GameSession.BuildingFootprints()`, the one overlap set of the apartment, lodging, service, retail, parking, ski garden and ski school checks (and the flatten check), so each sees the others both ways. Hotels and venues have no footprint yet (no build tool, only an optional position), so they cannot take space until their build tools add one. Verified by `LodgingOverlapTests`.
- [x] 2.3 Add `StructureKind.Lodging`, `LodgingRegistry`, `BuildLodgingCommand` (charge build price incl. trees, remove trees, record build date) and wire them into `GameSession`, running costs and structure facts. Verify with edit-mode session tests: building charges the price, removes the listed trees and books the running cost per hour.
  - Note: `GameSession.Lodging` (`LodgingRegistry`, `BuiltLodging`), `LodgingBuilt`, `CheckLodging` (adds play area and slope checks like apartments), `QuoteLodging`, internal `AddLodging`; `StructureKind.Lodging` appended. Running cost per structure and in the session total include enabled options for `StructureRef(Lodging, id)` (none exist yet). Facts name lodging "Small chalet", "Medium guesthouse", … Saving is 7.1: `SaveCompletenessTests` maps `GameSession.Lodging` with a "NOT YET SAVED … 7.1" placeholder that 7.1 must replace. Verified by `BuildLodgingCommandTests`.

## 3. Models

- [x] 3.1 Model the three chalets in Blender per `specs/lodging-models` (timber house, steep gable, front balcony, deck), with LOD1, impostor and the four snow levels; import them and create prefabs. Verify triangle budgets with the existing model budget test and check the side-by-side look in the gallery scene.
  - Note: built headless with `art/blender/buildings/lodging/build_lodging.py` + `lodging_kit.py` (apartment kit parts; writes `lodging.blend`, `report.txt`, review PNGs and the FBX files `Content/Models/Buildings/Lodging/Lodging_{Chalet|Guesthouse|Hostel}_{Small|Medium|Large}.fbx`). Chalets: timber on a stone base, 40° gable to the front, full-width 1.6 m balcony (a second on the Large), railed 2.4–2.8 m deck with table and benches, chimney. As apartments: pivot at the footprint centre on the floor, front to +Z, a floor slab over the footprint and no plinth (poles come from the placement), walls inside the footprint, roof overhang 1.0 m, levels 3.0 m. LOD0 with Heavy snow 3,088 / 3,376 / 5,348 against 4,000 / 6,000 / 8,000, LOD1 11–16 %. `LodgingPrefabBuilder` (Mogul ▸ Accommodation ▸ Build lodging prefabs) builds the prefabs (LODGroup 25 % / 4 %, impostor atlas 9 designs × 4 levels, 12-triangle cards) and `LodgingPrefabSet` keyed by design id; `LodgingModelView` shows the four snow levels and builds poles (`BuildPoles`, via `ApartmentPoles`). Per-design footprints and levels sit in `LodgingPrefabBuilder.Designs` until `LodgingCatalogue` (1.1) exists. Verified by `LodgingPrefabTests` (64 tests: set order, LODs, budgets with Heavy snow, LOD1 30 %, impostor, materials palette + shared roof only, walls in the footprint, overhang ≤ 1.2 m, level height 2.8–3.2 m, front to +Z, four snow levels, poles); apartment, retail and service prefab tests still pass. There is no generic model budget test or gallery scene: the budget checks live in the prefab tests and the side-by-side look was checked on Blender renders (3.3).
- [x] 3.2 Model the three guesthouses (plaster, shutters, flower boxes, sign). Same verification.
  - Note: cream plaster with stone quoins and timber gables, green shutters on every window, red, pink and yellow flower boxes, a green-and-brass sign and a hanging blade sign over the door canopy; 28° pitch. LOD0 with Heavy snow 3,284 / 5,780 / 6,788 against 4,000 / 6,000 / 8,000 (Medium is close to its budget), LOD1 22–27 %. Same tests as 3.1.
- [x] 3.3 Model the three hostels (long block, rows of windows, ski rack, wide entrance). Same verification, plus a screenshot of a Medium chalet, guesthouse and hostel side by side to confirm they read as different types.
  - Note: long grey-clad block on a concrete ground floor, 18° roof, rows of identical 0.9 × 1.0 m windows (37 / 76 / 128), 3.2 m glass entrance under an orange canopy with a navy sign band, a ski and snowboard rack and a bike rack. LOD0 3,836 for the Medium; Hostel Large with Heavy snow 5,720 of 8,000. Side by side at the default game camera (pitch 42°, 60° vertical FOV, 150 m): `art/blender/buildings/lodging/side_by_side_game_camera_150m.png` (+ `_crop`), and with a Large apartment for comparison `side_by_side_with_apartment_150m.png` (+ `_crop`): the three types read apart by colour, roof pitch and front; chalet and apartment are both brown timber and are told apart by the chalet's steep front gable, balcony and deck.
- [ ] 3.4 Add the lodging view (prefab by design id, poles from the placement result, `BuildingSnowPresenter` snow levels) and selection in the world (`SelectionKind.Lodging`). Verify with a play-mode test that a built chalet shows on its poles at Moderate snow in a new game and can be selected.

## 4. Build tool

- [ ] 4.1 Turn `ApartmentDesignPicker` into the grouped, scrolling accommodation picker with Apartments, Chalets, Guesthouses and Hostels sections and the lodging region line (design §3). Verify with edit-mode UI tests for the picker scenarios in `specs/apartment-build-tool` (17 cards, card contents, Cancel) and that every card is at least 44×44 reference pixels.
- [ ] 4.2 Generalise `ApartmentBuildTool` to any accommodation design (preview, rotate, tree marks, type-specific step bar texts, "Outside the valley.", "Space taken by another building.") and build lodging through `BuildLodgingCommand`. Verify with edit-mode and play-mode tests for the modified preview, validity and placing scenarios, a touch-only build of a hostel, and Escape / Q / E / Enter on a chalet.

## 5. Options, stars and value

- [ ] 5.1 Add the new options (hot tub, private chef, half board, pet-friendly, après-ski bar) and per-type option lists with prices and running costs; widen the option flags if needed (design §4). Verify with edit-mode tests for the `Lodging options` scenarios and that existing hotel and apartment option tests pass.
- [ ] 5.2 Change `StarRating` to a lowest and top star per accommodation and set the lodging ranges. Verify with edit-mode tests for every `Star rating from options` scenario (old and new) and the `Star range by type` scenarios.
- [ ] 5.3 Extend `NightlyValue` with the chalet, guesthouse and hostel tables and use it for new lodging prices. Verify with edit-mode tests for the nightly value scenarios in `specs/lodging-guests`, `specs/accommodation-options` and `specs/accommodation-pricing`.
- [ ] 5.4 Show lodging in the details panel: type, capacity, occupation, stars, included services, option switches, price row and "Suits: …" (also for apartments and hotels). Verify with edit-mode UI tests for the `structure-details` scenarios and a touch-only option toggle on a chalet.

## 6. Visitors and resort value

- [ ] 6.1 Add lodging buildings to the visitor world's accommodation list with capacity, nightly value and budget mix. Verify with an edit-mode test that a group books a hostel, pays price × guests × nights as accommodation income, and that refusals raise the price Warning for a hostel too.
- [ ] 6.2 Add `Budget` to `VisitorGroup`, drawn from the home's mix after the price check (design §5). Verify with edit-mode tests for the budget scenarios in `specs/lodging-guests` and `specs/visitor-arrivals`, and that a resort with only apartments generates the same groups (members, stays, arrivals) as before for the same seed.
- [ ] 6.3 Count lodging beds in the resort value bed supply (hostel and guesthouse regular, chalet luxurious; design §6). Verify with edit-mode tests for the `Beds count in their budget class` scenarios.

## 7. Saving

- [ ] 7.1 Save lodging buildings and group budgets, bump `SaveFormat.Current` to the next free version, and derive budgets for groups from older saves (design §8). Verify with tests: the `Lodging is saved` round trip, the older-save budget scenario, an older save loads with no lodging, and the `[NotSaved]` reflection test passes.

## 8. Docs

- [ ] 8.1 Add a *Chalets, guesthouses and hostels* section to `docs/accomodations.md` (designs, placement, options, stars, budgets, specs links), like *Holiday apartments*, and update the "Options in the game today" table and the simple star rule. Verify the links resolve.
