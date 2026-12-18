# Design

## Context

See proposal.md (Why). The current gondola pipeline:

- **Blender** (`art/blender/lifts/gondola/gondola_kit.py`, `build_gondola.py`): per type (Eight, gauge 6.4 m; Ten, gauge 7.0 m) the pieces `BaseStation`, `TopStation`, `MidStation`, `Bullwheel`, `TowerHead_Support`, `TowerHead_Compression`, `Cabin_DoorsClosed`, `Cabin_DoorsOpen`, each at LOD0 and LOD1. Towers are assembled from `chair_kit.tower_foundation`, `detach_kit.tower_mast_segment_l` stacked per metre, and the gondola head (pivot at the cable point). `report()` checks rail-to-cable alignment, platform height, parts per station, budgets, cabin sizes, sitting points, door opening and the material set (`MogulPalette`, `MogulRoofSlate`, `MogulCabinGlass`, `MogulCabinBody`, the body importing as the palette).
- **Unity**: `GondolaLiftView` places the stations and merges all towers into one mesh per LOD (switch at 400 m) plus the cable; `GondolaCabinDrawer` draws cabins with `RenderMeshInstanced` in four buckets (doors × LOD, switch at 150 m), four calls per bucket (palette, roof, glass, body with the palette offset of the lift's cabin colour).
- **Standard**: [look-and-feel.md](../../../docs/look-and-feel.md) §7.2, §6, §6.1, §8, §5, §8.10.

Dependencies (proposed in parallel, not re-specified here):

- `game-art-detail-foundation` (#152): `detail_kit.py`, the finish step (palette UV0, `Detail` UV1 in metres, `AO` corner colour with the detail kind), the AO bake, the detail atlas and Unity detail materials, import settings, review-set helpers.
- `game-art-detail-chair-lifts` (#164): tower foundation, ladder, work platform, sheave wheels, and the shared station parts (operator hut, ramps with railings, maze barriers, lift sign with number), plus the shared cable look.
- `game-art-detail-detachable-lifts` (#165): the wide mast segment the gondola towers stack, and the rail-and-tyre conveyor look inside detachable terminals.
- `game-art-detail-night-look` (#156): owns night data; this change only confirms the gondola stays dark.

## Goals / Non-Goals

**Goals:** every gondola station, tower head and cabin at the look-and-feel level within the new budgets; cabins that still instance with one mesh per pose and LOD and recolour without extra materials; stations distinct from detachable terminals; a re-measured whole-line budget that keeps the frame budgets.

**Non-Goals:** changing station dimensions, rail geometry, platform height, gauge, cabin size, tower heights, LOD switch rules (unless the frame-time check forces it), simulation, build flow or prices; building the shared kit, tower parts or night shader.

## Decisions

### D1. Keep the piece set and pivots

The piece names, pivots and alignment points stay exactly as today (rail meets the cable at 26 m, rail level 5.05 m, platform 1.0 m, head pivot at the cable point, mast socket 2 m below). The existing `report()` checks keep running on the new meshes, so the simulation-facing geometry cannot drift. New detail is added around those fixed points.

### D2. Station hall: steel frame, glazing, mezzanine, turnstiles

The hall keeps its footprint and eave height (7.8 m) and barrel roof. New parts: a steel portal frame every 4 m with chamfered (`cbox`) columns and roof ribs; the roof as `metal` standing panels with seams and a fascia, a snow roll along the eaves and the Heavy roof cap with drooping lip and icicles; hall glazing recessed 11 cm in mullion and transom frames (`wall` with openings) above a `concrete` plinth in `plaster` roughcast with steps at the doors; a mezzanine slab on the drive side with a glazed control room and railing (base) or the housed tensioning carriage under a gallery (top); a turnstile line of 4–6 gates (post, three-arm rotor, reader box) across the entrance behind the maze barriers; the operator cabin, maze barriers and lift sign from #164. The mid-station uses the same frame and roof with open sides (glazing only on the gable ends and a waist-high panel), so it reads lighter and open.

*Alternative:* fully new station shapes. Rejected: the shapes are spec-checked and readable today; the issue asks for detail, not a redesign.

### D3. Budget split

| Piece | LOD0 target | Notes |
| --- | --- | --- |
| Base station (incl. bullwheel, parking rail, props) | ≤ 24,000 | hall ~9,000, roof and snow ~5,000, rail and tyres ~4,000, mezzanine and machine room ~2,500, turnstiles, barriers, hut, sign ~3,500 |
| Top station | ≤ 24,000 | as base, tensioning carriage instead of the drive, a shorter turnstile line (see D6) |
| Mid-station | ≤ 20,000 | two through rails, two platforms, open sides |
| Tower, 40 m, incl. head | ≤ 2,400 | shared foundation and mast (from #164/#165), head ~900 |
| Cabin (each pose) | ≤ 1,400 | shell ~550, window frames and glass ~250, doors ~150, hanger and grip ~200, roof cap and snow ~150, ski racks ~100 |
| 5,000 m Gondola 10 with mid-station | ≤ 340,000 | re-measured; spec records the figure |

LOD1 per piece is at most 30 % of its LOD0 and keeps the station shell, the mast with crossarm, and the cabin shape with its window band.

### D4. Cabin colour and instancing on the detail material

The body submesh keeps its UV0 on the first cabin colour swatch; the drawer's palette offset moves only UV0, while UV1 (`Detail`) and the `AO` colour are unaffected, so the body shows the detail finish in every colour. The four draws per bucket stay: palette detail material, the snow-collecting roof detail material, the shared cabin glass, and the body on the palette detail material with the offset in the property block. The material count per bucket does not change and instancing stays on (`enableInstancing` on the detail material is a foundation requirement).

### D5. Cabin shape

The cabin keeps its octagonal plan of 2.0 m depth and its width per type, but the chamfered corners become rounded (three segments per corner at LOD0, one at LOD1). Windows sit in a frame ring around each pane; the sliding door leaves have a vertical seam, a rubber edge and a handle recess, and slide along a rail in the open pose; the hanger arm is a bent `tube` from the grip over the roof to the roof cap; the roof cap is a rounded shell that carries the snow (snow-collecting roof material); ski racks on both outer short sides hold a few pairs of skis at LOD0 (holders only at LOD1). Riders stay visible through the glass.

### D6. Turnstiles only where riders board

Turnstiles go where the station has an entrance: base station and both platforms of the mid-station; at the top station the riders going down board there too (gondolas carry riders both ways), so it gets a shorter line on its boarding side. This follows today's platform layout.

### D7. Towers

The gondola reuses the tower foundation, ladder, work platform and sheave wheels of #164 and the wide mast segment of #165 unchanged; only `TowerHead_Support` and `TowerHead_Compression` are rebuilt: the crossarm as a bevelled box girder with a walkway and railing, eight-wheel sheave trains with individual outer wheels as cylinders, rope catchers, and the number plate. The 40 m total is checked by `report()`.

### D8. Night

Stations, towers and cabins stay dark (look-and-feel §6.1). The lamp fitting over the operator cabin door is an unlit part. No night seed is written for gondola meshes. Previews and build thumbnails stay unlit.

## Risks / Trade-offs

- [Cabins dominate the line budget (≈ 140 × 1,400)] → the cabins' LOD1 is ≤ 30 % and the 150 m switch already keeps most cabins on LOD1; the line frame-time check decides whether the switch moves closer (look-and-feel §5) before the model gets simpler.
- [Dependencies not applied yet] → tasks start only after #152, #164 and #165 are applied; the head and cabin can be built first since they need only the foundation.
- [Detail material breaks the colour offset] → covered by D4 and a test that compares the material count and the drawn colour before and after a change.
- [Mid-station loses its "open" read with a heavy roof] → review at 150 m against base and top station and a detachable terminal.

## Migration Plan

Re-export the gondola FBX files over the existing ones with the same names; no save change. Rollback: revert the FBX files and the presentation commits.

## Open Questions

- Lit halls or cabins in the evening during the last descent (belongs to #156).
- Whether the 150 m cabin or 400 m tower LOD switch moves closer.
