# Tasks

## 1. Placement rules in the simulation

- [x] 1.1 Add `PlacementIssue.SpaceTaken` and an `ApartmentPlacement.Evaluate` overload that takes built footprints and a tree index: separating-axis overlap with 1 cm tolerance, run after the slope checks, and `Trees` (indices of trunks inside the rotated footprint); keep the old overload's behaviour; add edit-mode tests for the apartment-placement delta scenarios (same spot, rotated 45° overlap, side by side 0.5 m apart, 3 trees in / 1 just outside, reason order) and verify they and the existing `ApartmentPlacementTests` pass
- [ ] 1.2 Add the tree grid index built once from the map's tree positions, and a test that a Large check with the index stays under 1 ms on the base map; verify the test passes

## 2. Apartments in the session

- [ ] 2.1 Make `GameSession` keep the height field and tree index from `FromMap`; add `ApartmentRegistry`, `BuiltApartment`, `CheckApartment(design, centre, yaw)` and the `ApartmentBuilt` event; verify the project compiles and the assembly-boundary test still passes
- [ ] 2.2 Add `BuildApartmentCommand` (re-check, add, remove trees, raise `TreesCleared` then `ApartmentBuilt`; invalid changes nothing); add edit-mode tests: valid build adds one apartment and removes exactly its trees, invalid build changes nothing, `CheckApartment` alone removes no tree, a second build on the same spot is refused with `SpaceTaken`; verify they pass

## 3. Presentation

- [ ] 3.1 Add `ApartmentPresenter` that spawns the prefab from `ApartmentPrefabSet` for each `ApartmentBuilt` at the stored centre, yaw, floor altitude and poles; add a play-mode test that building through the session puts an `ApartmentView` of the right design at the floor altitude with its poles reaching the ground; verify it passes
- [ ] 3.2 Add `ApartmentPreview` (one prefab instance, colliders off, not registered in `ApartmentView.All`, invalid tint via property block from the `invalid` token colour, tree marks); add a play-mode test that showing and moving a preview leaves `ApartmentView.All` and the removed-tree set unchanged and that the invalid state tints it; verify it passes

## 4. UI: design picker and texts

- [ ] 4.1 Add `ApartmentDesignPicker` (UXML + USS in `Build.uss`, token colours only) with 8 cards in catalogue order showing name, guests, levels, footprint and services, and Cancel; add `ApartmentIssueText` for the four reasons and the valid text; add edit-mode tests for the card texts (Luxurious Large: 18 guests, 4 levels, 15 × 11 m, six services) and the reason texts; verify they and the colour-literal scan pass

## 5. The build tool

- [ ] 5.1 Implement `ApartmentBuildTool` (`IBuildTool`, id `apartments`, label "Apartments"), registered with `BuildMenu` after Lifts: picker → placement → place/back/cancel, step bar with Place, Rotate left/right, Back, Cancel, first preview at the screen-centre terrain hit facing downhill, ±15° rotation, re-check only after 0.25 m or a yaw change; add play-mode tests driving the public methods for: entry order Lifts then Apartments, 8 cards, Cancel from the picker, preview matches the placement result, rotate twice gives +30°, invalid spot disables Place with the reason, Place builds and ends with the Build button back, Back returns to the picker, Cancel in a forest leaves every tree; verify all pass
- [ ] 5.2 Add pointer and keyboard input: mouse hover follows, click within tap slop places when valid and only moves when invalid, mouse drag left to the camera; touch tap moves, drag from the preview claims `BuildPointer` and moves it, other drags to the camera, tap never places; Submit places, Q/E rotate, Escape goes Back then ends; add play-mode tests with simulated mouse and touch devices (Input System test fixture) for each of these; verify all pass and every tool button is ≥44×44 reference px
- [ ] 5.3 Wire `ApartmentPresenter` and `ApartmentBuildTool` into the Game scene in `GameSceneSetup` (prefab set, picker and step bar assets, runner); regenerate the scene; verify a new game shows Apartments in the build menu and an apartment can be built with the mouse in the editor

## 6. Integration

- [ ] 6.1 Run all edit-mode and play-mode tests in batch mode and play through with mouse and with touch (Device Simulator): build a Regular Small and a Luxurious Large on the lower slopes, try a steep bank, an overlap and the map edge, cancel in a forest; verify tests exit 0, every invalid spot shows its reason, built apartments get snow like the gallery ones, and nothing needs hover or right-click
