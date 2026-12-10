# Design

## Context

The guest amenities (`game-play-guest-amenities`, archived 2026-12-10) shipped with `AmenityView`, a placeholder built from cube primitives in code. The retail buildings show the path this change follows:

- `art/blender/buildings/retail/build_retail.py` builds the models headless from the apartment kit (`apartment_kit.py`), writes `report.txt`, renders reviews and exports FBX through `mogul_blender.export_fbx`.
- `RetailPrefabBuilder` turns the FBX into prefabs: Body LOD0/LOD1, SnowCap_Heavy, Plinth and Impostor, with the impostors baked into one atlas by `BuildingImpostorBaker`, plus a `RetailPrefabSet`.
- `RetailModelView` swaps the shared `BuildingRoof_*` material by snow level, toggles the Heavy cap and draws the plinth.
- `RetailView.Create(parent, id, prefabs, preview)` uses the prefab when there is one and falls back to placeholder boxes otherwise.
- `BuildThumbnailBaker` renders every `BuildPickerElements` entry from its prefab, and `BuildThumbnailCoverageTests` fails on a missing picture.

## Goals / Non-Goals

**Goals:** proper models for the three amenities in the retail art style; prefabs with LODs, an impostor, snow levels and a plinth; the model in the world and the preview; build-card pictures in the Services picker.

**Non-Goals:** changing amenity footprints, capacities, prices, placement rules or coverage. No animated parts (queueing guests, opening doors).

## Decisions

### 1. Follow the retail pipeline one-to-one

`build_amenities.py` mirrors `build_retail.py`: same frame (front at Blender −Y, the export turns the meshes 180° about Z), the same kit calls (`shell`-style stone base, timber walls, `gable_roof` with the `MogulBuildingRoof` slot, `roof_snow_cap`), and objects named `Amenity_<Kind>_LOD0/_LOD1/_SnowCap_LOD0/_SnowCap_LOD1` under an `Amenity_<Kind>` empty. The names are `Amenity_PassOffice`, `Amenity_Lockers` and `Amenity_Toilets`. The FBX files go to `Content/Models/Buildings/Amenities/`.

`AmenityPrefabBuilder` is a copy of `RetailPrefabBuilder`, keyed by `AmenityCatalogue`: 3 columns × 4 snow-level rows in the impostor atlas, with the same LOD heights. `AmenityModelView` is a copy of `RetailModelView` keyed by `AmenityDesign`. A shared base class would be neater. The duplication is accepted here because retail and service views have already diverged in small ways, and merging them is a refactor outside this change.

*Alternative rejected:* keep building the model in code with better boxes. That can't share the palette atlas and roof material, has no impostor, and gives the thumbnail baker no prefab to render.

### 2. Designs (Blender frame, footprint w × d, front at −Y)

- **Lift pass office (10 × 8)**: one-storey timber box about 7.6 × 4.6 m on a 0.5 m stone base, eave about 3.4 m, gable roof along X. A deep timber canopy (about 1.6 m) over the front carries the roof material, so it collects snow. Under it are two lit ticket windows (`lit-warm` with a counter sill) either side of a narrow staff door. A blue `rental-blue` sign board sits above the canopy with a white lift-pass mark: a rounded card with a hole punch and a lanyard bar. A blade sign stands on the corner. In front is a two-lane queue rail (three posts, two rails, dark rubber) on the concrete forecourt, so the "queue here" reading is clear from above.
- **Locker room (8 × 6)**: timber box about 6.6 × 3.8 m. Its front is mostly glazing with a timber frame. Behind it, three rows of small locker doors in alternating palette colours sit on the back face of the glass, readable as "lockers". There is a single glass door at one end, a bench outside, and a green (`lime`/forest) sign with a white key mark (ring plus shaft and bit).
- **Toilet block (6 × 4)**: low timber box about 5.0 × 2.6 m, eave about 2.6 m. Two doors on the front halves, each with a small teal (`turquoise`) plate holding a white pictogram (a head circle plus a body block, one with a skirt trapezoid). A ridge vent stack. Small high windows on the gables only.

All three use only the `MogulPalette` atlas and `MogulBuildingRoof`. Palette swatch names are those `apartment_kit` already uses. If a needed colour (forest green) is missing, the closest existing swatch is used; the palette is not extended in this change.

### 3. AmenityView keeps the fallback

`AmenityView.Create(parent, designId, prefabs = null, preview = false)` works like `RetailView.Create`. With a prefab it instantiates the `AmenityModelView`, marks a preview, strips colliders, and gathers renderers for the preview tint. The plinth is delegated to `AmenityModelView.BuildPlinth(depth)` in `PlaceAt`, and snow is delegated to the model view, which registers itself with `BuildingSnowViews`. In that case the outer `AmenityView` must not register as an `IBuildingSnowView`. Without a prefab, the current box code runs unchanged, so the existing edit-mode tests keep passing.

`AmenityPresenter` gets a serialized `AmenityPrefabSet Prefabs`. `AmenityBuildMode` passes `presenter.Prefabs` to `AmenityPreview.Create`, as `RetailBuildMode` does. `GameSceneSetup.SetUpAmenities` loads the set from `AmenityPrefabBuilder.SetPath`.

### 4. Thumbnails

`BuildPickerElements.Services()` yields the three amenity designs after retail, which is the picker order. `BuildThumbnailBaker.PrefabOf` checks an `AmenityPrefabSet` at `Prefabs/Buildings/Amenities/AmenityPrefabSet.asset`. `AmenityIssueText.Card` adds `.WithPicture(design.Id)`. The baker is run once and the three PNGs plus the updated `BuildThumbnails.asset` are committed. `BuildThumbnailCoverageTests` then covers the amenities automatically.

## Risks / Trade-offs

- **The thumbnail renderer needs URP lit shaders compiled**, and the baker already disables async compilation. If the batch run renders pink, re-run the baker from the editor menu.
- **Each worktree reimports the whole Unity Library** (slow first open). This is accepted as part of the workflow.
- **The 2,500-triangle budget for a 6 × 4 m toilet block is generous**, but the Locker room's locker doors could blow LOD1's 750. LOD1 draws the locker rows as one coloured panel per row.
- **Blender must be available** (headless `blender -b` or the Blender MCP) to regenerate the models. The `.blend`, FBX and report are committed so Unity work doesn't depend on it.
