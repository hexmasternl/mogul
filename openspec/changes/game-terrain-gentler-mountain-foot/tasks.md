# Tasks

## 1. Measure the current map

- [x] 1.1 Add `MapAudit.CheckBuildableStartArea` (share of the start area at 30° or flatter, largest 8-connected patch steeper than 35°, both printed in the report) and run it on the committed base map. Record the before values in `design.md` D4, and adjust the targets in the spec delta if 85% / 2,500 m² turn out unreachable without touching the upper mountain. Verify with an EditMode test that runs the check on a small synthetic height field with a known steep patch.
  - Notes: check in `MapAudit.StartArea.cs`, part of `RunLandform` (11 checks). Before: 84.3% at ≤ 30°, largest steep patch 157,072 m² (one band across the start area at z 1024–1264). Targets kept. Batch helpers `BaseMapGeneratorWindow.AuditCommittedFromCommandLine` and `TuneFromCommandLine` (coarse generate with `-set Field=Value` overrides) log the report and a start-area steepness sketch. Test: `MapAuditLandformTests.BuildableStartArea` (full test run in final session pass).

## 2. Foot reshaping in the generator

- [x] 2.1 Add the foot-reshaping settings to `BaseMapSettings` (band x range and side blend, `FootTopZ`, `FootTopBlend`, `FootValleyShift` up to 80 m, `FootTargetGradeDegrees`, detail amplitude) with defaults that make the step a no-op, and bump `GeneratorVersion` to 2. Verify with a test that the default settings give the same heights as before (coarse spacing, within 1 cm).
  - Notes: `FootMinX`/`FootMaxX` (1448–2648), `FootSideBlend`, `FootTopZ` (0 = off), `FootTopBlend`, `FootValleyShift` (0), `FootTargetGradeDegrees`, `FootJoinBlend`, `FootDetailAmplitude` (0) and `FootDetailWavelength`. `GeneratorVersion` 2. Test `FootReshapingTests.ReshapingOff_DefaultSettingsGiveTheVersionOneHeights` compares 81 heights (9 × 9 grid, 8 m map) with values captured from generator version 1 before any change. The committed map fails its settings-hash and version checks until it is regenerated in 3.2.
- [x] 2.2 Add the valley edge shift across the start area to `MapRegions.ValleyEdgeZ`, eased in and out over the side blend. Verify with tests that the edge is unchanged outside the start area plus blend and shifted by `FootValleyShift` at its centre.
  - Notes: `ValleyEdgeZ` = `BaseValleyEdgeZ` − `FootShift(x)`, with `FootWeight(x)` easing over `FootSideBlend` (smoothstep). Decision: `LandformPasses.Shape` now uses `DistanceAboveBaseValleyEdge` (the unshifted edge), because the apron ramp, rolling noise and side-ridge gate of the shape pass all depend on the edge and would otherwise change the whole column, including the upper mountain. Valley/apron levelling, classification, splat and snow use the shifted edge. Tests `FootReshapingTests.ValleyEdge_ShiftsSouthAcrossTheStartAreaOnly` and the version 1 heights test pass.
- [ ] 2.3 Add `LandformPasses.MountainFoot` after `NormaliseSummit` and before `ValleyAndApron` (design D1), with its own seeded noise stream. Verify with tests for the `base-terrain` scenarios *Upper mountain unchanged* and *Reshaping off*, and that the same settings give the same map twice.

## 3. Tune and regenerate

- [ ] 3.1 Tune the shipped settings asset (band top just above the two rock areas, valley shift, target grade) until the full audit passes at coarse spacing: Buildable start area plus every existing `base-terrain` check (valley flat and empty, apron, steepness mix, steeper up high, cliff drop, easy corridor, cover checks). Verify by running the audit tests.
- [ ] 3.2 Regenerate the base map at full resolution with the Base Map Generator window and commit the regenerated assets (heights, splat, objects, definition). Record the after values of the Buildable start area check next to the before values in `design.md`. Verify with the base terrain EditMode tests on the committed map and `BaseMapGameTests`.
- [ ] 3.3 Find and update tests and tuning with fixed positions or heights in the start area (tutorial, tow lift, slope, parking and road tests). If `game-play-main-road-cars` has landed, run its main road route test against the new map and pick the route again where it fails. Verify with a full compile and the EditMode and PlayMode test runs.

## 4. Saves and documentation

- [ ] 4.1 Check that a save made on the old map is refused on load with "it was made for a different map", and that new games save and load on the new map. Note in the change's design (D5) and in the archive commit that older saves no longer load. Verify with a PlayMode or EditMode test that loads a save carrying the old heights CRC.
