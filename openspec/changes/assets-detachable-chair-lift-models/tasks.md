# Tasks

## 1. Shared lift core

- [ ] 1.1 Check which of `assets-tow-lifts` and `assets-chair-lift-elements` are implemented; if `Mogul.Simulation/Lifts/Cable/` (`CableLoopPath`, `CableDrive`, `CarrierRing`), `CarrierLiftFigures` and `GameSession`/`SimulationRunner` are missing, create them exactly as the fixed-grip design §2 and §4 describe; verify with the edit-mode tests that design lists for them (loop ≈ 2L + πD, ramp ≤ 0.5 m/s², `floor(loop / nominal)` carriers, 30 vs 144 Hz same step count) and that any existing tow or fixed-grip tests still pass
- [ ] 1.2 Add the shared `CableLiftLine` record (type id, base and top ground, towers with distance, height, head; height range from the catalogue) or adopt the fixed-grip `ChairLiftLine` as it (design §3); verify with edit-mode tests that heights outside a type's range are refused and that existing fixed-grip line tests still pass

## 2. Catalogue

- [ ] 2.1 Add `DetachableLiftType` and `DetachableLiftCatalogue` in `Mogul.Simulation/Lifts/Detachable/` with Quad, Six, Eight, pinned ids `lift.detachable.quad/six/eight`, speeds, station factor 0.2, spacings, gauges, limits, comfort 60 / 80 and covered exposure 0.3 (design §1); verify with edit-mode tests: exactly three types, ids match, every spec table value, every detachable max above every fixed-grip and tow max and below 6 m/s
- [ ] 2.2 Add `DetachableLiftFigures` on `CarrierLiftFigures` (length, rise, gradients, towers, chairs, capacity, ride time from the track, covers); verify with edit-mode tests: intervals 6.0 / 7.2 / 8.0 s and capacities 2,400 / 3,000 / 3,600 p/h at 5.0 m/s, Six at 3.0 m/s → 1,800 p/h with 36 m spacing, 1,500 m Six ride time 305.6 s at 5.0 and 611.2 s at 2.5, two computations of one line equal
- [ ] 2.3 Update `docs/lifts.md` §2 detachable row and description and §3 station speed (design §9); verify the table renders and its values agree with the catalogue tests

## 3. Track, running lift and poses

- [ ] 3.1 Add `DetachableTrack`: carrier path with the terminal rail (slow zone 0–4 m, ramp 4–16 m, turnaround at gauge / 2), speed factor profile and the monotonic `x(u)` table at 0.05 m (design §2); verify with edit-mode tests: rail meets the cable at attach/detach within 1 mm, position and speed continuous there, max deceleration ≤ 1.0 m/s² at 5.0 m/s, slow-zone speed 1.0 m/s at 5.0 and 0.6 m/s at 3.0, virtual loop of a 1,000 m Quad ≈ 2,184 m, `x(u)` strictly increasing
- [ ] 3.2 Add `DetachableLift`, `DetachableLiftState` and `DetachableLiftSystem` (drive clamp 1.0–5.0, chairs in `u`, `SetRiders` with `wantsCover`, riders cleared at unload) (design §4); verify with edit-mode tests: 1,000 m Quad → 72 chairs ≈ 30.3 m apart on the cable and ≈ 6 m in the slow zone, equal intervals at the load line, no chair overtakes in 10 minutes with random speed changes, Quad wheel ≈ 17.1 rpm, new lift at 5.0, set 7.0 → 5.0 and 0.5 → 1.0, stop from 5.0 takes ≥ 10 s with station chairs stopping together, restart from where they stood, `SetRiders` refused on the down side, 30 vs 144 Hz → same positions within 1 cm
- [ ] 3.3 Add derived bar and cover poses, `SetCovers`, `Comfort` and `ExposureOf` (design §4); verify with edit-mode tests: empty chair bar up everywhere, riders → bar down load + 10 m to unload − 30 m, cover closed load + 20 m to unload − 40 m when wanted and open when not, empty covered chairs closed on the down side and open in the base terminal, no cover poses without covers, fitting covers mid-ride keeps riders' covers open until unload, comfort 60 → 80 → 60, exposure 0.3 only under a closed cover

## 4. Blender kit

- [ ] 4.1 Build the shared terminal pieces in `art/blender/lifts/detachable/detachable_lifts.blend` (LFS) through the Blender MCP server with saved `build_*.py` scripts using `mogul_blender.py`: platform, operator cabin, machine room with motor and gearbox, tensioning carriage, loading zone with load line and fences, unloading ramp (design §6); verify with `look` renders at close range and a script report of triangle counts
- [ ] 4.2 Build `Terminal_{Type}` for Quad, Six, Eight (frame, rail U with 16 m straights and turnaround at gauge / 2, conveyor tyres every 1.2 m, separate bullwheel, roof over the whole rail) and assemble base and top terminals; verify the report: bullwheel 5.6 / 6.2 / 6.8 m ±1 cm, rail on the cable line at attach/detach ±1 cm, seat of a chair in the slow zone 0.45–0.55 m above the loading zone, terminals ≤ 9,000 triangles
- [ ] 4.3 Build the towers: reuse or create `Tower_Foundation` and `Tower_MastSegment` per the fixed-grip kit, add `Tower_MastSegment_L` and `Tower_Head_{Type}_{Support|Compression}`; verify with a `look` render of 6 m and 25 m towers side by side and the report: sheaves at ±gauge / 2, a 25 m tower ≤ 1,100 triangles
- [ ] 4.4 Build the six chair poses per type with sitting-point empties, the cover as its own submesh (design §6); verify the report: seat widths in the spec ranges, 4 / 6 / 8 sitting points, grip-to-seat 2.9 m, open ≤ 290 / 360 / 430 and covered ≤ 400 / 500 / 610 triangles, passing covered chairs ≥ 1.5 m apart at each gauge, sitting points visible through a closed cover in a `look` render
- [ ] 4.5 Make LOD1 for every part, add missing palette swatches (detachable steel, seat padding, conveyor tyre, terminal cladding), create `MogulCoverGlass.mat` and note it in `mogul_blender.py`'s conventions; verify the report shows every LOD1 ≤ 30% of LOD0 and only palette, `SnowLit`, cable and cover materials are used
- [ ] 4.6 Show the user `look` renders of each type's base and top terminal, a tower pair and the chairs in every pose, close up and from the default game camera angle, next to a fixed-grip station if one exists; verify the user approves (terminals told apart, seat count readable, covers recognisable) before export
- [ ] 4.7 Export `Detachable_{Part}.fbx` to `game/Assets/Mogul/Content/Models/Lifts/Detachable/` with the design §6 pivots, create prefabs and the `DetachableLiftModelInfo` asset; verify with editor asset tests: every part and pose per type exists, bullwheel = gauge ±1 cm, rail meets the cable line, sitting points per type, per-part and per-LOD triangle caps from the models spec, allowed materials only, FBX files in LFS

## 5. Presentation

- [ ] 5.1 Add `DetachableLiftView` terminals and towers: prefabs at the line ends, bullwheels turning by `offset / radius`, conveyor tread UV scrolling with line speed, towers merged per LOD (design §7); verify with play-mode tests: a Quad at 5.0 m/s turns its wheels ≈ 17.1 rpm up-side-uphill, every tower head at its tower height, roofs on `Mogul/SnowLit` collect snow in the snow test setup
- [ ] 5.2 Add the cable with the shared ribbon builder and `Mogul/Cable`; verify with a play-mode test that the cable is one closed loop through every sheave and wheel, and a screenshot from the default camera distance shows an unbroken line
- [ ] 5.3 Draw chairs with `Graphics.RenderMeshInstanced` in pose × LOD buckets, cover submesh in the transparent queue, matrices from `x(u)` with plumb hang and travel yaw in a Burst job; verify with play-mode tests: seat level on a 40° span, chairs face the new direction after each turnaround, one draw call per non-empty bucket, bar and cover poses match `DetachableLiftSystem`
- [ ] 5.4 Add the per-lift swing with the rail blend weight (design §5); verify with a play-mode test: on stop from 5.0 m/s chairs on the cable swing forward, never beyond 10°, are still within 10 s after standstill, chairs on the rail do not swing, and grip positions equal the simulation positions throughout

## 6. Sandbox and integration

- [ ] 6.1 Create `DetachableLiftSandbox.unity` with a base-map slice, dev free camera, three `DetachableLiftLineAsset`s (Quad ~1,000 m, covered Six ~1,500 m with a compression tower over a dip, Eight ~3,000 m) and the 44 px dev panel (Start, Stop, speed − / +, seat riders with and without cover, covers on/off) (design §8); verify with an edit-mode test that every chair seat on each line is ≥ 1 m above the terrain outside the terminals and no head-vs-bend flag is raised
- [ ] 6.2 Integration check in the sandbox: all three lifts with terminals, towers, cable and chairs; covered 3,000 m Eight ≤ 160,000 triangles at full detail; chairs and covers within the 2 ms carrier budget in a profiler capture; the dev panel works by mouse and simulated touch; covers toggle on a running lift; verify with a play-mode test plus a profiler capture attached to the review
- [ ] 6.3 Review the sandbox with the user from the default camera distance (detachable vs fixed-grip, base vs top, Quad/Six/Eight, covered vs open, chairs slowing in the terminals) and apply their feedback; verify the user signs off

## Workflow follow-up

- Archive the change after the user signs off on the sandbox review.
