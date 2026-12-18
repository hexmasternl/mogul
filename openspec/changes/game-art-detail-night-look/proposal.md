# Proposal

> GitHub issue: [#156 3D detail: night look with lit interiors, warm window variation, entrance lights and light pools](https://github.com/hexmasternl/mogul/issues/156)

## Why

After dark, a lit window today is one flat `gold` rectangle, and every window in the village has the same colour and brightness. Entrances are dark, and nothing around a building shows that anyone is home. The look-and-feel standard (`docs/look-and-feel.md` §6.1) sets the evening look for the detailed buildings. A lit window should show a room behind recessed glass, and each window should have its own warm tone. Entrances should get a lantern with a soft pool of light on the snow, and venues should show their string lights and name boards. All of this has to stay within the existing night-light rules: no real-time light, no extra draw call and no per-building work per frame.

## What Changes

- **Interior behind lit glass.** A shared 512 × 512 interior atlas has room cells (curtains half drawn, a ceiling lamp, a back wall with a picture, a shelf) and busy cells for venues (a bar counter, people's silhouettes). Each lit window samples one cell, chosen from its window seed, in `Mogul/Palette`. Brightness falls off from the centre of the pane to its edges. The atlas only shows while the window is lit. Daytime glass is unchanged.
- **Warmth and brightness per window.** Each window gets about 2,700–3,500 K (near `gold`) and 80–100 % brightness from its seed. Each model carries a lean: warm for Luxurious designs and venues, neutral for hostels and work-type buildings.
- **Entrance and facade lights.** Lanterns, canopy lamps, porte-cochère lights, name boards, menu stands, terrace string lights and heaters become emissive model parts on the same night-light switch. They come on with the building's first windows. Accommodation lights stay on all night, and venue lights go off at closing time.
- **Light pools.** Under each entrance lantern and canopy lamp, a soft, warm, emissive disc lies on the snow. It is part of LOD0 only and fades with its lantern. Windows get no pool. The rule "lights MUST NOT light the surroundings" becomes "the only light on the surroundings is a pool baked into the building's own model".
- **Night venues** keep their neon strips, the only neon allowed. **Modelled snow** is shaded like the terrain snow at night. People and vehicles do not change.
- **Night tag channel.** The night-light UV channel gains pane-local coordinates and a part kind (window, entrance light, light pool), and it moves off UV set 1, which the foundation (#152) gives to the `Detail` UV.
- **The shared Blender kit** (`art/blender/detail_kit.py`, from #152) writes the night tags for `window(...)`, `lantern(...)` and a new `light_pool(...)`. The converted apartments (#153) are the first models to carry them. Later building conversions (#157–#162) get them through the kit.
- **Review and measurement.** A night review render per converted building (look-and-feel §8.10). `NightLightVillageTests` is re-measured with the 200 converted apartments, and docs/engine.md "Night lights" is updated.
- Spec: `building-night-lights`, covering the look of lit glazing, interiors, warmth variation, entrance lights, light pools, previews, cost and the debug override.

## Assumptions & open questions

- **Assumption:** the shader needs to know where a fragment lies on its pane and what kind of part it is, so the night channel carries (seed, kind) and pane-local (u, v). It moves to the next free UV channel after the foundation's `Detail` UV. The exact channel is agreed with `game-art-detail-foundation`.
- **Assumption:** the warm/neutral lean is baked into each model, because Regular and Luxurious are separate models. The renderer user value stays class + building seed.
- **Assumption:** lanterns keep a small lit glass on LOD1, without a pool. Pools are LOD0 only, as look-and-feel §5 and §6.1 say.
- **Assumption:** the interior is a flat atlas lookup with a centre falloff, not parallax interior mapping.
- **Assumption:** "the snow shader's night tint" means the modelled snow uses the terrain's snow shading and darkens with the scene ambient. No new night colour is added.
- **Assumption:** the impostor glow stays based on window share. Entrance lights do not add to it.
- **Assumption:** venue lights (name board, string lights, heaters, neon) follow the venue's open term, so they also stay off in the day. Accommodation entrance lights follow only the building's sun switch.
- **Open (look-and-feel §10):** which interior cells, how many, and whether venues get their own sheet. Proposed: 8 cells (4 rooms, 4 busy) on one sheet.
- **Open:** is parallax interior mapping worth its cost once the inspection zoom comes closer than 40 m (look-and-feel §10, "Closer inspection zoom")?

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `building-night-lights`: lit glazing shows an interior with warmth and brightness variation. Entrance and facade lights and light pools join the night-light switch. The "no light on the surroundings" rule allows only pools baked into the model. Previews, cost and the debug override cover the new parts.

## Impact

- `game/Assets/Mogul/Presentation/Shaders/MogulNightLights.hlsl`, `MogulPalette.shader` (or the foundation's detail shader that replaces it): interior atlas sampling, warmth and brightness, part kinds.
- New texture `game/Assets/Mogul/Content/Textures/InteriorAtlas` (512 × 512), with its Blender/Python generator under `art/blender/`.
- `NightLightPresenter` / `NightLightSettings`: atlas and warmth tuning as globals (no per-building work).
- `NightLightMaskBaker` / `BuildingImpostorBaker`: the impostor window mask ignores entrance lights and pools.
- `art/blender/detail_kit.py` and `mogul_blender.py`: night tag writing for windows, lanterns and light pools.
- Tests: `NightLightRulesTests`, `NightLightShaderParityTests`, `NightLightVillageTests`, the thumbnail baker, and docs/engine.md "Night lights".
- Depends on `game-art-detail-foundation` (#152) and `game-art-detail-apartments` (#153).
