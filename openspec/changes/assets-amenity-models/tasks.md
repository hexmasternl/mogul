## 1. Blender models

- [x] 1.1 Write `art/blender/buildings/amenities/build_amenities.py` (mirroring `build_retail.py`): Lift pass office, Locker room and Toilet block with LOD0, LOD1 and a Heavy snow cap each, in the design §2 features, from the apartment kit, the shared palette and `MogulBuildingRoof` only
- [x] 1.2 Add the report (footprint fit, roof overhang ≤ 1.2 m, LOD0 ≤ 2,500 incl. cap, LOD1 ≤ 750, materials, floor at −0.25 forecourt) and get it to ALL OK
- [x] 1.3 Render the review pictures (three-quarter Heavy, front, and the default game camera at 150 m beside a slope-side rental and the rescue station), check that each amenity can be named, and iterate on the look
  - *Review:* the first pass hid the pass office and locker signs under the eaves and covered the plates above the toilet doors; the eaves went up (4.3 m and 3.65 m) and the toilet pictograms moved to large teal plates beside the doors. At 150 m the pass office reads by its blue band and queue rails, the locker room by its coloured locker wall and the toilet block as the small block with teal plates and a vent.
- [x] 1.4 Export `Amenity_PassOffice.fbx`, `Amenity_Lockers.fbx` and `Amenity_Toilets.fbx` to `Content/Models/Buildings/Amenities/` and save `amenities.blend`, with the FBX import set to remap materials like retail

## 2. Prefabs and model view

- [x] 2.1 Add `AmenityModelView` (snow levels by roof material and Heavy cap, impostor per level, stone plinth along the footprint, preview flag) and `AmenityPrefabSet`
- [x] 2.2 Add `AmenityPrefabBuilder` (Mogul ▸ Services ▸ Build amenity prefabs): prefabs with Body, SnowCap_Heavy, Plinth and Impostor, a 3 × 4 impostor atlas, the LOD group and the prefab set. Run it and commit the generated assets
- [x] 2.3 Editor asset tests: each prefab fits its footprint, stays within the LOD0, LOD1 and impostor budgets, uses only the shared palette and roof materials, has three LODs, and its roof material and Heavy cap follow the four snow levels

## 3. Use the models in the game

- [x] 3.1 `AmenityView.Create` takes an optional prefab set: it uses the model when there is one (plinth and snow handed to the model view, colliders stripped, preview marked) and keeps the code-built placeholder otherwise
- [x] 3.2 `AmenityPresenter.Prefabs`, with `AmenityBuildMode` passing it to `AmenityPreview`. `GameSceneSetup.SetUpAmenities` loads the set; re-run the scene setup and commit the Game scene
- [x] 3.3 Play-mode test: a placed amenity and the placement preview show the model, not the placeholder, and the model follows the building snow level

## 4. Build-card pictures

- [x] 4.1 Add the three amenities to `BuildPickerElements.Services()` after retail, and have `BuildThumbnailBaker.PrefabOf` find the amenity prefab set
- [x] 4.2 `AmenityIssueText.Card` sets `WithPicture(design.Id)`, and its doc comment drops the "no picture yet" note
- [x] 4.3 Run Mogul ▸ Render build thumbnails, review the three new pictures, and commit them with `BuildThumbnails.asset`
- [x] 4.4 Tests: `BuildThumbnailCoverageTests` passes with the amenities included, and the amenity cards in the Services picker carry their thumbnail id and show a non-placeholder texture

## 5. Wrap-up

- [x] 5.1 Run the edit-mode and play-mode test suites once, fix any failures, and open the PR into `development` with the review renders and thumbnails in its description
  - *Full test run:* EditMode 3,316 tests, PlayMode 803 tests. Two EditMode timing tests (`HotelPlacementTests.Performance_WidestLargeUnder03Milliseconds`, `VenuePlacementPerformanceTests`) went just over their limits while a second Unity ran beside them and pass when run alone. The six PlayMode failures (mechanic view timing, resort menu tap, three service-building spot searches, tow lift step 2) fail on `development` as well and are not caused by this change.
