# Proposal

> GitHub issue: [#168 3D detail: piste groomers, snowmobiles and rescue sleds](https://github.com/hexmasternl/mogul/issues/168)

## Why

The service vehicles are on screen every evening (groomers set out at 19:00 at normal speed) and whenever a mechanic or ski patroller rides out, yet they are still prototype models: flat palette boxes of 350 to 1,050 triangles, a winch that is bolted onto the groomer mesh in code, and lamps that exist only as real-time lights with no lamp on the model. Next to the converted buildings and the new staff figures they will look like placeholders. The look-and-feel standard (`docs/look-and-feel.md`, approved 2026-12-18) sets the target in §7.11, and its parent issue #151 converts the catalogue element type by element type. This change does it for the four service vehicles, using the shared foundation (#152, `game-art-detail-foundation`) and carrying the riders of the staff-uniform change (#155, `game-art-detail-staff-uniforms`).

## What Changes

- **Piste groomer rebuilt at the look-and-feel level** by `art/blender/vehicles/build_vehicles.py` on the shared detail kit: a red body with bevelled edges, a tall glazed cab (dark `cab-glass` with the sky-reflection gradient, seat and dashboard inside), a roof light bar with work lights and the amber beacon, the engine hood with grille behind the cab, a wide front blade on hydraulic arms with visible cylinders, two wide tracks with track bars, road wheels and drive sprocket as separate parts, and the tiller with its rubber finisher at the back.
- **Winch groomer as its own model**: the groomer with a cable drum on the rear deck, a boom with a fairlead and a short cable end, exported as `Vehicle_WinchGroomer.fbx`. `WinchGroomerMesh` stops building geometry; the two `Vehicle_WinchGroomer_LOD*.asset` meshes are replaced by the imported model.
- **Snowmobile**: cowling with windscreen, headlight and hood vents, a two-person seat with grab handle, handlebars with hand guards, front skis on suspension arms with shocks, the rear track under a tunnel, a tail light and a snow flap; a `Seat` point and a `Hitch` point exported with the model.
- **Rescue sled**: an orange (`rescue-orange`) akja tub with side rails, a cover over the foot end, a rigid tow bar to the snowmobile's hitch, and a `Load` point where a carried visitor lies.
- **Lamps on the model**: each vehicle carries its lamp lenses (groomer head, work and tail lamps and the beacon lens; snowmobile headlight and tail light) as a separate lamp object whose shared material switches between unlit and lit. A groomer lights them while away from its spot, a snowmobile while it moves; parked vehicles stay dark. Today's groomer spot lights and beacon light stay; no new real-time lights.
- **Riders**: the worker (and the patroller, when `game-play-ski-patrol-rescue` lands) sits on the new seat with hands at the handlebars, placed from the model's `Seat` point instead of a hard-coded offset.
- **Finish** per the foundation: palette UV, `Detail` UV in metres, baked AO, only shared materials. Vehicles get no snow cap or snow levels.
- **New triangle budgets** (§5): groomer 8,000, winch groomer 9,000, snowmobile 2,500, snowmobile with rescue sled 3,500 at LOD0; LOD1 within 30 %. Sizes keep today's limits.
- **Review and measurement**: the foundation's review set for each vehicle (game camera 40 / 150 / 350 m, close views old and new, night at 21:00 with lamps lit), and a frame-time check with a full grooming fleet out at night.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `service-vehicle-models`: the parts requirement takes in the §7.11 detail; the palette requirement admits the shared detail materials and baked shading; budgets rise; the winch groomer becomes a modelled vehicle with drum, boom and fairlead; new requirements for lamps on the model, the seat, hitch and load points, and vehicles staying free of snow levels.
- `groomer-visuals`: "Groomer lights" also lights the groomer model's own head, work and tail lamps and beacon lens while away.
- `mechanic-visuals`: "Riding" places the seated figure on the snowmobile's `Seat` point, hands at the handlebars, without clipping through the cowling, and lights the snowmobile's lamps while it moves. ("Recognisable as a mechanic" is changed by `game-art-detail-staff-uniforms` and is not touched here.)

## Impact

- **Art scripts**: `art/blender/vehicles.py` moves onto `art/blender/detail_kit.py`; `art/blender/vehicles/build_vehicles.py` gains the winch groomer, the lamp objects, the marker points, the foundation's review set and a new budget table.
- **Game assets**: `Vehicle_PisteGroomer.fbx`, `Vehicle_Snowmobile.fbx`, `Vehicle_SnowmobileRescueSled.fbx`, new `Vehicle_WinchGroomer.fbx` in `game/Assets/Mogul/Content/Models/Vehicles/`; the two `Vehicle_WinchGroomer_LOD*.asset` meshes removed; vehicle prefabs and `ServiceVehiclePrefabSet` rebuilt by `ServicePrefabBuilder`.
- **Code**: `WinchGroomerMesh` (geometry removed or the class retired), `ServiceVehicleView` (lamp switch, marker points), `GroomerPresenter` (lamps with the existing lights), `MechanicView` / `MechanicPresenter` (seat point, lamps while riding).
- **Tests**: vehicle model tests (budgets, sizes, parts, shared materials, markers), groomer light tests, mechanic riding tests, grooming and maintenance play tests as regression checks.
- **Dependencies**: requires `game-art-detail-foundation` (#152) applied. Works with `game-art-detail-staff-uniforms` (#155) for the riders, in either order (see design). `game-play-ski-patrol-rescue` uses the sled's `Load` point and the seat point for patrollers once both land. `game-art-detail-amenities-services` (#161) builds its static rescue-station prop from these parts.
- **Performance**: more triangles near the camera on a handful of vehicles; frame budgets do not change.
- No simulation, save format, balance or UI changes. Outside MVP scope (§15) as an art pass; part of the approved look-and-feel programme (#151).

## Assumptions & open questions

- **Assumption:** the §5 "rescue sled 3,500" means the snowmobile with rescue sled as one model, as today's 1,500 did; the sled itself gets about 1,000 triangles.
- **Assumption:** vehicles have no modelled snow cap or snow levels (they move and are parked on cleared forecourts); a faint packed-snow tint on tracks, blade and skis comes from AO and the detail tint only.
- **Assumption:** lamps are a separate lamp object per vehicle whose shared material is swapped between the unlit detail material and a shared lit lamp material, so all vehicles still share materials and no per-instance property block is needed.
- **Assumption:** a snowmobile's lamps are lit whenever it moves, at any hour (real snowmobiles run with lights on); they read most at night. A groomer's lamps follow today's "away from its spot" rule.
- **Assumption:** the groomer shows no driver figure; the dark cab glass with a seat and dashboard behind it reads as a crewed cab at game distance.
- **Assumption:** the colours stay today's: groomer `signal-red` with `rubber` tracks and `steel` blade, sled `rescue-orange`, snowmobile `signal-red` (mechanics) as today.
- **Open:** should a seated driver in the red suit be visible in the groomer cab while it grooms (about 1,000 extra triangles per groomer at LOD0)?
- **Open:** should the sled's foot cover be hidden while a visitor is carried, or does the visitor lie on top of it? This change keeps the cover and places `Load` above the open head end.
- **Open:** should the patrollers' snowmobile be painted differently (for example white with a red cross decal) from the mechanics' red one?
