# Tasks

## 1. Card prices

- [x] 1.1 Add `BuildCardPrices` in `Simulation/Economy` with `Building(designId)` (build cost) and `Lift(typeId, minLengthM, stations)` (shortest-line quote with no trees, `IsMinimum = true`), and a price text helper ("Tl 250,000" / "from Tl 85,000") on top of `HudFormat.Taler` (design §4). Verify with edit-mode tests: the Ski rental price equals its price list entry; the T-bar minimum equals 2 × station price + minimum length × price per metre; changing a price list entry changes the card price.

## 2. Thumbnails

- [x] 2.1 Add the `BuildThumbnails` registry (ScriptableObject list of catalogue id → texture) and per-category placeholder textures in the design-system colours (design §5). Verify with an edit-mode test that an unknown id returns the placeholder for its category and never null.
- [x] 2.2 Add `BuildThumbnailBaker` (menu `Mogul/Render build thumbnails`) that renders every element offered by the lift, accommodation and services pickers from its prefab at LOD0, snow off, fixed three-quarter view, 512 × 512 on a sky background, writes `Content/UI/Thumbnails/<id>.png` and fills the registry (design §5). Run it and verify by opening the generated textures: every element is whole and recognisable.
- [x] 2.3 Add the coverage check: an edit-mode test that enumerates every element each picker offers and fails naming any element without a thumbnail (design §6). Verify it passes after 2.2 and fails when one entry is removed from the registry.

## 3. Build card component

- [x] 3.1 Add `BuildCardData`, `BuildCard.uxml`, `BuildCard.cs` and the `.build-card` styles in `UI/Build/` (fixed 200 × 280 size, ellipsis header, square picture, `dusk` 85 % overlay with up to three fact lines, price row) (design §1–§2). Verify with edit-mode UI tests: two cards with short and very long names lay out to the same size; the name ends with an ellipsis; parts appear in the order header, picture, price.
- [x] 3.2 Add the fact line fitter with "+N more" (design §3). Verify with edit-mode tests: six Luxurious Large services on one line end with "+N more" where N is the count left out; a list that fits has no suffix.
- [x] 3.3 Add affordability (`invalid` colour plus "Not enough money" caption) and the disabled and locked states (dimmed, caption, lock icon, Open Research ≥ 44 × 44 that doesn't choose the card) (design §7). Verify with edit-mode UI tests for the `build-cards` scenarios "Too expensive", "Money comes in while open", "Disabled ski school" and "Locked cable car".
- [x] 3.4 Add a contrast test that composites `dusk` at 85 % over white and over black and checks `snow` text reaches at least 4.5:1 for both themes. Verify the test passes.

## 4. Pickers use the card

- [x] 4.1 Switch `TowLiftTypePicker` to build cards (pictures, facts, "from" price, cable car "at 2 km", gondola "Needs research" and cable car locks), keeping its public API and element names (design §1, §7). Verify with the existing tow lift, gondola and cable car picker tests (updated for the new parts) and the modified `tow-lift-build-tool` "Pick a type" scenario.
- [x] 4.2 Switch `ApartmentDesignPicker` to build cards in a wrapping row per section, with region for lodging and "+N more" for services. Verify with the modified `apartment-build-tool` scenarios "All designs offered", "Card content" and "Lodging card content" and a layout test at 1280 × 720 that the choice scrolls.
- [x] 4.3 Switch `ServicePicker` and its card sources (service buildings, food & drink, `RetailIssueText.Card`, ski garden and ski school, parking lot) to build cards with thumbnail keys and prices. Verify with the existing service, retail, ski school and parking lot picker tests (updated) and the `build-cards` "Service facts" and "Building price" scenarios.
- [x] 4.4 Subscribe each open picker to balance changes and refresh affordability; unsubscribe when it closes. Verify with a play-mode test that earning money while the picker is open removes the "Not enough money" caption.
- [x] 4.5 Remove the old per-picker card styles from `Build.uss` and check focus navigation moves between cards in grid order and Escape closes each picker. Verify with play-mode input tests for the `build-cards` "Tap a card" and "Keyboard choice" scenarios.

## 5. Docs and integration

- [x] 5.1 Describe the build card and the thumbnail render command in `docs/engine.md` (including "re-render thumbnails after changing a model") and point to it from `docs/lifts.md` and `docs/accomodations.md` where they describe the pickers. Verify the docs name the menu command as it appears in the editor.
- [x] 5.2 Check the three pickers at 1280 × 720, 1440 × 1080 at the largest UI scale and 21:9, in Day and Night themes, on a touch simulator. Verify every card has the same size, nothing overlaps, and record screenshots in the task notes.
  - Notes: play-mode `BuildPickerLayoutReview` runs the game on the touch (mobile) platform and opens the lift, accommodation and Services pickers at 1280 × 720 (UI scale 100), 1440 × 1080 (UI scale 130, the largest) and 2560 × 1080 (21:9), in Day and Night. Every card is 200 × 280 reference pixels and the same size on screen, no two cards overlap, cards stay inside the picker, lock captions stay inside their card, and the picker and its 44 px Cancel stay on screen. Screenshots: [screenshots/](screenshots/) (`build-cards-<picker>-<screen>-<theme>.png`, 18 pictures).
  - Found and fixed: the "Requires research: Cable car" caption ran past the card edge at 1280 × 720 (the state row did not stretch); it now wraps inside the card.
  - Left as is: at 21:9 and at the largest UI scale the picker panel reaches up over the HUD's top pills (it is drawn above them while open). The cards and Cancel are unaffected; revisit the picker height after a playtest.

## Workflow follow-up

- When `game-play-research-panel` is archived before or after this change, merge its `tow-lift-build-tool` "Start from the build menu" text with this one.
- Archive the change after review, close issue #97 and move it to Done on the board.
