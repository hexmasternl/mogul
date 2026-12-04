# Tasks

## 1. Slope model and planning (Simulation)

- [x] 1.1 Add `SlopeZone` and `Slope` types and a Catmull-Rom centre line evaluated in map space and draped on the `HeightField` (design §2); verify with edit-mode tests that the curve passes through every control point and its length matches a straight line when there are no bend points
- [x] 1.2 Add segment sampling (10 m segments, 30 m steepness window) and colour classification with the steepest-stretch rule (slope-network "Difficulty from the steepest stretch"); verify with tests on synthetic fields for each colour boundary, the one-pitch red case and the short-bump green case
- [x] 1.3 Add `SlopePlanner` validity checks: uphill, over 38°, buildings, lift stations and towers, tow tracks, play-area edge, end lower than start, and the dead-end and long-flat warnings (slope-creator "Invalid slopes cannot be confirmed", "Warnings that allow Confirm"); verify with one test per reason and its text

## 2. Network and lift connections (Simulation)

- [x] 2.1 Add `SlopeNetwork` in `GameSession` with zones, slopes, zone joining and the query API (slope-network "The network can be queried"); verify with tests for shared zones and slopes-from-lift queries
- [x] 2.2 Derive top-station exit and base-station entrance points for tow, chair and detachable lifts and connect zones to them, recomputed on lift build, slope build and load (design §4); verify with tests including a lift built after the slope
- [x] 2.3 Add built slope outlines to the occupancy used by apartment, hotel, service, food-and-drink and lift placement checks; verify with a test that an apartment on a slope is refused with the slope reason

## 3. Building a slope (Simulation)

- [x] 3.1 Add the cover-to-clear query for a slope outline and the smoothing pass (design §5) on a copy of the field; verify with tests: a meadow is unchanged, a 1.5 m hump is lowered, no point moves more than 2 m, no edge step, colour unchanged
- [x] 3.2 Add `CostCalculator.QuoteSlope` and the per-metre slope price list entry (design §6); verify with tests that the quote parts match the cleared counts and smoothed area, and that the economy price list missing-entry test passes
- [x] 3.3 Add `GameSession.BuildSlope(plan, quote)` that re-checks validity and affordability, charges, clears cover, applies smoothing and adds the slope to the network; verify with tests that balance, removed trees and network match the preview and that an unaffordable plan builds nothing

## 4. Saving

- [x] 4.1 Add slopes and zones to `SaveSnapshot`, bump the save version and add the migration with empty lists (design §9); verify with a round-trip test of two slopes sharing a zone with lift connections, and a test that a previous-version save loads with no slopes

## 5. Draw slope tool (Tools and UI)

- [x] 5.1 Add the stepwise option contract to the terrain editor and register Draw slope first and selected on open, Flatten surface second (terrain-editor deltas, design §1); verify with a play-mode test that opening Slopes selects Draw slope and switching to Flatten surface discards the slope preview
- [x] 5.2 Implement steps 1–2: zone preview following pointer or screen centre, placing by click/tap, size by wheel and Smaller/Larger with wheel capture, snapping to lifts and existing zones, end-below-start check, Back (slope-creator zone requirements); verify with play-mode tests driving mouse and touch input
- [x] 5.3 Implement step 3: line drag that adds and moves bend points, select and Remove point, Narrower/Wider, Undo, and camera pan when the drag starts away from the line (design §8); verify with play-mode tests for bending, removing, width, undo and pan
- [ ] 5.4 Build the step bar content: step name, zone size, width, difficulty swatch with icon and name, steepest stretch, warnings and reasons, cost parts and total, Confirm/Cancel/Back/Undo, all controls ≥ 44×44 reference px; verify with a UI test at the smallest supported resolution and that no information needs hover
- [ ] 5.5 Add keyboard extras (Escape, Enter, `[`/`]`, `-`/`=`, Ctrl+Z); verify with input tests

## 6. Presentation

- [ ] 6.1 Add the preview: draped white strip with blue mask, blue centre line, per-segment edge colours, bend handles, zone rings with link icon, steepest marker, and steepness overlay while drawing; verify in play mode on the base map and that previews do not block camera rays or appear in saves
- [ ] 6.2 Add the built slope renderer (prepared snow strip, rebuilt when the ground changes); verify in play mode that a built slope follows smoothed ground with no z-fighting at default camera distances
- [ ] 6.3 Add the floating red spent amount (2 s rise and fade, no input); verify in play mode and with a UI test that it is removed after 2 s

## 7. Integration

- [ ] 7.1 End-to-end play-mode test on the base map: build a T-bar, draw a slope from its top to its base, confirm, check balance, cleared trees, network connections, then save and load; and profile the drag preview against the tool frame budget in `docs/engine.md`
- [ ] 7.2 Update `docs/slopes.md` §5 and §8 to state what the first version builds (zone sizes, single width, immediate build, smoothing rule); verify the doc matches the specs

## Workflow follow-up

- Apply `game-play-economy` before this change if it is still open.
- Archive the change after review.
