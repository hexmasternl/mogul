# Design

## Context

- **Cars today**: `CarMeshes.cs` builds one box mesh per `CarModel` (Hatchback 1.75 × 1.5 × 3.9 m, Estate 1.8 × 1.5 × 4.7 m, Van 2.0 × 2.4 × 5.4 m; origin on the ground at the car's centre, facing +Z). Submesh 0 is the body in the car colour, submesh 1 the dark parts. `InfrastructurePresenter` keeps one matrix list per model and colour (3 × 8) and draws each with `Graphics.RenderMeshInstanced`, one URP Lit material per palette colour (`SceneColours.Car`) plus one trim material. No LODs, no lights.
- **Buses today**: `CollectShuttle` draws every bus as a 2.5 × 3 × 12 m box (orange Lit material) centred 1.6 m above the road, facing along the line.
- **Rules that stay**: `visitor-cars` (models by group size, eight palette colours from the seeded stream, saved model and colour), `parking-lots` (nose-in, square in the bay, at surface height), `shuttle-bus` (1 to 4 buses per line, 07:30–18:30, waiting at the first stop outside service). `motion-time` speeds stay.
- **Standard**: `docs/look-and-feel.md` §7.11 (look and must-haves), §4.1 (bevels 2–5 cm on vehicles), §5 (car 2,500, bus 4,000), §6 (clean, fairly saturated man-made colours, never neon), §6.1 (vehicles keep emissive head and tail lights, no real-time light), §8 (recipe), §8.9 (white disappears against snow), §8.10 (review set).
- **Foundation** (`game-art-detail-foundation`, #152): `detail_kit.py` (`cbox`, `gbox`, `beam`, `tube`, `loft`), the finish step (UV0 palette, UV1 `Detail` in metres, vertex colour R = AO and G = detail kind), the AO bake, one shared Unity detail material, the triangle report and the review set. This change depends on it and redefines none of it.
- **Neighbours**: `game-art-detail-infrastructure` (#171) does the bus stop shelters, the parking lot surface and its furniture; `game-art-detail-service-vehicles` (#168) does groomers and snowmobiles in `build_vehicles.py`. `game-art-detail-night-look` (#156) explicitly leaves vehicle lights out.

## Goals / Non-Goals

**Goals:**
- Three cars and one bus at the §7.11 level within the §5 budgets, recognisable and brand-neutral.
- Keep every rule the game relies on: model per group, palette colour per car, sizes, origin and facing, bays, routes, saves.
- Keep drawing by instancing with one shared material; measure the cost with full car parks, day and night.

**Non-Goals:**
- No changes to the kit, detail atlas, AO bake or review set (foundation).
- No bus stops, lot surfaces, lamp posts or pay machines (#171); no service vehicles (#168).
- No behaviour, economy or save changes; no new car types; no spinning wheels, steering, real-time light beams or snow on cars.

## Decisions

1. **One script for the road vehicles.** `art/blender/vehicles/build_road_vehicles.py` builds the three cars, the roof box, the ski rack and the bus from `detail_kit` parts, next to the service vehicle script. Every model keeps today's outer size (body length, width, roof height) and the game's frame: origin on the ground at the centre of the footprint, front towards −Y in Blender (+Z in Unity). *Alternative:* add them to `build_vehicles.py` — rejected, that script belongs to #168 and running both in parallel would collide.
2. **Body from lofted sections, not boxes.** Each car body is a `loft` of 10–14 cross-sections along its length (bumper, bonnet, windscreen base, A-pillar, roof, C/D-pillar, tail), so the bonnet slope, the raked windscreen and the tail read in silhouette; wheel arches are cut as a ring of faces around each wheel with a 3 cm flare. The three silhouettes differ: Hatchback short bonnet and steep tail; Estate long roof to a near-vertical tailgate; Van tall one-box with a short nose and a sliding-door seam. Bevels (`cbox`, 2–3 cm) on bumpers, mirrors and roof edges; body section edges get one bevel segment.
3. **Glass and lights as faces in the body.** Windows are inset 2 cm into the cabin sections in the `cab-glass` swatch with the `glass` detail kind (dark, slightly reflective). Head lights (`lit-warm` lens) and tail lights (`signal-red` lens) are inset faces tagged as vehicle-light parts (Decision 6). Number plates are plain light grey boards with no text (brand-neutral, nothing to read at 40 px).
4. **Wheels are separate geometry.** Each wheel is a tyre (`rubber`, 12 sides at LOD0, 8 at LOD1) with a rim disc (`steel`, a 5-spoke relief at LOD0) as its own part of the mesh, standing in its arch. They do not turn (open question).
5. **Paint by a masked per-draw tint.** The paint faces sit on the neutral white swatch and carry a paint mask in vertex colour B (1 = paint, 0 = keep the swatch). The shared detail material gets a `_PaintTint` (default white, so every other model is unaffected) that multiplies the swatch where the mask is 1. The presenter keeps one draw list per model, colour and LOD and passes the colour of the list through the draw's `MaterialPropertyBlock`, so there is still one material and the draw count matches today's per-colour lists. *Alternatives:* eight car swatches in the palette atlas — rejected, only three swatches are free; one mesh per colour — rejected, 24 meshes per LOD for the same draws. If the foundation adopts a paint mask for all models, this change uses it instead (open question).
6. **Vehicle lights as a switched submesh.** Light lenses are their own submesh. Lights are lit when the night-light "on" signal of `NightLightPresenter` is set and the vehicle is in a lit state: a car while driving in, driving out or driving through; a bus during service hours (also while stopped at a stop). The presenter splits each list's light submesh into a lit draw (emissive `gold`-warm white for heads, red for tails, using the shared material's emission with the `lit` detail kind) and an unlit draw (the lens swatches by day). Parked cars and waiting buses always take the unlit draw. Lights fade in with the night-light signal, not per car. No real-time light, no light pool on the road (§6.1 keeps pools to building entrances).
7. **Roof loads as separate instanced parts.** `Vehicle_CarRoofBox` (a rounded `loft` box in `graphite`) and `Vehicle_CarSkiRack` (two `steel` bars with three or four pairs of skis in clothing colours) are small meshes with their own LODs (LOD2 has none), drawn as extra instances on the car's matrix with a per-model roof offset. The load is `hash(car.Id) mod 10`: 0–4 none, 5–7 box, 8–9 rack. Vans get a box or nothing (no rack, the roof is too high to load skis). It costs nothing to save and stays the same for a car across a save.
8. **Bus layout.** 12.0 × 2.5 m, roof at 3.2 m including the air-conditioning hood, origin on the ground at the footprint centre (the presenter's 1.6 m box offset goes). Body in `brand` blue through the paint tint (Decision 5, colour fixed), a white band below the windows on the `snow` swatch, the roof in `concrete` grey so the bus does not vanish from above (§8.9; the roof is most of what the camera sees). Large raked windscreen, six side windows per side in a continuous dark band, a two-leaf front door and a middle door on the right with recessed seams, a destination board over the windscreen (`lit-warm` panel, part of the vehicle-light submesh so it glows with the lights), wheel arches over two front and four rear wheels, and a ski box at the back as a 1.2 m deep box inside the 12 m length. *Alternative:* all white as §7.11 allows — rejected, white reads as snow.
9. **LODs and the per-instance choice.** LOD0: everything. LOD1: body sections reduced to 6, window band as inset faces, 8-sided wheels, no mirrors, rims or bevels below 5 cm, roof loads as blocks. LOD2: a bevelled block with a dark window band and four dark wheel blocks (car ≤ 120, bus ≤ 150 triangles), no lights except the light lens faces kept as two quads. The presenter picks the LOD per instance from the distance to the camera: LOD0 under 80 m, LOD1 to 250 m, LOD2 beyond, with 5 m hysteresis so cars on the edge do not flicker. Lists become model × colour × LOD (3 × 8 × 3 = 72 at most, usually far fewer non-empty).
10. **Budgets** in the script's `BUDGET` table and the report (foundation): Hatchback, Estate and Van 2,500 at LOD0 including the heavier roof load (the rack), LOD1 750, LOD2 120; bus 4,000 / 1,200 / 150. Trimming order (§8.9): bevels on small parts, rim spokes, mirror detail, then the number of body sections, before any must-have.
11. **Measure with full car parks.** A play-mode test builds four default Large parking lots (240 bays each) filled with parked cars plus 40 cars on the road and a 4-bus line, frames them from the game camera at 150 m and 350 m, at 12:00 and 21:00, and records frame time (CPU and GPU), draw calls, batches and triangles to `Builds/TestResults/cars-and-buses.txt`, first on today's boxes as a baseline. Budget: cars and buses together within 1.0 ms CPU and 1.0 ms GPU on the Medium tier. If it is broken, the LOD distances move closer before the models get simpler.

## Decisions taken while applying

- **Paint swatch and mask**: paint faces are tagged (`snow`, `metal`) and `paint_mask` sets vertex colour B = 1 on exactly those faces after the AO bake (which writes R only). The palette and sign atlases have no free cells, so no new swatches: plates in `cladding`, tail lights in `signal-red`, head lights and the destination board in `lit-warm`, skis in `rental-blue` / `signal-red` / `lemon` / `graphite`.
- **Lamps as their own mesh**: the light lenses are a `<Name>_Lamps_LODn` mesh per level (as the service vehicles' lamp objects) instead of a submesh; it is the same one extra instanced draw per list. The lit draw sets `_LampLit` (0..1) on the shared material: the lens swatch is added as emission, faded by `NightLightPresenter.VehicleLightLevel` (darkness at the top of the switch-on band).
- **Car id**: `Car` has no id field; its `GroupId` (one car per group, saved) is the id for the roof load and the per-car LOD memory.
- **Bus picking**: buses were never selectable by tap (a line opens from its stops), so there is nothing to keep; the bus is drawn on the road with the model.
- **Bus shape**: the city-style shuttle of Decision 8 (front and middle door) is kept rather than a coach front; after the design review the roof edges and a centre stripe are `brand` so the bus stays blue from above, the window band sits higher and the ski box is lower.
- **Shadows and LOD2**: only LOD0 car bodies and LOD0/LOD1 bus bodies cast shadows; LOD2 starts at 200 m instead of 250 m after the full-car-park measurement (6.3).

## Risks / Trade-offs

- [Paint tint changes the shared material] → default tint white and mask 0 on every other model, so nothing else changes; a test renders a non-vehicle model before and after.
- [72 draw lists instead of 24] → most are empty; the full-car-park measurement records draw calls against the baseline.
- [Cars at 150–350 m are 5–15 px long] → silhouette and colour carry them; the review set at true pixels checks that the three types still differ.
- [Light lenses too small to see at night] → the review render at 21:00 at 150 m checks them; lenses may be enlarged a little rather than adding light pools.
- [Today's bus hit area] → the bus model keeps a 2.5 × 3 × 12 m collider-equivalent box for picking, so tapping a bus opens its line panel as before.

## Migration Plan

No save change. Cars and buses in older saves are drawn with the new models on load; roof loads come from the car ids. The orange bus material and the box-building code in `CarMeshes` are removed once the imported meshes are in.

## Open Questions

- Should wheels turn while driving, and should parked cars collect snow on their roofs on snowy days?
- Should the destination board show a line number from the sign atlas once lines are numbered?
- Should the paint mask and the vehicle-light switch become part of the foundation's detail material for every model (for example gondola cabin colours) instead of being added here?
