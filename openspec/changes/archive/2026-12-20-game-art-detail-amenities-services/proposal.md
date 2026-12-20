# Proposal

> GitHub issue: [#161 3D detail: guest amenities and service buildings at the look-and-feel level](https://github.com/hexmasternl/mogul/issues/161)

## Why

The three guest amenities (Lift pass office, Locker room, Toilet block) and the three service buildings (Maintenance garage, Medical centre, Rescue station) are still prototype models. They are boxes with one flat palette colour per face, painted-on openings, no bevels and no baked shading. The approved look-and-feel standard (`docs/look-and-feel.md` §7.8, §7.9, §8) asks for small, practical resort buildings that read as real at the default game camera. Parent issue #151 converts the whole catalogue. This change does it for these six buildings, on the shared foundation of `game-art-detail-foundation` (#152), following the pattern of `game-art-detail-apartments` (#153).

## What Changes

- **All six buildings rebuilt on the shared detail kit** (`art/blender/detail_kit.py`): bevelled panels, posts and boards; real openings with reveals and recessed glazing; trim and sills; fascia, gutters and downpipes; and a shallow or pitched roof with the Heavy snow lip. The finish, baked AO and weathering come from the foundation's pipeline. Signs and marks come from the shared sign atlas.
- **Lift pass office:** two ticket windows with a counter ledge under one canopy, a price board, queue barriers in lanes, a ticket machine, and the blue sign with the pass mark.
- **Locker room:** a wide glazed entrance with rows of coloured locker doors visible inside, a boot-heater sign, and the green sign with the key mark.
- **Toilet block:** separate entrances with pictogram signs, a small ventilation chimney, a wash basin visible through an open door, and the teal sign.
- **Maintenance garage:** a steel-clad hall, two sectional doors with panel lines (keeping the groomer clearance), a fuel pump, a stack of spare parts and drums, wall floodlights, and marked groomer bays on the forecourt.
- **Medical centre:** clean white plaster on a darker plinth, large windows, the red cross on a white field, and an ambulance bay with a canopy. No garage door.
- **Rescue station:** timber, a red-and-white mountain-rescue sign, an open garage with a snowmobile and rescue sled visible (keeping the door clearance), rescue sleds on a wall rack, and an antenna mast.
- **Props** on LOD0 only, at least three per building, within 1.5 m of the walls or on the building's own forecourt (§8.7).
- **Heavy snow geometry** per §8.5 (roof lip, rolls, icicles, banks with gaps at doors and garage doors), in the snow cap objects.
- **New triangle budgets** (§5) at LOD0 including Heavy snow: 6,000 per amenity, 14,000 for the Maintenance garage, and 10,000 for the Medical centre and the Rescue station. LOD1 stays within 30 % and the impostor within 12 triangles (re-baked).
- **The buildings stay dark at night**, as `building-night-lights` already requires. Lamps and floodlights are modelled with glass but are never lit and get no light pool.
- **Review and regeneration:** the foundation's review set for each building, FBX re-export over the existing files, prefabs on the detail material variants, re-baked impostors, and the six build thumbnails re-rendered.
- Footprints, entrances, forecourts, catalogue data, placement, coverage, staff and snow-level thresholds do not change.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `amenity-models`: the model requirement adds the look-and-feel detail and the shared detail materials. The budget rises to 6,000 triangles. Heavy snow gains rolls, icicles and banks. The told-apart requirement adds the §7.8 must-haves. New requirements cover props that stay out of the footprint, and staying dark at night.
- `service-building-models`: the style requirement adds the look-and-feel detail and the shared detail materials. Budgets rise to 14,000 / 10,000 / 10,000. Heavy snow gains rolls, icicles and banks. A new requirement lists the §7.9 must-haves per building, including the open rescue garage. New requirements cover props that stay out of the footprint, and staying dark at night.

`build-thumbnails` and `building-night-lights` need no requirement change: the thumbnails are re-rendered with the existing command, and these buildings are already on the never-lit list.

## Impact

- **Art scripts:** `art/blender/buildings/amenities/build_amenities.py` and `art/blender/buildings/services/build_services.py` move from `apartment_kit.py` onto `detail_kit.py`. Their report and review renders follow the foundation's review set.
- **Game assets:** `Amenity_PassOffice/Lockers/Toilets.fbx`, `Service_MaintenanceGarage/MedicalCentre/RescueStation.fbx`, their prefabs (built by `AmenityPrefabBuilder` and `ServicePrefabBuilder`), `AmenityImpostors.asset`, `ServiceImpostors.asset`, and the `amenity.*.png` / `service.maintenance-garage|medical-centre|rescue-station.png` thumbnails.
- **Tests:** `AmenityPrefabTests`, `ServicePrefabTests` and `ServiceBuildingPresenterTests` (budgets, materials, snow levels, door clearances).
- **Dependencies:** requires `game-art-detail-foundation` (#152) to be applied. It follows `game-art-detail-apartments` (#153) for the script conversion pattern, and uses the sign atlas from whichever earlier change adds it. It has no dependency on `game-art-detail-night-look` (#156), because these buildings stay dark.
- **Performance:** more triangles at LOD0 near the camera only. These are a handful of buildings per resort, so the cost is small next to the apartment village.

## Assumptions & open questions

- **Assumption:** the shared kit, detail atlas, Unity detail material, AO bake and review set are delivered and specified by `game-art-detail-foundation`. The script conversion follows `game-art-detail-apartments`. This change only uses them.
- **Assumption:** the shared sign atlas comes with the foundation or an earlier conversion. If it is still missing, this change adds the cells it needs: pass mark, key mark, toilet pictograms, boot heater, price board, red cross and the mountain-rescue emblem.
- **Assumption:** groomers and snowmobiles parked on the garage forecourt are game vehicles (`maintenance-mechanics`, `service-vehicle-models`). The garage model shows only the marked bays.
- **Assumption:** the snowmobile and sled in the Rescue station's open garage are a static LOD0 prop, built from the vehicle script's parts, because no rescue simulation parks a vehicle there yet. The door is shown raised, with its leaf visible under the lintel.
- **Assumption:** the pass office's ticket windows keep today's warm interior swatch (the same by day and night). They carry no window seed, so the night-light system never lights them.
- **Assumption:** wall floodlights, entrance lamps and the ambulance-bay lamp get glass but no night tag and no light pool.
- **Assumption:** props stay inside the existing footprint (along the walls or on the forecourt) and never change placement validity. The Heavy snow lip does not count as roof overhang.
- **Open:** should the garage floodlights light up while groomers are out at night, and should the Medical centre show a lit entrance at night? Either would need a `building-night-lights` change.
- **Open:** should the pass office's ticket windows go dark after the lifts close?
- **Open:** when ski patrol and rescue (`game-play-ski-patrol-rescue`) park a real snowmobile at the station, should the static prop be removed while that vehicle is home?
