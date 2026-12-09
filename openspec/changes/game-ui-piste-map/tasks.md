# Tasks

## 1. Map model

- [ ] 1.1 Add `PisteMapModel` in `Simulation/Viewing` (or `Simulation/PisteMap`) with map items (id, kind, name, world polyline or point, colour, building category) built from `SlopeNetwork`, the lift systems, building placements and `PlayArea`, rebuilt on their changed events (design §2). Verify with edit-mode tests: a resort with one T-bar, a blue and a red slope and a hotel gives four items with the right kinds and colours; building a slope adds an item; demolishing a lift removes it; slope names are "Slope <id>".
- [ ] 1.2 Add `PisteMapStatus` with the open/closed rules and an optional closure query interface (design §3), and wait read-out from `LiftQueueStats`. Verify with edit-mode tests: resort closed → every item closed; broken-down and closed-for-safety lifts closed; a running lift with 120 queued at 600 p/h reports 12 min; a broken lift reports Stopped; with no closure query registered no slope is closed by the player.

## 2. Backdrop

- [ ] 2.1 Add `Presentation/PisteMap` with the oblique orthographic map camera framing the revealed areas and the map terrain material (hillshade, snow, forest stipple, rock, valley floor, locked hatch), rendering into a 4096×2304 render texture on demand with a dirty flag set by terrain edits and area reveals (design §1). Verify with a play-mode test that the texture is rendered once on open, not again while nothing changes, and again after an area reveal; record the render time in the task notes.
- [ ] 2.2 Expose the camera's world-to-map projection. Verify with an edit-mode test that a lift's base station projects below its top station on the map and that the revealed area's corners lie inside the fitted view.

## 3. Panel, navigation and vector layer

- [ ] 3.1 Add the Piste map panel in `UI/Game/PisteMap` (UXML/USS from tokens: title with resort name, close, zoom column +/−/Fit, layer toggles, Save image, legend slot, card slot) and the Resort menu entry and optional `M` shortcut in `GameSceneController`; block world input and selection while open. Verify with edit-mode UI tests for "Opening and closing the piste map" (open from menu, close by button and Escape, no hover open, drag does not move the game camera) and that the game clock advances while open.
- [ ] 3.2 Draw lifts, station marks, lift-type icons, slope lines, colour-shaped number badges, building category icons, the village label and locked-area names with `Painter2D` and pooled labels over the backdrop, with greedy label collision (design §1, §5). Verify with edit-mode UI tests for "What the map shows" (small resort, locked area) and a screenshot in the task notes.
- [ ] 3.3 Implement pan, scroll and pinch zoom, +/−/Fit, the 1×–4× zoom limits and the keep-on-screen rule. Verify with edit-mode tests for "Moving around the map" (pinch to zoom, Fit) and that the map never rotates.

## 4. Selecting and Show in world

- [ ] 4.1 Implement hit testing with a 22 reference-px tolerance, the info card and the Which one? list (design §4). Verify with edit-mode UI tests for "Selecting an item on the map" (tap a lift, tap near a crossing, drag does not select, empty tap closes the card).
- [ ] 4.2 Implement Show in world through `ICameraControls.FocusOn` and `WorldSelectionHub.Select`, focusing only for kinds that are not selectable. Verify with play-mode tests for "Show in world" (jump to a lift opens its details panel; a slope only moves the camera while slopes are not selectable).

## 5. Layers, legend and live updates

- [ ] 5.1 Add the Names, Status, Queue times and Grooming layers with defaults (Names and Status on), dashed closed lines with closed icon, base-station wait labels, and the Grooming button hidden without a grooming service. Verify with edit-mode UI tests for "Layers" (broken lift, resort closed, queue times, no grooming yet).
- [ ] 5.2 Add the collapsible legend listing colours with badge shapes, line styles, station mark and shown icons, filtered by active layers. Verify with edit-mode UI tests for "Legend".
- [ ] 5.3 Wire model rebuilds and the 1 Hz status tick while open; stop the tick while closed. Verify with a play-mode test for "The map stays current" (slope built while open appears within a second) and that no tick runs while the map is closed.

## 6. Export

- [ ] 6.1 Implement Save image: 3840×2160 render of the fitted view with title (resort name, in-game date), legend and active layers; async readback, PNG encode off the main thread, write to `<persistentData>/Screenshots/<slug>-piste-map-<yyyyMMdd-HHmm>.png`, info notification on success and warning on failure (design §6). Verify with play-mode tests for "Export as an image" (file name and size; unwritable folder raises a warning and the map stays open) and that the on-screen map does not change.

## 7. Touch, theme and docs

- [ ] 7.1 Check layout at 1280×720, 1440×1080 at the largest UI scale and 21:9, in Day and Night themes, and every control at least 44×44 reference px. Verify the "Touch, keyboard and theme" scenarios with edit-mode UI tests and record contrast checks in the task notes.
- [ ] 7.2 Document the piste map in `docs/game-plan.md` §14 (one bullet pointing to the `piste-map` spec) and in `docs/slopes.md` where slope colours and badges are described. Verify by reading the docs back against the spec.
