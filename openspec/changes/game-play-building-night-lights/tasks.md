# Tasks

## 1. Rules

- [x] 1.1 Add `NightLightRules` and `NightLightClass` to the Simulation assembly (design D1): switch-on band 0° to −5° seeded per building, ±1° window offset for accommodation, half-degree fade, accommodation share 0.7 until 23:00 falling to 0.2 by 00:00, venue closing at 19:00 (mountain), 23:00 (valley restaurants and bars) and 03:00 (valley dancings) with a seeded 0–30 minute stagger, hours since noon. Add the light class per design to the accommodation and food and drink catalogues (mountain/valley from the existing placement class). Verify with EditMode tests for *Midday*, *Midwinter evening*, *Spring evening*, *Morning*, *Evening facade*, *After midnight*, *Mountain hut after the ski day*, *Village pub late evening* and *Nightclub after midnight*, using the sun times from `daylight-cycle`.
- [x] 1.2 Add `NightLightSettings` (ScriptableObject) with the tuning values and defaults from 1.1, colour `gold` and an emission intensity. Verify with an EditMode test that the defaults match the rule constants and a compile of the game and test assemblies.

## 2. Models

- [x] 2.1 In `art/blender/mogul_blender.py` and the glazing helpers of the building and lift kits, write a per-window seed into UV2.x (0 for non-glazing; all panes of one window share it) for both the `glass` and `window` swatches (design D3). Recolour the `window` swatch to the glass tone after checking its non-building uses. Verify by running the kits in Blender and checking that one apartment, hotel module and venue have tagged glazing and untagged walls.
- [x] 2.2 Re-export the apartment, hotel kit, lodging, food and drink, service, ski school, retail, amenity and lift station models (all levels) and keep the UV2 channel on import (`ModelImport`). Verify that the triangle budget tests still pass and that the imported meshes carry UV2.

## 3. Shaders and presenter

- [x] 3.1 Add `MogulNightLights.hlsl` mirroring `NightLightRules`, and use it in the building material (`MogulPalette.mat` shader): read class and seed from the renderer user value (design D2), the window seed from UV2, and add `gold` emission scaled by the light level; untagged surfaces and class None are unchanged. Verify with an EditMode test that evaluates a shared sample table on the C# side and in a compute/blit of the HLSL and compares within 0.01.
- [x] 3.2 Add `NightLightPresenter` after `DaylightPresenter` that sets the global sun elevation, game hour since noon (interpolated) and override each frame, and pushes the settings when changed; add it to the game scene setup. Verify with a PlayMode test that the globals follow a pinned `DaylightPresenter` time and with a profiler check that the update cost does not depend on the building count.
- [x] 3.3 Set the light class and seed (hash of the stable building id) once on spawn in `ApartmentView`, `HotelView` (every module renderer), `LodgingModelView` and `VenueView`; set nothing on lift, service, retail, amenity and ski school views. Verify with PlayMode tests for *Evening village* and *Reload at night*.

## 4. Impostors and previews

- [ ] 4.1 Bake a window mask into the impostor atlases in `BuildingImpostorBaker` and add the expected-share emission to the impostor shader (design D5). Re-bake the atlases. Verify with PlayMode screenshots for *Village from afar at night* and *Village from afar at noon*.
- [ ] 4.2 Make sure placement and relocation previews, the build thumbnail baker and the model galleries render with class None. Verify with a PlayMode test for *Placing a hotel at night* and by re-baking the thumbnails at a pinned night time.

## 5. Debug and checks

- [ ] 5.1 Add `NightLightDebug` (Auto / On / Off) and a cycle button in the debug panel next to the building snow override (design D7). Verify with a PlayMode test for *Screenshot at noon*.
- [ ] 5.2 Check the look and cost: screenshots at 12:00, 17:30 on 21 December, 20:30 on 1 November and 01:00 from the default camera distance; a fast-forward from 21:00 to 08:00 without flicker (*Night fast-forward*, *Dusk across the village*, *One window fading*, *Hotel windows at noon*, *Lit window at night*); a profiling run with 200 lit buildings showing no added lights or draw calls compared to noon (*Large village*). Record the numbers in `docs/engine.md` under the performance budget.
