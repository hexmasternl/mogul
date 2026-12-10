# Tasks

## 1. Slope snow material

- [x] 1.1 Create the `MogulSlopeSnow` material on `Mogul/SnowLit` (opaque, Fixed Coverage 1, base snow 1, no emission, receives shadows) and wire it through `TerrainEditorTool` into `SlopeNetworkView.Ensure` in place of `MogulGraded`. Remove the `PreparedSnow` colour and property block. Verify the project compiles and that `SlopeEditorToolTests.SharedZone_IsDrawnOnceAsPreparedSnow` (renamed if needed) passes with the new material.
  - Note: `MogulSlopeSnow` uses a new hand-written `Mogul/SlopeSnow` shader (design §1 "equivalent" path) instead of `Mogul/SnowLit`: it calls `MogulSnowAlbedo` and URP `UniversalFragmentPBR` (smoothness 0.5, metallic 0 like `Mogul/Terrain`) at full cover, and keeps `_BaseMap` so the groomer-visuals corduroy/mogul textures still show (SnowLit fixed coverage would discard them). The material lives in `Content/Resources` so `SlopeNetworkView` can load it when `TerrainEditorTool._slopeSnow` is unset in the saved scene.
- [x] 1.2 Give strip and zone meshes ground normals from the height field in `SlopeMeshes.Ribbon` and `SlopeMeshes.GroundDisc`, and add a small depth offset so there is no lighter band at grazing angles. Verify with an edit-mode test that a strip vertex's normal equals the height-field normal at that point, including on a 38° face.
  - Note: normals use central differences over one height-field cell (`SlopeMeshes.GroundNormal`), as Unity terrain does. The depth offset is `Offset -1, -1` in all `Mogul/SlopeSnow` passes (added with 1.1). Tests: `SlopeLookTests`.
- [x] 1.3 Add a play-mode test that renders a slope across a sunlit south face and a shaded north face at noon and at night (sun below −6°), and checks that slope pixels and fully snow-covered terrain pixels beside them are within a small colour tolerance, and that the slope over patchy valley ground shows snow over the bare patches. Attach screenshots (day, dusk, night) to the task notes for a human look.
  - Note: `SlopeSnowLookTests` builds a slope in the real Game scene, renders it from above with the daylight presenter pinned to 15 January 12:30, 17:00 and 22:00, and compares strip pixels with snowy terrain 6 m beside the strip (median colour difference by day, no brighter at night); a bare snow mask checks full cover over bare ground. Pictures go to `Builds/TestResults/slope-snow-{day,dusk,night,bare-ground}.png` (not committed; regenerate by running the test). The slope smoothness is the snow terrain layer's 0.35, since `Mogul/Terrain` takes smoothness from its layers.
- [x] 1.4 Update `docs/slopes.md` (zones-are-piste section, plus a short "How a built slope looks" note) to say slopes share the terrain snow look and darken at night. Verify that the doc no longer says "white".

## 2. Marker placement

- [x] 2.1 Add `SlopeMarkers` in `Simulation/Slopes` with the tunables (spacing 50 m, edge offset 1 m, pole height 2 m, disc 0.6 m) and `Place(slope, sections, field)`, which returns pole pairs between the official start and end points on the ground. Verify with `SlopeMarkersTests`: a 600 m run gives pairs about every 50 m from start to end, a 30 m run gives one pair, no pole lies inside a start or end zone (including a shared zone), and each pole is `HalfWidth + 1 m` from the centre line.
  - Note: `SlopeMarkers.Place(network, slope, field)` keeps poles out of every zone of the network (0.5 m margin), not only the slope's own two, so a slope passing another zone gets no pole in it either. The pairs are spread evenly over the stretch where both poles stand clear of zones, about 50 m apart.

## 3. Marker rendering

- [ ] 3.1 Add the digit atlas texture and an instancing-enabled lit marker shader or material that shows a per-instance number of up to three digits on both faces of the disc, coloured per instance. Verify that it compiles and that an edit-mode test maps numbers 1, 12 and 123 to the right atlas cells.
- [ ] 3.2 Add `SlopeMarkerView` (per slope id: matrices, colour from `SlopePreviewView.PisteTint`, number = `Slope.Id`) drawing poles and discs with `Graphics.RenderMeshInstanced`, with no colliders and on the Ignore Raycast layer. Verify with a play-mode test that a built red slope has poles in red showing its number, and that a tap on a pole in front of a lift station selects the station.
- [ ] 3.3 Call `SlopeMarkerView.Set(slope)` from `SlopeNetworkView` wherever a slope is drawn (built, attach or load, terrain edited), and add `SlopeNetworkView.Remove(slopeId)`, which removes the strip and the markers. Verify with play-mode tests: reshaping ground turns a blue slope red and its markers follow, a save and load brings back two slopes' markers, and `Remove` leaves no poles.
- [ ] 3.4 Document the marker poles in `docs/slopes.md` (where they stand, number, colour, no poles in zones) and mention the `Remove` hook for slope demolition in the `game-play-demolish-move-structures` notes, if that change is still open when this one is applied. Verify that the doc section exists.

## 4. Integration

- [ ] 4.1 In play mode, build a T-bar with two slopes sharing an end zone, run from noon to night at Fastest speed, and check that the frame time stays within budget with markers on and that no slope looks brighter than the snow beside it. Attach screenshots for a human look and run the whole test suite.
