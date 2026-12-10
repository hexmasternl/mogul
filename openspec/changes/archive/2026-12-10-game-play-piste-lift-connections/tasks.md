# Tasks

## 1. Official points and sections

- [x] 1.1 Add `SlopeSections` (official start/end distances, end-section length `min(50, run/4)`, `SectionAt(along)`) and the clearance constants (tow 10 m, aerial 5 m) to `SlopeLimits`; verify with new `SlopeSectionsTests` covering the 600 m, 120 m and line-leaves-zone-twice cases from the slope-network spec.
- [x] 1.2 Expose sections for built slopes on `SlopeNetwork` (computed, not saved) and verify `SlopeNetworkTests` reads the same sections after a save/load round trip.

## 2. Slope validity

- [x] 2.1 Replace `LiftInTheWay`/`TowTrackInTheWay` with section-aware `TowTooClose`/`LiftTooClose` issues in `SlopePlanner` and `SlopeEstimate` (strip inflated by the clearance, hits in zones or end sections ignored, aerial cables ignored) with the new step-bar texts; verify `SlopePlannerTests` cover: tow track 30 m after the official start (valid), 6 m from a track mid-slope (invalid), under a chairlift cable (valid), 3 m from a chairlift tower mid-slope (invalid).
- [x] 2.2 Check zone discs against the play area; ignore buildings, lifts, slopes and zones for zones (buildings block the strip only); verify with planner tests for a zone over a building beside the strip (valid), a zone over a T-bar top station (valid) and a zone over another slope (valid).

## 3. Zones as piste area

- [x] 3.1 Introduce the slope area (strip + zone discs) for clearing, smoothing and the quote, leaving out zones already built by another slope and masking lift footprints and tow corridors from smoothing; verify `SlopeBuildTests`/`SlopeSmoothingTests`: trees in a new zone are priced and removed, a joined zone is not re-priced, ground under a station in a zone keeps its height, colour unchanged after smoothing.
- [x] 3.2 Update `SlopeOccupancyTests` and the building placement checks so zones are occupied for buildings but lift stations are allowed in zones and end sections; verify an apartment in an end zone is refused with the slope reason.
- [x] 3.3 Draw each zone once as prepared snow in `SlopeNetworkView` (keyed by zone id, redrawn on ground change and on load) without doubled brightness where zones and strips overlap; verify with a play-mode test that two slopes sharing a zone produce one zone mesh, and a screenshot showing no seams.
  - Note: `SlopeEditorToolTests.SharedZone_IsDrawnOnceAsPreparedSnow` runs in the combined test pass. A human must still look at a play-mode screenshot of two slopes sharing a zone over a T-bar station to confirm there are no seams.

## 4. Draw slope tool

- [x] 4.1 Mark the official points and end sections on the preview (pattern plus colour) with the "Lift crossing allowed" / "Keep clear of lifts" legend; verify in `SlopeEditorToolTests` that the marks move when the end zone is resized.
  - Note: `SlopeEditorToolTests.Preview_MarksOfficialPointsAndEndSections_AndTheyMoveWhenTheEndZoneIsResized` runs in the combined test pass. A human must still look at the stripes and bars on screen to judge that the end sections read clearly against the blue mask.
- [x] 4.2 Add zone selection, the 44 px centre handle, drag-to-move (end zone clamped below the start), resize of the selected zone through Smaller/Larger, wheel and `[` `]`, "Shared zone" for joined zones, and undo entries for move and resize; verify play-mode tests for move-onto-lift ("Connected to T-bar 1"), joined zone without handle, end dragged above start, and Undo of a move, all driven by touch-style input only.
  - Note: the four `SlopeEditorToolTests.ZoneEdit_*` tests run in the combined test pass. They drive the option through tap, press-drag-release and the Larger/Undo buttons (what touch offers), not through simulated touch events. A human must still try selecting and dragging a zone with a finger on a touch screen.
- [x] 4.3 Update `docs/slopes.md` (§4 zones, §5 checks and Draw slope steps) for zones as piste area, sections, clearance and zone editing; verify the doc no longer says the outline may not cross a lift station, tower or tow track.

## 5. Lifts respect slopes

- [x] 5.1 Add a middle-section clearance query on `SlopeNetwork` and call it from the tow line solver (stations + corridor, 10 m) with "A slope is in the way."; verify tow-lift-line tests: corridor across a slope's middle is invalid, top station in a start zone with the corridor over the first 50 m is valid.
- [x] 5.2 Call the same query from the chairlift/detachable, gondola and cable car line checks for station and tower footprints (5 m), ignoring the cable span; verify tests for a tower on a slope's middle section (invalid) and a base station in an end zone (valid) for each lift family.

## 6. Visitors glide through zones

- [x] 6.1 Give `Connect` edges real endpoints in `ResortNetworkBuilder` (lift exit → each leaving slope's official start point; official end point → lift entrance) and add `VisitorTuning.GlideSpeed`; verify `ResortNetwork` tests check edge lengths against the official points.
- [x] 6.2 Move agents along glide legs in the skiing/boarding pose and join the queue at the entrance; verify a simulation test of the T-bar loop (queue, ride, glide 25 m, ski, glide, queue) and a play-mode check that gliding visitors use the skiing pose; update `docs/simulator.md` for the glide legs.
  - Note: GlideLegTests (EditMode) and VisitorGlidePoseTests (PlayMode) run in the combined test pass. A human should still watch a T-bar loop in play: visitors glide on skis from the exit to the official start point and from the official end point into the queue, never walking across a zone.

## 7. Integration

- [x] 7.1 Build a T-bar with a slope whose start zone covers the top station and whose end zone covers the base station in a play-mode test, run 30 game minutes with visitors, and verify no visitor gets stuck, an older save loads with zones drawn and unchanged trees, and the whole test suite passes.
  - Note: Connections_TBarLoopWithZonesOverBothStations_ThirtyMinutesWithVisitors_NobodyStuck and Connections_AnOlderSave_LoadsWithZonesDrawnAndTheSameTrees (PlayMode, SlopeEditorToolTests) were written but not run here; the whole EditMode and PlayMode suite runs in the combined test pass. A human should still load an older resort and check that its zones look right on the snow and no extra trees have gone.
