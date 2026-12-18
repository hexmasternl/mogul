# Proposal

> GitHub issue: [#157 3D detail: chalets, guesthouses and hostels at the look-and-feel level](https://github.com/hexmasternl/mogul/issues/157)

## Why

The 9 lodging models (Chalet, Guesthouse and Hostel, each Small, Medium and Large) are still first-round prototypes: plain boxes with one flat palette colour per face, painted-on windows and no baked shading. Next to the converted apartments (#153) they will look like cardboard models. The approved look-and-feel standard ([docs/look-and-feel.md](../../../docs/look-and-feel.md) §7.4, §8) describes how they should look and how to build them; this change brings the lodging group to that level as part of the 3D detail pass (#151).

## What Changes

- **Rebuild the 9 lodging models** in `art/blender/buildings/lodging/` with the shared detail kit of `game-art-detail-foundation` and the shared building parts first built for `game-art-detail-apartments`: plinth with depth, `planks_h` cladding with corner boards and floor bands, walls with real openings and recessed windows (glass 11 cm in, frame, mullion, transom, trim, sill), louvre shutters where the type has them, door with frame and panels, entrance step, lantern, house number or name board, roof with shingles, soffit, fascia, rafter ends, ridge cap, steel gutters and downpipes, chimney with cap.
- **Each type's own character** (look-and-feel §7.4):
  - **Chalets** use the Luxurious finish: steep 40° roof with deep overhang, a big glazed gable front, cut-stone plinth and stone chimney, carved balcony boards, the front terrace (deck) under the balcony, a hot tub on the terrace of the Large chalet.
  - **Guesthouses**: a light off-white plastered ground floor over a grey roughcast plinth, painted window surrounds, timber above, louvre shutters, flower boxes with fir sprigs, a hanging sign on a bracket by the entrance and a bench by the door.
  - **Hostels**: plaster and painted panels, rows of identical small windows, simple metal balconies on the upper levels, a bike-and-ski rack, a noticeboard and a wide double entrance.
- **Props** from the shared kit, at least three per design, within 1.5 m of the walls (§8.7).
- **Snow**: the four snow levels stay; Heavy gets the §8.5 roof cap with its drooping lip, snow rolls on rails, sills and flower boxes, icicles and banks with gaps in front of entrances.
- **Shading**: baked AO and light weathering in vertex colour (§8.4), the shared detail material on UV1; no per-object material or texture.
- **Night parts** for `game-art-detail-night-look`: recessed glazing keeps the window seed the night lights use, every entrance lantern is an emissive part with its own seed, and a light pool on the snow sits under each entrance lantern (LOD0 only). The lighting behaviour itself comes from the night-look change.
- **Budgets** (§5): LOD0 within 10,000 / 14,000 / 20,000 triangles for Small / Medium / Large, including Heavy snow; LOD1 within 30 % of LOD0; impostor unchanged.
- **Unity**: re-export the FBX files, rebuild the lodging prefabs and impostors, re-render the 9 build thumbnails (unlit), and run a 200-lodging frame-time test day and night.
- **Review set** (§8.10) for all three types: game camera at 40 / 150 / 350 m with the true-pixel crop, old and new, bare and Heavy, front and back, night.
- Spec: `lodging-models` (style and detail, per-type features, budgets, night parts).

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `lodging-models`: the models follow the look-and-feel detail standard (shared detail material, baked AO, real openings, props), each type gets its own detailed features, the triangle budgets rise to 10,000 / 14,000 / 20,000, and the models carry the entrance lanterns and light pools of the night look.

## Assumptions & open questions

- **Assumption:** lodging has no Regular or Luxurious variant, so the §6 spending rule is applied per type: chalets (premium and luxury guests) get the Luxurious finish, guesthouses and hostels the Regular one.
- **Assumption:** the guesthouse's "white plaster" is a light off-white plaster with a grey roughcast plinth below it and coloured window surrounds, because pure white plaster disappears against snow (look-and-feel §8.3, §8.9). Checked in the Heavy review render.
- **Assumption:** the chalet's "small terrace" is today's deck under the front balcony; the large front balcony and the deck stay, because `lodging-models` uses them to tell the chalet apart.
- **Assumption:** the hot tub of the Large chalet is a fixed part of the model, shown whether or not the hot-tub option is booked; under Heavy snow its lid carries snow.
- **Assumption:** hostel balconies are simple metal balconies on the long front of the upper levels, one per window pair; the ground floor has none.
- **Assumption:** this change models the night parts and the night-look change lights them. If this change is applied first, lanterns and light pools stay unlit and the night review render follows once the night look is in.
- **Assumption:** the 1.2 m overhang limit of `lodging-models` includes the Heavy snow lip (today 1.10 m past the footprint; the §8.5 lip reaches 31 cm past the eave, so the eave overhang may need to shrink slightly on some sides).
- **Open:** should booked options become visible on the model (a hot tub on every chalet only when booked, a sauna hut)? Proposed as a later change.
- **Open:** look-and-feel §10's closer inspection zoom would show the LOD0 detail better; not part of this change.

## Impact

- **Depends on:** `game-art-detail-foundation` (#152: shared kit `art/blender/detail_kit.py`, detail atlas material, AO bake, review set), `game-art-detail-apartments` (#153: shared building parts, first converted building) and, for the night parts, `game-art-detail-night-look` (#156).
- **Art:** `art/blender/buildings/lodging/build_lodging.py` and `lodging_kit.py` move onto the shared kit; review renders and `report.txt` are regenerated.
- **Unity:** FBX files in `game/Assets/Mogul/Content/Models/`, `LodgingPrefabBuilder` (shared detail material instead of the plain palette material, emissive lantern and light-pool parts), the lodging impostors, `NightLightMaskBaker` (window masks for the new glazing), `BuildThumbnailBaker` output for the 9 designs.
- **Tests:** `LodgingPresenterTests`, `LodgingBuildToolTests`, the night-light tests (`NightLightRenderTests`, `NightLightVillageTests`) must still pass; a new 200-lodging frame-time test.
- No simulation, save format, balance or UI changes.
