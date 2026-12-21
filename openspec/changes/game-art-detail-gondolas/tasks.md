# Tasks

Start only after `game-art-detail-foundation` (#152), `game-art-detail-chair-lifts` (#164) and `game-art-detail-detachable-lifts` (#165) are applied. Tower heads and cabins (2.x) need only the foundation.

## 1. Stations

- [x] 1.1 Rebase `art/blender/lifts/gondola/gondola_kit.py` and `build_gondola.py` on `art/blender/detail_kit.py` and the foundation's finish step (tags with swatch and detail kind, `Detail` UV, `AO` colour, one material per detail kind), keeping every piece name, pivot and alignment point (design D1). Verify: `report()` still passes every existing rail, platform, parts and size check for both types.
- [x] 1.2 Build the base and top station halls: plinth with steps, steel portal frame, recessed glazing in mullion and transom frames, standing-seam roof with fascia, snow roll, Heavy roof cap, icicles and banks (design D2). Verify with the close review render (old and new, bare and Heavy) for both types.
- [x] 1.3 Add the mezzanine (control and machine room at the base, housed tensioning carriage at the top), the turnstile lines (design D6), and the shared operator cabin, maze barriers, ramps and numbered lift sign from the chair-lift kit. Verify `report()` lists the new parts and the station budgets (≤ 24,000 LOD0, LOD1 ≤ 30 %).
- [x] 1.4 Build the mid-station in the open form with platforms, through rails, line sheaves and turnstiles (design D2). Verify `report()` (no bullwheel, rails on the cable line, ≤ 20,000 LOD0, LOD1 ≤ 30 %) and the 150 m render where base, top, mid-station and a detachable terminal are told apart.

## 2. Towers and cabins

- [x] 2.1 Rebuild `TowerHead_Support` and `TowerHead_Compression` per type: box-girder crossarm with walkway and railing, sheave trains with individual outer wheels, rope catchers, number plate; towers assembled from the shared foundation and wide mast segment (design D7). Verify `report()`: sheaves on the cable point for both heads, 40 m tower ≤ 2,400 LOD0, 8 m and 40 m towers share the head.
- [x] 2.2 Rebuild the cabins for both types and both door poses: rounded corners, window frames, door leaves with seam and rubber edge, hanger arm, roof cap on the snow-collecting roof material, ski racks with skis (design D5). Verify `report()`: width, height at the door, passing distance, sitting points, ≥ 0.9 m door opening, ≤ 1,400 LOD0, LOD1 ≤ 30 %, submeshes unchanged.
- [x] 2.3 Bake AO for every piece as in the foundation (body without snow, cap with body) and export the FBX files to `game/Assets/Mogul/Content/Models/Lifts/Gondola/`. Verify the import test finds both UV sets and the `AO` colour on every gondola mesh.

## 3. Unity

- [x] 3.1 Update `ModelImport` gondola remaps and `GondolaLiftModelInfo` to the foundation's detail materials, keeping `MogulCabinBody` on the palette (detail) material and the cabin glass. Verify the gondola EditMode content tests pass.
- [x] 3.2 Update `GondolaLiftView` (stations, merged towers per LOD) and `GondolaCabinDrawer` (instanced cabins, four draws per bucket, colour offset on UV0 only) to carry the detail UV and AO colour (design D4). Verify the existing cabin drawer tests (material count, drawn colour, door poses, LOD buckets) pass, plus a new test that a colour change leaves the material count unchanged on the detail material.
- [x] 3.3 Update the budget test to the new figures and add a PlayMode line test: a 5,000 m Gondola 10 with mid-station ≤ 340,000 triangles at full detail, and the Medium-tier frame time with the line in view against the lift specs' frame budgets. Verify both pass; if the frame budget fails, move the cabin (150 m) or tower (400 m) LOD switch closer and record the numbers in the spec and task notes.
  - Measured (GondolaLineBenchmarkTests, Medium, RTX 1000 Ada laptop): 5,000 m Gondola 10 with a mid-station, 16 towers, 166 cabins, 306,572 triangles at full detail (cap 340,000); the line adds 1.39 ms GPU-synced / 0.91 ms CPU at 150 m and 0.77 / 0.61 ms at 350 m (lift budget 2 ms). The 150 m cabin and 400 m tower LOD switches stay.

## 4. Night, thumbnails and review

- [x] 4.1 Check that stations, towers and cabins stay dark at 21:00 and that placement previews show nothing lit. Verify with a night render test case for a gondola.
- [x] 4.2 Re-render the Gondola 8 and 10 build thumbnails. Verify the build-thumbnails test finds both and neither shows a lit part.
- [x] 4.3 Render the §8.10 review set from `build_gondola.py`: game camera at 40, 150 and 350 m with true-pixel crops, close views old and new (bare and Heavy, front and back) of every station, a tower and both cabins in both poses and six colours, and the night render. Verify the renders exist and the report says ALL OK.
