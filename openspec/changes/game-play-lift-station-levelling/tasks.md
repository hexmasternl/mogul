# Tasks

## 1. Levelling planner

- [x] 1.1 Refactor `Simulation/Terrain/Editing/TerrainFlatten.cs` so the flat-height, blend band and limit code works on an area shape (distance-to-area), keeping the manual Flatten surface square behaviour and its tests unchanged.
- [x] 1.2 Add a `StationLevelling` planner for an `OrientedRect` (footprint plus 8 m apron on the given sides): flat height = mean of the untouched ground, blend band by `FlattenLimits.Default`, cut, fill, reshaped area, deepest change, and the trees, boulders and outcrops in area plus band. Unit tests: flat inside, no step at either band edge, band ≤ 30°, ground beyond the band untouched, diagonal station.
- [ ] 1.3 Add the refusal rules: deepest change > 8 m ("too steep to level"), and conflicts with built lift footprints and corridors, buildings and parking lots, the road, built slope outlines and the revealed play area, each with its reason. Unit tests per reason.
- [ ] 1.4 Add a levelled terrain view that wraps a lift terrain interface and returns planned levelled heights (and steepness) inside planned regions, base terrain elsewhere; levellings planned base, mid, top in order, each on the previous result. Unit tests.

## 2. Line solvers

- [ ] 2.1 `TowLineSolver`: when `CheckStationGround` fails, plan a levelling (base apron on the side away from the line, top apron beyond the station); add issue kinds for "too steep to level" and levelling conflicts; solve poles, cable heights and track checks on the levelled terrain view. Base-station-on-its-own check includes the levelling in every direction. Tests: 20° base valid with levelling, 6° base no levelling, > 8 m refused, 34° track step still fails with both stations levelled.
- [ ] 2.2 `CableCarLineSolver`: level the base station only (top plinth rule untouched); towers and clearance on the levelled ground. Tests: 15° base levelled, 38° plinth top not levelled, refusal.
- [ ] 2.3 `GondolaLineChecker`: level base, mid (aprons on both sides across the line) and end stations; line checks on the levelled ground. Tests for each station.
- [ ] 2.4 Issue texts: add "Ground too steep to level for the base station." / "... top station." / "... mid-station." and the levelling conflict reasons ("A lift is in the way.", "A building is in the way.", "The road is in the way.", "A slope is in the way.", "Outside the area you can build in.") to `TowLineIssueText`, `CableCarLineIssueText` and `GondolaLineIssueText`.

## 3. Price

- [ ] 3.1 Price each levelling with the existing flatten prices in `build-costs` (m³, m², per tree, per rock) and return it as a `TerrainWork` part of the lift price; exclude trees inside levelling regions from the lift's clearing part. Tests: no levelling → no part; steeper ground → higher part; no double-counted trees.
- [ ] 3.2 Show the Terrain work part in the tow lift, cable car and gondola step bars, only when non-zero, included in the total and the "Not enough money" check.

## 4. Preview

- [ ] 4.1 Reuse `FlattenMaskView` / `FlattenPreview` styling to draw each planned levelling (area outline and band) in the tow lift, cable car and gondola previews, following the station as it moves or turns; invalid levellings use the invalid outline style plus the reason text.
- [ ] 4.2 Mark the trees and rocks the levelling will clear, like the corridor's marked trees. Previews stay out of the world (no terrain or tree changes before Confirm).

## 5. Build, save and load

- [ ] 5.1 Pass the levelling plans to the tow lift, cable car and gondola build commands; apply them through the `FlattenOperation` path (height field, terrain tiles, snow, steepness caches, terrain edit record), remove the marked trees and rocks, then build the lift, all in one command. Cancel and Back change nothing.
- [ ] 5.2 Verify levellings are saved and restored as terrain edits (height differences) and that the save-size budget still holds. Test: save and load a resort with a levelled lift.
- [ ] 5.3 If `game-play-chairlift-build-and-lift-picker` has landed, wire `ChairLineChecker` station ground to the same levelling, preview, price part and build path, with tests; otherwise leave a note on that change so it does.

## 6. Docs and verification

- [ ] 6.1 Update `docs/game-plan.md` §4 (and §7 where it mentions steepness) with automatic station levelling, its 8 m limit and its Terrain work cost.
- [ ] 6.2 Run the EditMode and PlayMode tests and compile the player scripts; check by hand with mouse and with touch only that a levelled station previews, prices, confirms and cancels correctly.
