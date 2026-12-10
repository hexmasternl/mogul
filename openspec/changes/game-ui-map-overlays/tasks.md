# Tasks

## 1. Overlay framework

- [x] 1.1 Add `IMapOverlay` (id, title, icon, availability, legend bands, activate, deactivate, refresh) and `MapOverlayService` in `Presentation/Overlays` with `SetActive`, `ActiveChanged` and `PushOverride` / `PopOverride` (design §1). Verify with edit-mode tests: turning B on while A is on deactivates A first; setting the active id again turns it off; an override over A restores A on pop; an override where the player then picks C leaves C on after pop; an unavailable overlay can't be activated.
- [x] 1.2 Add `TerrainOverlayRenderer`: a keyword-gated overlay pass on the terrain material that samples an `R8` class texture and an 8-colour palette with optional hatch per class, and supports dirty-rectangle uploads (design §2). Verify with a play-mode test that a class texture with a known pattern tints the expected ground, that turning it off disables the keyword, and record the Profiler cost with the pass on and off in the task notes.
  - Notes: The pass lives in MogulSnow.hlsl (the terrain shader graph's custom function), gated by the global `_MogulOverlayOn` flag instead of a keyword (a keyword would need a Terrain.shadergraph keyword and double its variants; off, the terrain pays one uniform compare). Tested in play mode (MapOverlayTests: known pattern, uploads, flag off). Left for a human: Profiler cost of the pass on and off on the reference laptop (no player profiling here).
- [x] 1.3 Add the pooled `OverlayLabelLayer` in `UI/Game` (world point to panel position each frame, hidden behind the camera and off-screen, text refresh at most 4 Hz, ≥ 44×44 buttons that call the selection path, no input pass-through) (design §3). Verify with edit-mode UI tests: a label behind the camera is hidden; a click on a label selects its target; the laid-out size is at least 44×44; no allocations after warm-up in the Profiler.
  - Notes: UI tests run in play mode (MapOverlayTests) since layout and pointer events need the Game scene's panel: behind-camera hiding, 44 × 44 size and no GC allocation after warm-up (Is.Not.AllocatingGCMemory on Refresh + Place).

## 2. HUD control and legend

- [x] 2.1 Add the Overlays button and the unfolding column to the HUD (bottom-left, `space-6` inset, icons and names, active state by fill and ring, unavailable overlays hidden, focus order after Build) (design §5). Verify with edit-mode UI tests for "Overlays button" and "One overlay at a time".
- [x] 2.2 Add the legend panel (dusk title bar, band rows with swatch, icon and label, collapse and close) bound to the active overlay's legend. Verify with edit-mode UI tests for "Legend".
- [x] 2.3 Check layout at 1280×720, 1440×1080 at the largest UI scale and 21:9 with the build row, column and legend open, and Day and Night themes. Verify the "Overlays fit every supported window shape" and "Overlays follow the theme" scenarios and record contrast checks in the task notes.
  - Notes: MapOverlayTests checks 1280×720, 1440×1080, 2560×1080 and 1920×1080 at the largest UI scale with the build row, column and legend open (no overlap with Build, tiles, camera controls, money pill, speed controls or Main menu; inside the safe area) and writes Logs/map-overlays-1440x1080-130.png. Contrast (WCAG) from the tokens: legend text ink on surface-200 12.9:1 Day / 13.0:1 Night; legend title snow on dusk 12.5:1 / 9.4:1; label text ink on surface-100 13.7:1 / 14.9:1; active button on-brand on brand 6.4:1 / 6.4:1. Left for a human: look at the captured picture and the Night theme by eye.

## 3. Steepness overlay

- [x] 3.1 Implement the steepness overlay: classes on an 8 m grid with the slope creator's steepness window and limits plus a too-steep class over 38°, only inside the play area, recomputed in the edited rectangle after terrain edits (design §2). Verify with edit-mode tests on a synthetic height field: 8° → green, 16° → blue, 24° → red, 33° → black, 42° → too steep; a cell outside the play area has no class; a flatten in one rectangle reclassifies only that rectangle.
- [x] 3.2 Move `DrawSlopeOption` to `MapOverlayService.PushOverride("steepness")` / `PopOverride()` and remove `SteepnessOverlayView` (design §6). Verify with play-mode tests for the slope-creator scenarios "Overlay on open", "Previous overlay restored", "Nothing on before" and "Player picks another overlay while drawing", and that existing slope-creator tests pass.

## 4. Snow depth overlay

- [x] 4.1 Add `SnowDepthAtHeight` in `Simulation/Snow` (reuse #42's helper if it has landed) and the snow depth overlay (height-band classes, refresh when Top or Valley change by 1 cm, at most once a second) (design §4). Verify with edit-mode tests: Valley 64 / Top 114 cm gives 64 at village height, 114 at Top height, 89 halfway and 114 above Top; the "Deeper on top" and "Fresh snow" scenarios.
- [x] 4.2 Add slope labels with the snow base (#42) or the natural depth at the slope's lowest point, with the thin-snow icon below 30 cm. Verify with edit-mode tests for "Thin slope".

## 5. Guest density overlay

- [x] 5.1 Add the read-only `GuestDensityGrid` (25 m cells, counts visitors skiing, walking or queueing every 0.25 s real time, fixed arrays, no allocation) in `Simulation/Visitors`. Verify with edit-mode tests: 40 queued visitors at one base station land in that cell; riders and visitors in buildings count zero; a recount after visitors move updates the cells.
- [x] 5.2 Add the guest density overlay (3×3 smoothing, five bands, changed-cell uploads). Verify with play-mode tests for "Crowd at a lift" and "Riders not counted", and Profiler numbers with 500 visitors in the task notes.
  - Notes: Left for a human: Profiler numbers with 500 visitors on the reference laptop. By construction the recount is O(visitors) every 0.25 s on fixed arrays and only the 3 × 3 neighbourhoods of changed cells are reclassified.

## 6. Queue times overlay

- [x] 6.1 Add the queue times overlay reading `LiftQueueStats` from `game-play-lift-queues` (#40): one label per lift with "N min" or "Stopped", band icon and colour, tap to select; hide #40's wait badges while it is on; `IsAvailable` false without the statistics. Verify with edit-mode UI tests for "Short and long waits", "Open the lift from its label" and "Broken-down lift". If #40 has not landed, implement the overlay against an `ILiftWaitSource` and keep it unavailable, and note it here.
  - Notes: game-play-lift-queues (#40) has landed, so the overlay reads LiftQueueStats directly; IsAvailable is false without a game's statistics.

## 7. Locked areas overlay

- [x] 7.1 Add the locked areas overlay from the play area (revealed, locked, offered classes; area name labels at centroids; outline of the play-area edge; refresh on the reveal event). With `game-play-area-unlocks` (#36) present, mark the offered area "For sale" and open the expansion panel from its label. Verify with play-mode tests for "New game" and "Area revealed", and with #36 that tapping "For sale" opens the expansion panel.

## 8. Integration and docs

- [x] 8.1 Play the Game scene by touch alone with a resort of 500 visitors and 10 lifts: open the column, step through every overlay, collapse and close the legend, select a hotel and a lift with overlays on, draw a slope with guest density on, pause, then save and continue. Verify the "Overlays update live", "Overlays never need hover and keep selection working", "Overlay performance" and "The active overlay is not saved" scenarios, and record the frame times in the task notes.
  - Notes: Automated as MapOverlayTests.TouchOnly_StepThroughEveryOverlay_InABusyResort_AndRecordTheCost (500 visitors, 10 lifts, every control by touch, legend collapse and close, a lift selected with guest density on); DrawSlope with an overlay on, pausing and leaving the game are covered by the slope-creator and other MapOverlayTests. CPU cost per frame of service tick + labels in the editor (batch mode): steepness 0.001 ms, snow depth 0.000 ms, guest density 0.004 ms, queue times 0.004 ms (10 labels), locked areas 0.003 ms (5 labels). Left for a human: play the Game scene by touch on a device, and record the frame time and the terrain pass's GPU cost on the reference laptop at 1080p Medium (Profiler), which batch mode cannot measure.
- [x] 8.2 Update `docs/slopes.md` §7, `docs/lifts.md` §10 and `docs/game-plan.md` §14 to point to the `map-overlays` spec and say which overlays exist. Verify the links resolve and the text matches the spec.
  - Notes: The links point to `openspec/specs/map-overlays/spec.md`, as the other docs link accepted specs; that file appears when this change is archived and its specs synced (until then the spec is in this change's `specs/map-overlays/`).

## Workflow follow-up

- Coordinate with #44 (`game-play-avalanche-control`): its avalanche overlay can register as an `IMapOverlay` instead of its standalone toggle.
- Coordinate with #40, #36 and #42 on the interfaces read here (`LiftQueueStats`, `GameSession.PlayArea` and the offered area, the slope snow base).
- Archive the change after review and implementation, and sync the specs to `openspec/specs/`.
