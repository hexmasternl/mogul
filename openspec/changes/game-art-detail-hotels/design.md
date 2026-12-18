# Design

## Context

See proposal.md (Why). The current hotel pipeline:

- **Blender** (`art/blender/buildings/hotels/hotel_kit.py`, `build_hotels.py`): per variant (Regular, Luxurious) × module (`EndCapLeft`, `Section`, `EntranceStraight`, `EntranceAngled`, `EndCapRight`) the pieces `Ground` (4.5 m), `Guest` (3.2 m, one storey), `Roof` (22°, 0.8 m eaves) and `SnowCap`, each at LOD0 and LOD1, exported without a `_LOD` suffix. Every piece is built from the module's joint faces (`O + d·b` at fixed `d` and heights), so neighbours produce identical points at a joint, also at the Angled 15° joints; `report()` compares joint profiles for every module pair and checks per-piece budgets.
- **Unity** (`HotelAssembler`): per module from `HotelGeometry`, the `Ground` piece, the `Guest` piece once per guest floor (Y = 4.5 + 3.2·n), then `Roof` and `SnowCap`, merged into one body mesh per LOD (submesh 0 palette, submesh 1 roof, 32-bit indices) plus one cap mesh per LOD; LOD2 generated as walls box + roof prism per module; an optional plinth along the outline. Night-light window seeds (second UV channel) are shifted per placement so repeated floors light differently. `HotelView` puts LOD0/1/2 under a `LODGroup` sized by the hotel's height and swaps the roof material per snow level.
- **Standard**: [look-and-feel.md](../../../docs/look-and-feel.md) §7.5, §7.3, §6, §6.1, §8 (recipe), §5 (budgets), §8.10 (review set).

Dependencies (proposed in parallel, not re-specified here):

- `game-art-detail-foundation` (#152): `art/blender/detail_kit.py`, the finish step (palette UV, `Detail` UV in metres, `AO` corner colour, one material per detail kind), the AO bake, the detail atlas and its Unity material (with the night glazing seed kept working), the review-set helpers and import settings.
- `game-art-detail-apartments` (#153): the apartment parts in kit form (window, door, lantern, balcony, roof with rafters, chimney, snow rolls, icicles, banks, props) at the agreed measures.
- `game-art-detail-night-look` (#156): interior atlas, per-window warmth, switching of entrance lights and light pools. This change only supplies the parts and their seeds.

## Goals / Non-Goals

**Goals:** every hotel piece at the look-and-feel level within a 200,000-triangle widest Large hotel; seamless detail across joints; facade variation without save data; a baked-facade LOD2; the assembler carrying the new vertex data.

**Non-Goals:** changing module sizes, storey heights, room counts, LOD switch heights, placement rules or add-ons; building the shared kit, material or night shader; per-hotel names.

## Decisions

### D1. Keep the piece-and-assemble architecture

The kit stays variant × module × piece × LOD, assembled in Unity. A hotel of 20 storeys must not become one unique mesh per layout in Blender (hundreds of combinations). The joint-face construction is kept for every new part: cladding grids, storey bands, balcony slabs and rails, gutters, eaves, the cap's stations and icicle spacing all start and end on joint-face points, so `report()`'s joint comparison keeps catching seams. Parts that would cross a joint (a gutter, a balcony along a wide front) are split at the joint with identical end profiles.

*Alternative:* whole-hotel meshes per layout. Rejected: combinatorial explosion and no reuse.

### D2. Budget split per piece

The widest Large hotel has 16 sections, 2 end caps and 1 entrance block (19 modules), each with 1 `Ground`, 19 `Guest`, 1 `Roof`, 1 `SnowCap` and (new) 1 `SnowBank`. Starting LOD0 split, tuned by `report()` as long as the total holds:

| Piece | Section | End cap | Entrance | Widest Large total |
| --- | --- | --- | --- | --- |
| Ground (incl. props) | 1,000 | 1,200 | 4,000 | 22,400 |
| Guest (per storey, per variant) | 440 | 500 | 520 | 133,760 + 19,000 + 9,880 |
| Roof (incl. dormers on Luxurious) | 400 | 400 | 400 | 7,600 |
| SnowCap (lip, rolls, icicles) | 260 | 260 | 260 | 4,940 |
| SnowBank | 60 | 80 | 60 | 1,180 |
| | | | | **≈ 198,800** |

Consequences for guest floors (the bulk): recessed windows with reveal, glass, a frame as one inset ring, mullion and sill, no bevels below 5 cm, no grid (the openings give the AO its vertices); balconies as slab with edge, two brackets and a **solid balustrade** (Regular: `planks_v` boards on a panel with a capping rail; Luxurious: an opaque glass panel in a `timber-dark` or copper frame) rather than single boards. Shutters on Regular guest windows are flat louvre plates (no thickness bevel). The ground floor, entrance, roof and snow get the full §8.6 treatment, as they are what the game camera mostly sees (§8.9). LOD1 per piece is at most 25 % of its LOD0, so the whole hotel's LOD1 stays within 25 %.

*Alternative:* keep 120,000 and convert only ground floors and roofs. Rejected: the guest floors are most of the facade at 40 m.

### D3. Facade variation by `Guest` piece variants

Each module's `Guest` piece is built in up to three variants: `A` plain, `B` chairs and a small table on the balcony, `C` a ski bag or towel over the rail (Luxurious `C`: a lounger). Windows, walls and joints are identical across variants; only balcony props differ, so joints and window seeds are unaffected and every variant stays within the piece budget. The assembler picks a variant per (module index, floor) from a hash of the hotel's stored position and layout, with `A` at about 50 %. No save data is needed and a loaded hotel looks the same. LOD1 has one variant (props are LOD0 only, §4.5).

*Alternative:* props placed by the assembler as separate instanced meshes. Rejected: extra draw calls and per-hotel objects, against the one-body-per-LOD design.

### D4. Entrance, Luxurious and end-cap details

- Entrance block `Ground`: Regular has a flat canopy on two posts over double glass doors; Luxurious a porte-cochère (deep roof on stone columns, copper fascia) over a revolving door flanked by glass. Both: name board on the sign atlas, two lanterns, luggage trolley (Regular) or doorman's desk with lectern lamp (Luxurious), ski rack with skis, benches, a door mat, an entrance step. All props within 1.5 m of the walls except under the canopy, which is part of the existing footprint.
- Luxurious: cut-stone plinth and ground floor, copper roof trim (fascia, ridge cap, gutters in `copper`), larger guest windows (the 2 m window grid stays; openings grow), dormers in the `Roof` piece above the top floor (one per two window bays, on sections and end caps, front and back), and on end caps a ground floor with tall glazing on the outer side and front corner (a wellness hall look), lit by night like other glazing.
- End caps (both variants): corner boards, a chimney, a hipped roof end with the rafter ends following the hip.

### D5. Snow banks as a new piece

`SnowCap` is placed on the roof, so banks at the foot of the walls get their own piece `SnowBank` per module, built along the module's front and back (and the outer side for end caps) at ground level, with gaps at the entrance doors. The assembler merges it into the cap mesh, which is shown only at Heavy; the plinth's level ground floor keeps the banks on a flat base. Icicles go into `SnowCap` along both eaves, spaced from joint-face points so neighbours don't double up at joints.

### D6. Assembler carries the new vertex data

The assembler's `Source`/builder copies, per merged piece, the palette UV, the `Detail` UV, the `AO` colour and the night seed, in the channels the foundation's material defines, and builds one submesh per detail material used (the foundation's materials), keeping the roof submesh that swaps per snow level. The per-placement seed shift stays. Pieces exported without the new data (not expected after this change) fail an import test rather than rendering black.

### D7. LOD2 with a baked facade

LOD2 stays generated per module (walls box + roof prism, ≤ 64 triangles per module), but its walls sample shared facade cells (a window grid with storey bands per variant, in the detail atlas or the palette) through UVs scaled so one storey maps to one cell row; no unique texture per hotel. The impostor glow by lit share at night is unchanged.

### D8. Night-ready parts

Lanterns, the canopy / porte-cochère lamps and the name board are separate faces with the emissive tag and their own seed (the foundation's and night-look's convention), and each lantern and canopy lamp carries its light-pool disc on the ground in the entrance `Ground` piece. Until #156 lands they render as unlit parts. Build thumbnails and placement previews stay unlit.

## Risks / Trade-offs

- [Guest floors look plainer than the apartment pilot] → The budget table is a starting point; the review at 40 m decides where triangles move. If it still falls short, raise the widest Large budget (open question in the proposal) rather than drop the roof and snow detail.
- [Seams at the Angled joints with the new parts] → Every new part is built from joint-face points and `report()` compares profiles for all pieces including `SnowBank` and every `Guest` variant.
- [Mesh size of the merged hotel body] → Already 32-bit indices; the review records vertex counts and the merge time in the hotel street test.
- [Variation visibly tiles on 20 storeys] → Variant choice hashes floor and module together; the 150 m review render checks it.
- [Foundation material changes the submesh layout] → D6 is written against the foundation's channels; tasks start only after #152 is applied.

## Migration Plan

Re-export the hotel kit FBX files over the existing ones (same names plus the new `SnowBank` pieces and `Guest` variants); `HotelKitSet` learns the new names. No save change. Rollback: revert the FBX files and the assembler commit.

## Open Questions

- Exact facade cell layout for LOD2 depends on the space left in the foundation's detail atlas; decide when building it.
- Whether the doorman's desk or the luggage trolley reads better on Regular; decide at the 40 m review.
