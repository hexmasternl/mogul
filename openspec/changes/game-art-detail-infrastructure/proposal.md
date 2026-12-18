# Proposal

> GitHub issue: [#171 3D detail: roads, parking lots, bus stops and slope markers](https://github.com/hexmasternl/mogul/issues/171)

## Why

Roads, parking lots, bus stops and slope markers are still placeholder shapes built from code. Roads are a flat dark strip with box snow banks and box edge posts. A bus stop is three boxes, a parking lot's sign is two cubes, and a marker is a plain pole with a disc. The player looks across them all the time, between buildings, lifts and vehicles that the other sub-issues of #151 bring up to the approved look-and-feel level (`docs/look-and-feel.md`, approved 2026-12-18). Without this change they would read as debug geometry next to the converted models. §7.13 sets their look, and §7.14 how every model meets the ground.

## What Changes

- **Roads**:
  - The surface takes the shared detail material with a new `asphalt` detail kind at real-world scale, plus a faint centre line and darker worn wheel tracks.
  - Snow banks become rounded lofted profiles with wide shallow skirts and a dirty grey-brown lower edge on the road side.
  - Edge posts become real road posts in `road-post` orange, with a dark cap and a silver reflector band, instanced every 25 m as today.
- **Parking lots**:
  - The surface is `asphalt` with painted bay lines when cleared, and packed snow (lines faded) when the snow cover is above the clearing threshold.
  - New lamp posts along the edges.
  - A pay machine by the entrance.
  - An entrance sign as a board with a blue "P" on two posts.
  - A `concrete` kerb with a contact strip.
  - The raised surface, kerb, entry road, ramp and car bays keep every current rule.
- **Bus stops**:
  - A shelter in one of two designs chosen from the stop id: timber (frame, plank back wall, shingle roof) or glass (steel frame, glass panes, flat roof).
  - A bench inside, a line-number sign post at the road end and a timetable board.
  - A kerbed `concrete` platform with a skirt.
- **Slope markers**: round, bevelled poles in the difficulty colour with a rimmed round number plate. The plate still shows the number through the existing `Mogul/SlopeMarker` digit shader.
- **New: direction signs at slope starts**:
  - One sign post at each official start point, with a layered board per slope leaving there.
  - Each board is in the slope's colour, with the slope's number and an arrow along the slope's first leg.
  - The signs are scenery only and stay current like the markers.
- **Ground contact and finish**:
  - Every model has a short skirt and a darker contact strip (§7.14), and §8.4 AO and weathering. Blender models get the AO bake; code-built meshes (road, banks, lot surface, kerb, ramp) get the same rules written in code.
  - Only shared materials, everything instanced.
  - Heavy snow rolls on shelter roofs, sign tops and lamp heads.
- **Night** (§6.1):
  - Lot lamp heads and the shelter's ceiling light are emissive light parts with a light pool on the snow. They switch on at dusk and stay on all night.
  - Reflectors, markers and signs do not glow.
  - Previews stay dark.
- **Art and budgets**:
  - New Blender scripts with the shared kit in `art/blender/infrastructure/`.
  - Triangle budgets for every infrastructure model, which §5 lacks.
  - The foundation's review set for every model.
  - A frame-time scene with a large road network, lots, stops and slopes.
- **Unchanged**: no gameplay, price, footprint or placement rule changes.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `roads`: "Roads look like roads" gains the asphalt surface with centre line, the rounded banks with a dirty lower edge, the detailed edge posts, ground contact and the night rule (posts don't glow).
- `parking-lots`: "Looks like a parking lot" gains the asphalt or packed-snow surface, lamp posts, a pay machine and a detailed entrance sign. A new requirement covers the lamps at night.
- `shuttle-bus`: a new requirement for the stop's look (two shelter designs, bench, line-number sign, timetable, platform, light at night). Placement is unchanged.
- `slope-markers`:
  - Markers get the round, rimmed plate and the detailed pole.
  - New direction signs at slope start points.
  - "Markers stay current" and "Markers are scenery only" are extended to cover the signs.

## Impact

- **Art scripts**:
  - New `art/blender/infrastructure/build_infrastructure.py` on the shared `art/blender/detail_kit.py`: edge post, lamp post, pay machine, entrance sign, two shelters with bench, line sign and timetable, marker pole and plate, direction sign post and board.
  - The detail atlas source gains the `asphalt` and `concrete` kinds in cells the foundation reserves.
- **Game assets**:
  - FBX files in `game/Assets/Mogul/Content/Models/Infrastructure/`.
  - A small infrastructure mesh set asset.
- **Code**:
  - `InfrastructurePresenter`: road mesh with UV1, AO and weathering colour, lofted banks, edge-post and stop models.
  - `ParkingLotView`: surface kind by snow level, lamps, pay machine, sign, kerb.
  - `SlopeMarkerView`: new pole and plate meshes, direction signs.
  - New `SlopeSigns` simulation helper for the start-point boards, deterministic and not saved.
  - `SceneColours` keeps the existing `road-*` tokens. The only new colour is a `road-bank-dirt` swatch in the 3D palette (`art/blender/mogul_blender.py`), not a UI token.
- **Overlap with #169** (`game-art-detail-cars-buses`): #169 replaces the car and bus meshes that `InfrastructurePresenter` draws. Both changes touch that file in separate methods. The one that lands second rebases.
- **Tests**:
  - Road, parking-lot, shuttle and slope-marker presenter tests: counts, scenery only, surface height.
  - Night-light view tests for the lamps.
  - The build-mode play tests as regression checks.
- **Dependencies**:
  - Requires `game-art-detail-foundation` (#152) applied.
  - Uses the light parts and pools of `game-art-detail-night-look` (#156) for the lamps. Without it they stay unlit.
- **Performance**:
  - Thousands of edge posts and marker poles are instanced, at about 80–160 triangles each.
  - Frame budgets do not change. If they are at risk, the LOD0 switch distance moves closer first.

## Assumptions & open questions

- **Assumption:** §5 has no infrastructure budgets, so this change sets them (design D7).
- **Assumption:** road, banks and lot surface stay code-built meshes because they follow drawn lines and terrain. Only fixed-shape objects come from Blender.
- **Assumption:** "direction signs" means one sign post per slope start point with a board per slope leaving it, not signs at every junction or lift base.
- **Assumption:** a lot shows packed snow instead of asphalt when the snow cover is above the clearing threshold. There is no clearing gameplay, so this follows the snow level only.
- **Assumption:** lot lamps and shelter lights reuse #156's light parts (kind 2) and pools (kind 3), on all night like accommodation entrances.
- **Assumption:** the shelter design (timber or glass) is picked from the stop id, 50/50, with no player choice.
- **Assumption:** the scene colour tokens `road-surface`, `road-bank` and `road-post` stay the colour sources, and the rest comes from palette swatches. No new design tokens; one new 3D palette swatch, `road-bank-dirt`, for the dirty bank edge.
- **Open:** should edge posts line the main road outside the play area too, or only inside (cost)?
- **Open:** should direction signs also stand at lift base stations and slope junctions?
- **Open:** should roads get street lights at night like the lots?
