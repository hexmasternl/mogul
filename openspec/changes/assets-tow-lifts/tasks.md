# Tasks

## 1. Catalogue and docs

- [x] 1.1 Add `TowLiftType`, `TowLiftCatalogue` (ids `lift.tow.button`, `lift.tow.tbar`) and `TowLiftFigures` in `Mogul.Simulation/Lifts/Tow/` (design §1); verify with edit-mode tests: exactly two types with the spec table values, pinned ids, capacity 643 p/h (Button, 2.5 m/s) and 1,080 p/h (T-bar, 3.0 m/s), 540 p/h at 1.5 m/s, ride time 120 s for 300 m at 2.5 m/s, and the assembly-boundary test still passes
- [x] 1.2 Update `docs/lifts.md` §2 and §4, `docs/game-plan.md` §5–6 and the lift-building rule in `CLAUDE.md` (design §9: Button lift and T-bar names, automatic poles about every 30 m, player places only the two stations, 3.5–8 m cable clearance, corridor); verify the tables render and the docs link to this change's specs

## 2. Line solver

- [x] 2.1 Add `ITowTerrain` (adapter over `HeightField` + `MapCover` + removed trees) and `ILiftOccupancy`, plus synthetic test implementations (planes, humps, dips, ridges, steps, obstacles); verify the adapter returns the same altitudes as `HeightField.AltitudeAt` on the committed map at 100 sample points
- [x] 2.2 Implement the line frame, footprints, even pole spacing and the pole-height dynamic programme with sag, 3.5–8 m clearance and 15° bend limit, plus span splitting down to 15 m (design §2–3); verify with edit-mode tests: 300 m even slope → 9 poles 30 m apart at ~6 m; 50 m → 1 pole mid-line; hump → an inserted pole and valid; dip → clearance stays ≤ 8 m; sharp ridge → `CableClearance` issue at the ridge; identical results on repeated calls
- [x] 2.3 Implement the checks in priority order (map, uphill, length, gradient, downhill, station ground, cable, obstacles, other lifts), the base-only check with the 6 m circle, and the cleared-tree list (design §3); verify with edit-mode tests for every spec scenario in `tow-lift-line` (34° step, 620 m Button invalid but valid as T-bar, top lower, 20° base, shack, rock, road blocking, walking path allowed, crossing a registered lift, forest clears only trees in the corridor, too long + too steep → length first)
  - Decisions (self-reviewed, no reviewer available): (a) the station ground limit is 16° (design said 12°), because the spec's valid scenario puts a Button lift on an even 15° slope while 18° and 20° must fail; the 1.5 m height limit is measured against a best-fit plane, so an even slope is not counted as uneven. (b) A hump that needs an extra pole under the spec's figures (3.5–8 m clearance, 30 m spans) always has flanks steeper than 30° or falling more than 5°, so the hump test asserts the inserted pole and a clear cable, not a valid plan. (c) Span splits are measured along the ground (3D); otherwise a 30 m span on a slope is never long enough to split into two 15 m halves. A split is also tried on the worst span when every span works alone but not together.
- [x] 2.4 Add `TowLineIssueText` with the exact reason texts from the spec; verify with edit-mode tests that each issue kind formats to its spec text with the actual and limit values
  - Note: the spec quotes "The ground is too uneven for the cable" without a full stop; every other reason is a sentence, so the text ends with one. Values that would round to the limit (500.4 m vs 500 m) keep one decimal.
- [x] 2.5 Add a performance test solving a 1,500 m line on the committed map 200 times; verify the mean is under 2 ms per call in the editor

## 3. Cable path and running lift

  - Result: 1.30 ms per solve for a 1,500 m T-bar line on the base map (50 poles), down from 30 ms. Changes: obstacle queries in 32 m pieces instead of the whole corridor's bounding box, a coarse 8 m road pass, span costs in closed form (sorted w and prefix sums per height difference), angles per height difference, span tables kept across splits, an early-out Viterbi with flat arrays, and an allocation-free clearance pass.
- [x] 3.1 Implement `TowCablePath` (up side, top wheel arc, down side, base wheel arc, sag, 0.5 m arc-length samples, `Evaluate(s)`) (design §4); verify with edit-mode tests: closed loop, length within 1% of 2L + πD on an even slope, up side at +gauge/2 and down at −gauge/2, path passes every pole's sheave points within 1 cm
- [x] 3.2 Add `TowLift`, `TowLiftState`, `TowLiftSystem.Step` and `LiftRegistry` (design §5); verify with edit-mode tests: 300 m Button → 43 carriers ~14.1 m apart, actual spacing never below nominal and < 15% above on a sweep of valid lengths, speed clamped to [0.5, max], stop from 3.0 m/s takes ≥ 6 s, restart continues from the stopped offset, ridden flag cleared at the top wheel, wheel angle rate 19.1 rpm at 2.5 m/s, and 60 s run with frame times split as 30 Hz and 144 Hz gives carrier positions equal within 1 cm
- [x] 3.3 Add `BuildTowLiftCommand` and the `TreesCleared` event; if no game session exists yet, add the minimal `GameSession` + `SimulationRunner` from design §5; verify with edit-mode tests that a valid command adds one lift and raises the cleared tree indices, an invalid one changes nothing, and a second lift crossing the first is refused

## 4. Blender models

- [ ] 4.1 Build the Button lift kit in `art/blender/lifts/tow/tow_lifts.blend` through the Blender MCP server with saved `build_*.py` scripts: base and top stations (bullwheel 2.5 m at 4.5 m, electric motor and gearbox, frame, hut, loading area on the base), pole `Foundation`/`Mast`/`Head`, carrier empty and ridden poses (design §6); verify with `look` renders of each part at close range and a Blender report of dimensions (wheel = gauge ±1 cm, sheaves at ±1.25 m, disc 0.25–0.35 m) and triangle counts within the design targets
- [ ] 4.2 Build the T-bar kit the same way (bullwheel 3.2 m, sheaves ±1.6 m, anchor bar 0.9–1.1 m with two seat pads), and add missing palette swatches to `MogulPalette.png`; verify with the same Blender report and a side-by-side `look` render of both base stations showing they can be told apart
- [ ] 4.3 Make LOD1 for every part; verify the Blender report shows each LOD1 ≤ 30% of its LOD0
- [ ] 4.4 Assemble a 300 m Button lift and a 900 m T-bar on a sample slope in Blender and show the user `look` renders from the default game camera angle and close up; apply their feedback; verify the user approves before export
- [ ] 4.5 Export `TowLift_{Type}_{Part}.fbx` to `game/Assets/Mogul/Content/Models/Lifts/Tow/` with the pivots from design §6 and create the prefabs; verify with editor tests: every part per type exists with LOD0/LOD1, bullwheel diameter = gauge, `Head` sheaves at ±gauge/2, per-part budgets (station ≤ 4,000, pole ≤ 600, carrier ≤ 150), only palette, `Mogul/SnowLit` and cable materials, and the FBX/blend files are stored in LFS

## 5. Presentation

- [ ] 5.1 Implement `TowLiftView` for stations and poles (merged pole mesh per LOD, scaled mast) and the turning bullwheels (design §7); verify with a play-mode test that a built lift has two stations and one pole mesh at the plan positions and heights within 1 cm, and that the wheels' angle follows the cable offset
- [ ] 5.2 Add the `Mogul/Cable` shader and the generated cable ribbon mesh along `TowCablePath`; verify with a play-mode test that the mesh is one closed loop with one draw call, and a review screenshot at the default camera distance showing an unbroken cable
- [ ] 5.3 Draw carriers with `RenderMeshInstanced` in two LOD buckets, empty/ridden poses, hanger stretch to ground clearance (design §6–7); verify with play-mode tests that instance count equals the carrier count, a ridden carrier's disc or bar is 0.6–0.9 m above the ground on the up side, carriers use at most one draw call per LOD bucket and pose, and the 1,500 m T-bar total stays ≤ 60,000 triangles at full detail
- [ ] 5.4 Remove cleared trees on `TreesCleared` through the terrain cover presenter, checking that tree instance order matches `MapCover.Trees` (add an index map if not); verify with a play-mode test on the committed map that exactly the listed trees disappear
- [ ] 5.5 Add preview mode (ghost material, invalid tint, cleared-tree rings, warning icons at issue positions); verify with a play-mode test that a preview adds no lift to `LiftRegistry`, removes no trees, and that disposing it leaves no objects behind

## 6. Build tool and UI

- [ ] 6.1 Add the `IBuildTool` hook (or use the one from `game-player-hud` if it exists) and register `TowLiftBuildTool` as the Lifts tool; verify with a play-mode test that choosing Lifts starts the tool and the Build button hides, and ending it brings the Build button back
- [ ] 6.2 Build `TowLiftTypePicker.uxml` and `BuildStepBar.uxml` with UI tokens (cards with icon, name, riders, capacity, length range; title, figures, issue icon + reason, Back / Confirm / Cancel, ≥ 44 px, safe-area anchored); verify with UI tests that every control is focusable, reachable by tap, and that Confirm is disabled with the reason shown when the plan is invalid
- [ ] 6.3 Implement step 1 (tap to move, drag on the preview to move, other drags left to the camera, uphill default yaw, base-only checks); verify with play-mode input tests: tapping a gentle slope gives a valid uphill-facing preview with Confirm enabled, tapping a 20° bank shows "Ground too steep for the base station." with Confirm disabled
- [ ] 6.4 Implement step 2 (live solve debounced by 0.5 m, preview view, figures, Back keeps the base, Confirm sends `BuildTowLiftCommand`, Cancel disposes) and keyboard Submit/Cancel mapping; verify with play-mode input tests: moving the top updates poles and figures, a 34° step shows the spec reason and disables Confirm, Back returns to step 1 with the base in place, Escape in step 2 goes back, Confirm builds a running lift with trees removed, Cancel after placing both stations through forest leaves every tree and no lift

## 7. Integration check

- [ ] 7.1 Build `TowLiftSandbox.unity` (the committed map, a development free camera, the build menu and tool, a snowfall toggle); verify in a review session with the user that a Button lift and a T-bar can be built by touch-style taps alone, moving the camera up the hill between steps, that the lifts run, hut roofs collect snow, and the types and base/top stations can be told apart
- [ ] 7.2 Measure on the committed map: try 200 random base/top pairs within the type length ranges on mountain slopes ≤ 25° and record the share rejected for "too uneven"; verify the share is reported to the user, and if it is above 20%, agree with them whether to tune the clearance or height constants before archive
- [ ] 7.3 Place 10 T-bars of 1,500 m and 10 Button lifts of 500 m running in a profiling scene; verify on the Medium quality tier that carrier rendering stays within the 2 ms visitor-and-carrier budget and lift simulation steps within 0.2 ms (engine.md §10)

## Workflow follow-up

- Follow up with riders, queues, boarding and falling off (visitors change), using the ridden flags and carrier slots.
- Follow up with lift economy (build cost per station and metre, tree clearing cost, upkeep), construction time, opening hours, wind closures, the snow-on-track check, research locks for the T-bar, and the lift details panel.
- Follow up with the camera rig so the tool can be used in the Game scene without the development camera.
- Archive this change after review, and sync `tow-lift-catalogue`, `tow-lift-line`, `tow-lift-models`, `tow-lift-operation` and `tow-lift-build-tool` into `openspec/specs/`.
