## 1. Night tag channel

- [x] 1.1 Agree the night UV channels with `game-art-detail-foundation` (D1): `NightLight` (seed, kind + warmth lean) and `NightPane` (u, v), away from UV set 1 (`Detail`)
- [x] 1.2 Change the night tag writer in `art/blender/mogul_blender.py` to the new channels: windows as kind 1 with pane (0.5, 0.5) for unconverted models
- [x] 1.3 Re-export the night-lit models that are not yet converted (lodging, hotels, venues), and check that they still light as before (Migration Plan)
- [x] 1.4 Update `MogulPalette.shader` / `MogulNightLights.hlsl` to read the new channels, and update `NightLightShaderParityTests` and `NightLightMaskBaker` (mask = kind 1 only, D7)

## 2. Interior atlas and window variation

- [x] 2.1 Write the interior atlas generator under `art/blender/` (8 cells, 4 × 2, 512 × 512, D2) and import `InteriorAtlas` with cell-safe mipmaps
- [x] 2.2 Bind the atlas and the warm/neutral colours globally from `NightLightPresenter` / `NightLightSettings` (D2, D3)
- [x] 2.3 Shader: cell from the seed (rooms for accommodation, busy for venues), centre falloff from `NightPane`, sampled only in the lit branch
- [x] 2.4 Shader: warmth (2,700–3,500 K with the model's lean) and brightness (80–100 %) from the seed; mirror them in `NightLightRules` and extend `NightLightRulesTests` for determinism and ranges

## 3. Entrance lights, neon and light pools

- [x] 3.1 Shader: kind 2 (entrance/facade light) level: accommodation on from the first window all night, venues closing with their windows (D4)
- [x] 3.2 Shader: kind 4 (neon), lit only on valley dancings while open, coloured by its swatch (D4)
- [x] 3.3 Shader: kind 3 (light pool), snow albedo, emission `warm × level × strength × (1 − r²)²`, faded out by a distance band before the LOD0 → LOD1 switch (D5)
- [ ] 3.4 Kit: `lantern(...)` writes its glass as kind 2, the new `light_pool(...)` writes a 12–16 segment disc 2 cm above the ground snow carrying the lantern's seed, `window(...)` writes pane coordinates and the model's warmth lean (`art/blender/detail_kit.py`)
- [x] 3.5 Rules and tests: the kind 2/3/4 levels in `NightLightRules`, with tests for the all-night accommodation entrance, venue closing, neon only on dancings, and nothing lit on class None

## 4. Apartments

- [ ] 4.1 Re-export the converted apartments (#153) with full night tags: windows with pane coordinates, entrance lantern, light pool (LOD0), lantern glass on LOD1
- [ ] 4.2 Check that the modelled snow (cap, rolls, banks, icicles) uses the terrain's snow shading at night, with no extra colour (D6)

## 5. Previews, debug and verification

- [ ] 5.1 Tests: thumbnails, placement and relocation previews and the gallery show no lit window, lantern, pool or neon at 20:00
- [ ] 5.2 Debug override On/Off also covers entrance lights, pools and neon, with a test
- [ ] 5.3 Re-run `NightLightVillageTests` with 200 converted apartments at 12:00, 17:30, 20:30, 01:00 and forced off: no real-time lights added, the same draw calls lit and unlit, presenter cost independent of the count; add GPU time at 20:30
- [ ] 5.4 Make the night review renders of the converted apartments (look-and-feel §8.10: 21:00, game camera 150 m and close, unlit thumbnail) under `docs/look-and-feel/`
- [ ] 5.5 Update docs/engine.md "Night lights" (channels, kinds, atlas, new measurements) and resolve the interior atlas question in look-and-feel §10
