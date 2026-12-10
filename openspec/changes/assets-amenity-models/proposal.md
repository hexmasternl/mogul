# Proposal

> GitHub issue: [#116 [Game] - 3D models for the Lift pass office, Locker room and Toilet block, with build-card renders in the Services picker](https://github.com/hexmasternl/mogul/issues/116)

## Why

The three guest amenities from `game-play-guest-amenities` still show a placeholder that `AmenityView` builds from cubes in code: a brown box, a flat two-slab roof and a coloured sign. Next to the Blender-made retail, service and ski school buildings they look unfinished. They have no art model, so they also have no build thumbnail, and their cards in the Services picker show the grey placeholder picture. The amenity-models spec already asks for proper models, LODs and shared materials, but the placeholder only partly meets it.

## What Changes

- A Blender build script `art/blender/buildings/amenities/build_amenities.py` makes the three amenity designs from the apartment kit parts, in the retail pipeline's style, with a report (footprint, overhang, budget, materials), review renders and the FBX export:
  - **Lift pass office** (10 × 8 m): timber kiosk on a stone base, two lit ticket windows under one deep canopy, a two-lane queue rail in front, and a blue sign with a white lift-pass mark plus a blade sign.
  - **Locker room** (8 × 6 m): timber building with a wide glazed front showing rows of coloured locker doors, a bench outside, and a green sign with a white key mark.
  - **Toilet block** (6 × 4 m): low timber block with two doors, a teal sign with white pictograms over each, and a roof vent.
- An `AmenityPrefabBuilder` editor command builds the prefabs (Body LOD0/LOD1, Heavy snow cap, plinth, baked impostor) and an `AmenityPrefabSet`, as `RetailPrefabBuilder` does. A new `AmenityModelView` shows the four building snow levels and draws the plinth.
- `AmenityView` uses the design's prefab when a prefab set is given (world presenter and placement preview). Without a set, as in edit-mode tests, it falls back to the current code-built placeholder.
- `BuildPickerElements` lists the three amenities under Services. `BuildThumbnailBaker` finds their prefabs and renders `amenity.pass-office`, `amenity.lockers` and `amenity.toilets`. The amenity cards in the Services picker show those pictures.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `amenity-models`: the models are Blender-made at real scale, with the distinct outside features named above. Budgets are made concrete (2,500 triangles LOD0 including snow, LOD1 within 30 %, impostor within 12), and there is a distance switch to an impostor.
- `amenity-placement`: each amenity card in the Services picker shows the picture of its model.

## Impact

- New: `art/blender/buildings/amenities/` (script, `.blend`, report, review renders), `Content/Models/Buildings/Amenities/*.fbx`, `Content/Prefabs/Buildings/Amenities/` (prefabs, set), the impostor atlas, `Editor/Buildings/AmenityPrefabBuilder.cs`, `Presentation/Buildings/Services/Amenities/AmenityModelView.cs` and `AmenityPrefabSet.cs`, three thumbnails.
- Changed: `AmenityView`, `AmenityPresenter`, `AmenityPreview`/`AmenityBuildMode` (they pass the prefab set), `GameSceneSetup` (wires the set into the Game scene), `BuildPickerElements`, `BuildThumbnailBaker`, `AmenityIssueText.Card` (`WithPicture`), `BuildThumbnails.asset`.
- Tests: editor asset tests for footprint, budget, materials, LODs and snow levels; the thumbnail coverage test; amenity card picture tests.
- No simulation, save-format or balance change.
