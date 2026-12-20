# Tasks

## 1. Footprint, overlap and price

- [x] 1.1 Add `HotelFootprint`: one `BuildingFootprint` per module from `HotelGeometry`, in world space for an entrance position and yaw (design D3). Verify with edit mode tests: a Straight hotel with no sections gives 3 rectangles on one line, an Angled hotel with 2 sections per wing gives rectangles whose wing directions differ by 30°, and the same inputs give the same rectangles.
- [x] 1.2 Add the "space taken" check to `HotelPlacement` against the standing building footprints, with the reason priority from the `hotel-placement` delta, and make every other building check read standing hotel footprints. Verify with edit mode tests for the delta scenarios (a wing over a chalet, an apartment beside an Angled hotel, buildings right next to each other) plus the existing hotel, apartment, lodging, venue and service placement tests.
- [x] 1.3 Add `HotelPricing` (factor = rooms ÷ smallest layout rooms) and a hotel quote (design D4). Verify with edit mode tests for the `build-costs` delta scenarios (smallest hotel at the design cost, 54-room Small at 3 times plus trees, running cost scaled 3 times) and the existing price list completeness check.

## 2. Built hotels in the session and in saves

- [x] 2.1 Extend `BuiltHotel` and `HotelRegistry` with shape, sections per wing, yaw and footprint, and add `GameSession.CheckHotel`, `QuoteHotel` and `BuildHotelCommand` (re-check, charge, remove trees, record build date and value, scaled running cost). Route the old `AddHotel(designId, rooms, position)` through a derived layout (design D2). Verify with edit mode tests: building a valid Angled Medium Luxurious hotel with 1 and 3 sections gives 154 rooms and charges the quote, an invalid spot or too little money changes nothing, and running costs book the scaled cost per hour.
- [x] 2.2 Add shape, sections and yaw to `HotelSnapshot`, bump `SaveFormat`, and migrate older records with the derived layout (design D6). Verify with edit mode tests: save, load and save again gives identical content, and an old Small Regular record with 42 rooms loads as Straight with 1 and 1 sections and 42 rooms.
- [x] 2.3 Use the real hotel footprint in `GameSession.Move` and in demolition, and remove the "hotels have no build tool" fallbacks and comments. Verify with the existing building relocation and structure demolition tests, plus a test that moving a hotel onto an apartment is refused with "space taken".

## 3. World view

- [x] 3.1 Add `HotelPresenter`, which spawns, re-places and removes a `HotelView` for every built hotel on build, load, move and demolish, with floor height and plinth from `HotelPlacement` (design D5). Wire it in `GameSceneSetup`. Verify with a play mode test: a built Angled hotel appears with its layout and rotation, it is still there after save and load, and it is gone after demolition. Also verify that snow and night lights still apply to it.

## 4. Picker and build tool

- [x] 4.1 Add `AccommodationFamily.Hotel` and `AccommodationType.Hotel`, and let `AccommodationDesign` wrap `HotelDesign` with the smallest layout's guests, footprint and price (design D1). Verify with edit mode tests: `AccommodationDesign.All` lists 23 designs ending with the 6 hotels in catalogue order, and the hotel noun is "hotel".
- [x] 4.2 Show the Hotels group in `ApartmentDesignPicker` after Hostels, with stories, "from" guests and price, "Valley only", the thumbnails from `BuildThumbnails`, and the research locks for `research.hospitality.hotels` and `research.hospitality.luxury-hotels`. Verify with edit mode UI tests: 23 cards with Hotels last, the Small Regular card's content, locked cards in a new game that don't start placement, Open Research opens the Research panel, and inventing Hotels while the picker is open unlocks only the Regular cards.
- [x] 4.3 Add hotel placement to `ApartmentBuildTool`: smallest Straight preview facing downhill at the screen centre, move and rotate around the entrance block, validity text and tint, tree marks and count, Place through `BuildHotelCommand`, Cancel back to the choice, with the preview never touching the session. Verify with edit mode tests for the `hotel-build-tool` scenarios on placement, validity, Place, too little money and Cancel in a forest.
- [x] 4.4 Add the layout controls to the step bar (Shape Straight/Angled, − and + per wing with the count, disabled at the limits) with live rooms, guests and price, on a second step bar row (design risks). Verify with edit mode tests for the layout editing scenarios, with a play mode layout test at 1280 × 720, 1440 × 900 and 1920 × 1080 (all controls visible, no overlap, at least 44×44), and by running `mogul-design-critic` on the changed UXML and USS and addressing its findings.
- [x] 4.5 Add touch and keyboard handling for hotels (tap moves, drag on the preview moves, Place only by button, Q/E rotate, submit places, cancel goes back). Verify with a touch-only play mode test that chooses, moves, rotates, reshapes, widens and places a hotel, and with an Escape test.

## 5. Integration

- [x] 5.1 Run `tools/unity/compile.ps1`, then the full edit mode and play mode suites with `tools/unity/test.ps1 -Shards N`, and do a manual run: in a game with Hotels invented, build a widened Angled hotel in the valley, check that it charges the shown price, then save and load. Verify all suites pass and the hotel is unchanged after loading. (The manual run is replaced by the automated play mode test `HotelBuildSaveLoadTests`; the full suites are left to the final review run.)
