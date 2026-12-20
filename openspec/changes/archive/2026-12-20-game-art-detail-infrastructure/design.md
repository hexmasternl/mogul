# Design

## Context

Roads, parking lots, bus stops and slope markers are drawn entirely from code today:

- `InfrastructurePresenter` builds one road mesh: 6 m strips lifted 0.4 m over the ground, with 1 × 0.35 m box bank strips that stop near junctions. It draws edge posts every 25 m and bus stops (platform, shelter, sign post) as instanced unit boxes in URP Lit materials. Cars and buses are drawn there too.
- `ParkingLotView` builds a raised, snowy surface over a ≤ 5 m grid (`ParkingLotSurface`), a kerb skirt, bay lines, a box entrance sign, an 8 m entry road and a ramp, each with its own material.
- `SlopeMarkerView` draws poles and number discs instanced with `Graphics.RenderMeshInstanced`, on the Ignore Raycast layer, with the `Mogul/SlopeMarker` digit shader (`SlopeMarkerDigits`).

The look-and-feel standard (`docs/look-and-feel.md` §7.13, §7.14, recipe §8) sets the target. The foundation (#152, `game-art-detail-foundation`) provides:

- the shared kit `art/blender/detail_kit.py`;
- the finish step: UV0 palette, UV1 `Detail` in metres, vertex colour R = AO and G = detail kind;
- the AO bake and the detail atlas with reserved cells;
- the Unity detail material variants of `Mogul/Palette` and `Mogul/SnowLit`;
- the review set and the triangle report.

The night-look change (#156, `game-art-detail-night-look`) provides light parts (kind 2) and light pools (kind 3) in the `NightLight` and `NightPane` channels.

The scene colours `road-surface`, `road-bank` and `road-post` (design system "Scene colours", `SceneColours.cs`) stay the colour sources for roads.

## Goals / Non-Goals

**Goals:**
- Every element of §7.13 at the approved level, with §7.14 ground contact.
- Only shared materials, instanced fixed-shape models, no per-frame cost that grows with the network beyond today's.
- Direction signs at slope starts, as scenery.
- Lot and shelter lights at night through the existing night-light machinery.

**Non-Goals:**
- Cars and buses (#169), terrain and ground snow, the service road, the roads overlay.
- Street lights along roads; signs at junctions or lift bases.
- Any gameplay, price, footprint, placement or save-format change. Signs are derived, not saved.

## Decisions

### D1. Two kinds of geometry: code-built strips and Blender props

The road surface, banks, lot surface, kerb and ramp follow drawn polylines and the terrain, so they stay code-built meshes.

- **Detail and colour:** they switch to the shared detail material and write UV0 on their palette swatch, UV1 in metres, and vertex colour G = detail kind.
  - Road: UV1 is along and across the road.
  - Lot: UV1 is in lot-local X/Z.
- **AO and weathering (R):** computed in code by the §8.4 rules.
  - Road surface: 0.7 within 0.3 m of a bank, 1.0 elsewhere.
  - Banks: 0.55 at the bank foot rising to 1.0 at the crest.
  - Weathering: the 84 % foot rule on non-snow faces below 0.6 m.
  - Snow on snow: 1.0.
- **Alternative considered:** bake road pieces in Blender. Rejected: roads are drawn at runtime, so the mesh has to be generated at runtime.

Fixed-shape objects are built in Blender with the shared kit and exported as FBX. They are drawn instanced with `RenderMeshInstanced` from a small `InfrastructureMeshSet` asset: edge post, lamp post, pay machine, entrance sign, two shelters, bench, line sign, timetable, marker pole and plate, direction-sign post and board. No GameObject per instance, and no colliders.

**Applied:** the marker pole and plate, the direction-sign post, boards and arrows and the bus-stop line plate stay code-built in Unity (`SlopeMarkerView.RimmedDiscMesh`, `SignBoardMesh`, `ArrowMesh`): their faces carry the digit layout of `Mogul/SlopeMarker` (uv 0-1 digits, uv -1 colour, uv -2 white rim and arrow), which the palette export cannot write. The Blender set is edge post, lamp post, pay machine, entrance sign and the two complete stop models (platform, shelter, bench, timetable, post).

### D2. Asphalt and concrete detail kinds

Two new kinds go into cells the foundation reserves in the detail atlas source, so existing cells don't move:

- **`asphalt`:** fine aggregate noise (scale 40, tint 0.9 ± 0.1), sparse light chips, roughness 0.85, relief 0.1.
- **`concrete`:** soft noise (scale 12, tint 0.94 ± 0.06), faint form lines every 1.2 m, roughness 0.9, relief 0.12.

Painted lines (the road centre line, bay lines) are separate thin quads in palette white over the surface (2 cm lift, as the bay lines today) with the `plain` kind. Wheel tracks are a vertex-colour darkening to 0.85 in two 0.6 m bands per lane, not a texture.

### D3. Rounded banks

Each bank is a loft along the road edge, one ring every 2 m:

- **Profile:** 7 points at LOD0, 3 when the camera is farther than 250 m (the road mesh keeps both and switches by distance band, like today's mesh rebuild). It is 1.2 m wide and 0.35 m high, with a 0.5 m skirt sloping into the ground snow on the outer side.
- **Dirty edge:** the road-side lower 15 cm takes the `road-bank-dirt` palette swatch, a grey-brown mid tone, never darker than `road-surface`, so it reads as dirt and not as an outline.
- **Applied (task 2.2):** the palette atlas has no free cell (cell 63 holds the lift sign glyphs), so no `road-bank-dirt` swatch is added. The dirty edge uses the existing `stone` swatch (`#8f8780`, a grey-brown mid tone, lighter than `road-surface` `#3b4048`). The code-built road parts keep `SceneColours` as their colour source through the detail material's base colour: the surface material samples the white `snow` swatch times `road-surface`, the bank material samples its swatches (`snow`, `stone`) times white. Blender props use the nearest palette swatches (`road-post` as `lift-orange`).
- **Height variation:** station heights vary ± 15 % from a hash of the road id and the station, so banks are uneven but deterministic.
- **Gaps:** banks still stop near junctions and lot entries.

### D4. Edge posts and reflectors

The post is a 1.2 m tall, slightly triangular (12 × 10 cm) body in `road-post` with a 10 cm dark cap (`rubber`) and a 6 cm silver reflector band (`galvanised`, `metal` kind, roughness 0.35) set 15 cm below the cap. Bevel 1 cm. The post stands with its foot 0.2 m into the bank, with a 2 cm darker contact ring. The reflector is never emissive (§6.1: no light to reflect). The spacing stays 25 m on both sides inside the play area.

### D5. Parking lot furniture and surface snow

- **Lamp posts:**
  - Shape: a 6 m `steel` mast (tube r 6 cm, 8 sides), a 0.8 m arm and a lamp head with an emissive lens (night kind 2).
  - A light pool disc of 7 m (kind 3) on the surface below, sharing the lamp's seed.
  - Count: `max(2, round(perimeter / 30 m))`, placed on the kerb at even spacing, skipping 4 m either side of the entry.
- **Pay machine:** 0.5 × 0.4 × 1.5 m on a plinth, 3 m to the right of the entry on the surface edge.
- **Entrance sign:** a 1.4 × 1.0 m `rental-blue` board with a white "P" from the sign atlas, on two posts, 2 m left of the entry road.
- **Surface snow:** the lot surface uses the snow-collecting variant of the detail material (`Mogul/SnowLit` detail variant) with a lot-specific coverage cap. Coverage follows the ground's new-snow amount but is held at the packed-snow tint and never reaches full white. A lane mask in UV1 (the driving lanes between bay rows) lowers coverage further, so asphalt shows along the lanes. Bay lines draw over the snow at all amounts.

### D6. Bus stops

Platform: a 12 × 4 m `concrete` slab 0.15 m high with a 12 cm kerb on the road side, a 0.3 m skirt and a contact strip.

The shelter design is `hash(stop.Id) & 1`:

| Design | Size | Build |
| --- | --- | --- |
| Timber | 4 × 1.6 × 2.5 m | `timber` posts with knee braces, a `planks_h` back wall and side walls, a `shingle` mono-pitch roof with fascia |
| Glass | 4 × 1.5 × 2.4 m | `steel` frame, `glass` back and side panes with a dark band at 1 m, a flat `metal` roof with an edge trim |

Both have a bench inside (1.8 m, seat 0.45 m) and a ceiling light: an emissive strip, kind 2, with a pool on the platform. The timetable board (0.6 × 0.8 m, white face) sits on the side wall towards the road end.

The line sign is a 3 m post with a round plate (r 0.25 m) showing up to three line ids through a digit atlas cell layout. It reuses `SlopeMarkerDigits` glyphs in white on `rental-blue`, through a second variant of the marker shader, so no new digit texture is needed. A stop on no line shows a blank plate.

With Heavy snow there is a roof cap with a lip (§8.5) on the shelter and a snow roll on the sign plate.

### D7. Budgets

§5 has no infrastructure rows, so this change sets these (triangles):

| Model | LOD0 | LOD1 | Notes |
| --- | --- | --- | --- |
| Edge post | 80 | 24 | Thousands on a large network; LOD1 beyond 120 m |
| Marker pole + plate | 160 | 48 | Thousands; plate rim 16 sides at LOD0, 8 at LOD1 |
| Lamp post | 500 | 120 | Pool disc 16 segments, LOD0 only |
| Pay machine | 400 | 100 | |
| Entrance sign | 300 | 80 | |
| Direction sign | 300 + 120 per board | 80 + 30 per board | |
| Bus shelter with bench, sign, timetable | 3,500 | 900 | Heavy snow cap included |
| Road bank | 7 / 3 profile points per ring, ring every 2 m | | |

LOD2 for props is "not drawn" beyond 600 m, except marker poles and edge posts, which keep LOD1 to 900 m so the network still reads from the overview.

### D8. Direction signs

A new `SlopeSigns` simulation helper computes the signs from the slope network, next to `SlopeMarkers`, as pure functions that are not saved:

- **Grouping:** slopes are grouped by start zone (shared start zones from `slope-junctions`); a slope without a shared zone is its own group.
- **Post position:** the start point offset 1.5 m outside the strip edge nearer the zone centre (tie: left edge), clamped to stay out of every start or end zone.
- **Boards:** one per slope, sorted by number, at most six per post. A seventh slope gets a second post 1 m beside the first.
- **Arrow:** the direction is the slope's first leg (start point to the next path point), projected onto the board plane and quantised to 8 directions, so it reads as a sign.

`SlopeMarkerView` draws the posts and boards instanced, with the same refresh triggers as the markers: difficulty change, ground change, load and removal.

### D9. Night

Lamp heads, pools and shelter lights use #156's kind 2 and kind 3 data with the light class "accommodation entrance" (on with the first dusk switch, on all night, off at the morning switch), and a per-instance seed packed into the renderer user value of the instanced batch. Since these are instanced draws, the seed comes from the instance index through a small per-instance buffer, so there is still one draw call per batch and no material instance. Previews pass no night sun, so they stay dark, as everywhere. If #156 is not applied, the parts carry kind 0 and stay unlit. That is acceptable, and the tasks check #156 first.

**Applied:** `RenderParams` has no renderer user value in Unity 6000.6, so `MogulPaletteDetail` gained an `_MogulUserValue` override that instanced draws set through their property block. Built lots pass the Accommodation class with the lot's seed; all stops share one value (their shelter lights switch together). Previews and thumbnails never set it and stay dark.

## Risks / Trade-offs

- **Instanced night seeds** need a per-instance value. → Mitigation: reuse the `RenderMeshInstanced` per-instance data path #156 adds for instanced buildings. If it has none, pack the seed into the matrix's unused row, as the marker shader does for colour.
- **Edge posts and markers by the thousand.** → Mitigation: budgets of 80 and 160 triangles, a LOD1 swap and the frame-time scene in the tasks. Move LOD switch distances closer before simplifying.
- **Packed snow on lots** may look odd next to snowy ground. → Mitigation: tune the coverage cap in the review set. The open question stays open.
- **Overlap with #169** in `InfrastructurePresenter`. → Mitigation: this change touches only the road, bank, post and stop methods; #169 touches the car and bus methods. The second to land rebases.

## Migration Plan

No save change. Old saves load and show the new look. Signs are derived on load.

## Open Questions

- Should edge posts line the main road outside the play area too?
- Should direction signs also stand at lift base stations and slope junctions?
- Should roads get street lights at night like the lots?
- Is the packed-snow cap on lots right, or should lots show full snow on days without clearing gameplay?
