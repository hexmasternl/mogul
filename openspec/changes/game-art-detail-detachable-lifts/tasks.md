## 1. Preparation

- [x] 1.1 Check that `game-art-detail-foundation` (shared `detail_kit.py`, finish step, AO bake, detail material variants, review set) and `game-art-detail-chair-lifts` (detailed tower parts and shared station parts) are applied; stop if not
- [x] 1.2 Run `DetachableLiftSandboxReview` with a 3,000 m covered Eight on the current models and record frame time, draw calls and triangles to `Builds/TestResults/` as the baseline

## 2. Detachable script on the shared kit

- [x] 2.1 Move `detach_kit.py` onto `detail_kit` parts and the chair-lift tower and station builders, keeping every part name, the `SitPoint_n` empties and the `COVER` submesh of `build_detachable.py`
- [x] 2.2 Terminal shell: concrete base with plinth and steps, chamfered steel frame, `metal` cladding with panel seams, one curved lofted roof with fascia over the whole rail, cladding skirt that leaves the rail and conveyor tyres visible underneath; bullwheel housed but visible
- [x] 2.3 Base terminal: glazed operator cabin facing the loading zone with door and door light, machine room, loading zone with load line, maze barriers, ramp railings, lift sign with number plate, garage door in the back wall
- [x] 2.4 Top terminal: glazed operator cabin facing the unloading ramp, tensioning carriage, unloading ramp with railings, lift sign, garage door
- [x] 2.5 Towers: heavier version of the chair-lift mast, ladder, work platform and sheave trains (6–8 wheels per train) at the type's gauge; support and compression heads; the mast segment still covers 6–25 m with equal rung spacing
- [x] 2.6 Chairs for all three types and six poses: grip with running wheels, hanger, seat and backrest cushions per place, armrests, padded restraint bar with footrest; cover hood in a steel frame (edge tubes and two ribs) that moves with the hood
- [x] 2.7 Heavy snow cap objects per terminal: curved roof cap with drooping lip, cabin roof cap, snow rolls on railings and maze barriers, icicles under the cabin eaves; no banks; LOD1 cap as one loft
- [x] 2.8 LOD1 for every part (shells, mast plus crossarm, chairs as seat plus hanger with the cover shape; no bevels below 5 cm, no props)
- [x] 2.9 Window seed 0 on cabin glazing and the door light glass; finish and AO bake every part and LOD through the foundation's pipeline

## 3. Budgets, review and export

- [x] 3.1 Update the script's caps to terminal 18,000, tower 1,800, chairs 600 / 700 / 800 open and 800 / 900 / 1,000 covered, LOD1 30 %; trim in the design's order until the report is OK for every type
- [x] 3.2 Darken `MogulCoverGlass` to a smoked tint (Blender stand-in and Unity material) and check riders stay visible through a closed cover
- [x] 3.3 Render the review set per type (close old and new, bare and Heavy, front and back, towers at 6 and 25 m, every chair pose, game camera 40 / 150 / 350 m with true-pixel crop, night at 21:00, 512 thumbnail) and check every detachable-lift-models must-have
- [x] 3.4 Export all detachable FBX files over the existing ones and confirm both UV sets, the `AO` colour and the cover submesh survive the import

## 4. Unity

- [x] 4.1 Re-run `DetachableLiftPrefabBuilder` with the detail material variants; keep the snow-collecting roof and the cover material
- [x] 4.2 Hook the terminal snow cap objects up to the building snow-level switch (only if the lift presenter does not use it yet)
- [x] 4.3 Re-render the detachable build thumbnails and check nothing is lit

## 5. Tests and measurement

- [x] 5.1 Update `DetachableLiftKitTests`: new caps per part and LOD, allowed materials (detail variants, cable, cover), gauge, rail meeting the cable, seat widths and sitting points unchanged
- [x] 5.2 Update `DetachableLiftViewTests` where needed (roof snow with cap, poses with the framed cover still one draw call per bucket and submesh) and run them
- [x] 5.3 Run the sandbox measurement on the new models, record it next to the 1.2 baseline, confirm the 3,000 m covered Eight is within 260,000 triangles, and move the chair LOD0 switch distance closer if the frame budget is at risk
- [x] 5.4 Run the detachable build-tool, operation and thumbnail tests and fix regressions
