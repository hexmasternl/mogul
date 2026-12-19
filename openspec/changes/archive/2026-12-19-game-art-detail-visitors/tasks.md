## 1. Catalogue and kit

- [x] 1.1 Extend `CHARACTERS` in `art/blender/characters/visitors/build_visitors.py` with the §8.8 design record per id (`quilted`, `eyewear`, `backpack`; keep `hair`, `beard`, `cap_back`, `build`), matching the catalogue table in the spec delta
- [x] 1.2 Extend `visitor_kit.py` with the parts the recipe needs: elliptical rings with an offset centre, quilted resampling (every 7 cm, alternate rings proud), bands that reuse a tube's own vertex angles, lofts for boots, skis and boards, smooth normals for fabric and split flat normals for fixed parts and equipment
- [x] 1.3 Write a gloss value per vertex into vertex colour B (fabric, skin, hair 0; boots and plastics about 0.5; helmet shells, lenses and ski and board tops 1) next to the region in R and the fixed swatch in G

## 2. The figure (look-and-feel §8.8)

- [x] 2.1 Legs, pelvis and trousers per cut (two-piece, baggy with the hem over the boot, one-piece), women's hips
- [x] 2.2 Jacket per cut (two-piece, quilted down, one-piece, baggy) with flared hem, accent shoulder yoke, zip, hip pockets with accent flaps, stand-up collar and stowed hood roll
- [x] 2.3 Arms, mittens with gauntlet cuff and thumb, boots with sole, cuff and (ski) buckles
- [x] 2.4 Neck and head with jaw, nose and ears, eye hints only without eyewear; hair styles and beards
- [x] 2.5 Headwear: helmet with vents and goggles, beanie with turn-up and bobble, cap with peak (forward or backward), open hood; sunglasses and goggles without a helmet; backpack with straps
- [x] 2.6 LOD1 (fewer sides, every second ring, separate coloured parts kept) and LOD2 (today's figure, jacket, trousers and headwear regions kept)

## 3. Gear

- [x] 3.1 Skis with sidecut, raised tip and tail, toe and heel pieces on a plate, at LOD0/1/2 on the existing gear bones
- [x] 3.2 Poles with tapering shaft, grip and basket
- [x] 3.3 Snowboard with raised nose and tail, base plates, highbacks and straps

## 4. Budgets and report

- [x] 4.1 Extend `report_visitors.py` to check 3,000 / 900 / 250 with gear per design, the regions per LOD and the gloss values; trim over-budget designs in the design.md D8 order until every design passes
- [x] 4.2 Check that the 22 clips still play on every figure (rest pose, bone order, loop check in the report)

## 5. Game

- [x] 5.1 Re-export the visitor and gear FBX files under the same names and re-bake the bone texture
- [x] 5.2 `Mogul/Visitor` reads the gloss value from vertex colour B as smoothness for the main-light specular; still one material
- [x] 5.3 Add the card level: a shared two-triangle mesh in `VisitorCharacterSet`, a fourth list in `VisitorCull.compute` beyond the card distance (start at 600 m), billboarded in the vertex shader in the jacket colour, scaled by height
- [x] 5.4 Measure 3,000 visitors in view on the Medium tier; set LOD0 to 60 m if the 1.5 ms CPU / 1.5 ms GPU budget holds, otherwise keep 40 m; record the numbers
- [x] 5.5 Re-run the lift fit renders (T-bar, button, chair) and fix any clipping with seat or pose offsets
- [x] 5.6 Update the tests that count visitor LODs, materials or triangles for the new levels and budgets

## 6. Review and docs

- [x] 6.1 Render the §8.10 visitor review set with the shared review stage: each design posed next to the current figure in the same colours, one design in eight random looks, a 36-visitor crowd from the game camera at 40 m at true pixel size (4 × nearest neighbour); compare with the pilot pictures in `docs/look-and-feel/`
- [x] 6.2 Update `docs/visitors.md` §2 to describe the new figures as current (drop "being rebuilt") and note the card level
- [x] 6.3 Run the full test suite once at the end
  - Session xtmg final run: EditMode 4,719 run, all pass (three timing/shard-mirror failures under parallel load pass alone). PlayMode 1,014 run, 999 passed: VisitorGalleryTests counted the staff figures and is fixed; HudIncomeFlash, ApartmentNightLook and LodgingVillageBenchmark pass alone; the 9 Research panel, Resort value, Lift passes (1440), visitor feed and speed-controls save failures predate this session on `development`.
