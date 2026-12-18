# Proposal

> GitHub issue: [#158 3D detail: hotels at the look-and-feel level](https://github.com/hexmasternl/mogul/issues/158)

## Why

Hotels are the largest buildings in the valley, and today they are flat painted boxes: windows are colour patches, balconies are slabs, the roof is a plain slab and the entrance is hard to tell apart. The approved look-and-feel standard ([docs/look-and-feel.md](../../../docs/look-and-feel.md) §7.5, recipe §8) asks for real construction, materials and snow at a level the apartment pilot proved. Hotels are a special case because they are assembled in Unity from repeated pieces (one `Guest` piece per floor, up to 19 floors × 19 modules), so detail, variation, the triangle budget and the night seeds all have to work per piece and survive the assembly. This is one sub-issue of the look-and-feel pass (#151).

## What Changes

- **Hotel kit rebuilt with the shared detail kit** (from `game-art-detail-foundation`, #152) and the apartment parts (from `game-art-detail-apartments`, #153): every variant × module × piece × LOD gets plinth, `planks_h` cladding, corner boards on end caps, recessed windows with frame, sill and trim, shutters on Regular guest floors, balconies with slab edge, brackets and balustrade, a roof with shingles, soffit, fascia, rafter ends, ridge cap, gutters, downpipes and chimneys, baked AO and the detail finish.
- **Seamless detail across joints**: cladding, storey bands, balconies, eaves, ridge, snow cap and icicles continue across module joints, also at the Angled 15° joints; the existing joint check covers the new pieces.
- **A clear entrance**: canopy (Regular) or porte-cochère on stone columns with copper trim (Luxurious), a name board, lanterns, double glass doors (revolving on Luxurious), a luggage trolley or doorman's desk, ski racks and benches.
- **Luxurious look**: cut-stone base, copper roof trim, larger glazing, dormers in the roof above the top floor, a glazed wellness look on the end caps' ground floor.
- **Facade variation**: two or three variants of the `Guest` piece per module (plain, chairs, ski bag or towel on the rail), chosen by the assembler from a stable seed, so long facades don't repeat and a loaded hotel looks the same.
- **Heavy snow**: drooping lip, snow rolls on sills and rails, icicles under the eaves, and a new ground-level snow bank piece per module, all shown only at Heavy.
- **Assembler and LODs**: the assembler carries the detail UV, AO colour and detail submeshes of the foundation's material alongside the night seeds; LOD2 becomes one box per module with a baked facade and the roof prism (≤ 64 triangles per module).
- **Budget**: the widest Large hotel at LOD0 with Heavy snow rises from 120,000 to 200,000 triangles (§5); LOD1 stays within 25 % of LOD0.
- **Night-ready parts**: entrance lanterns, canopy / porte-cochère lamps and the name board are separate emissive parts with light pools for `game-art-detail-night-look` (#156) to switch; lit windows keep their per-floor seeds. Previews stay unlit.
- **Review and test**: the §8.10 review set, the triangle report, re-rendered build thumbnails and a day-and-night frame-time test of a hotel street.

Out of scope: the shared kit, detail atlas and material (#152), apartments (#153), the night shader work (#156), player-chosen hotel names, interiors, add-ons changing the look, new sizes or shapes. Hotels are not in the MVP (game plan §15); this is part of the look-and-feel pass.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `hotel-models`: *Alpine style from the shared palette* follows the shared detail standard; *Seamless joints* covers the detail and snow; *Triangle budgets and levels of detail* raises the widest Large budget to 200,000. New requirements: *Detail at close range*, *Roof detail*, *Luxurious details*, *Simplified and distant looks* (LOD2 with a baked facade), *Heavy snow details* (lip, rolls, icicles, banks), *Clear entrance*, *Facade variation* and *Entrance lights as separate parts*.

## Impact

- `art/blender/buildings/hotels/hotel_kit.py`, `build_hotels.py` (rebuilt on `art/blender/detail_kit.py`), the hotel FBX files in `game/Assets/Mogul/Content/Models/`, their import settings.
- `game/Assets/Mogul/Presentation/Buildings/Hotels/HotelAssembler.cs`, `HotelKitSet.cs`, `HotelView.cs`; `Editor/Buildings/HotelContent.cs`, `HotelGallery.cs`; the hotel build thumbnails.
- Tests: `HotelViewTests` (budgets, LODs, snow levels, add-ons), `NightLightRenderTests`, a new hotel-street frame-time test.
- Depends on `game-art-detail-foundation` (#152) and `game-art-detail-apartments` (#153); `game-art-detail-night-look` (#156) lights the parts this change adds. No save format change: variation comes from a seed of the layout and position.

## Assumptions & open questions

Carried over from the issue; see design.md for how they shape the work.

- **Budget split.** 200,000 triangles over the widest Large hotel (19 modules × 19 guest floors = 361 `Guest` pieces) leaves about 440 triangles per guest storey of a section. Guest floors therefore get recessed windows and balconies without small bevels and with solid balustrades; the extra detail goes to the ground floor, entrance, roof and snow. Should the budget for the widest Large hotel be raised instead?
- **Variation** from 2–3 `Guest` variants per module, picked by a seed of position, module and floor (no save data). Enough for a 20-storey facade?
- **Dormers** live in the Luxurious `Roof` piece.
- **Snow banks** need a new ground-level piece per module, because `SnowCap` sits on the roof.
- **Name board** reads a generic "HOTEL" (Luxurious "GRAND HOTEL") from the shared sign atlas; if no earlier change adds the sign atlas, this change adds the cells it needs. Should hotels get player-chosen names?
- **Glazed wellness end caps** are a look only and don't depend on the pool or spa add-on.
- **LOD2's baked facade** uses shared atlas cells, not a unique texture per hotel.
- **The frame-time street** (10 widest Medium + 2 widest Large) is a suggestion; compare against today's hotel numbers.
