# Tasks

## 1. Catalogue and appearance

- [x] 1.1 Add `VisitorSex`, `VisitorSport`, `OutfitStyle`, `ClothingPalette`, `ColourRegion`, the `VisitorCharacter` struct and `VisitorCharacterCatalogue` with 20 entries and ids `visitor.{sex}.{sport}.{nn}` in `Mogul.Simulation/Visitors/Appearance/` (design §1); verify with edit-mode tests: 7/3/7/3 split, unique ids matching a pinned list, most snowboarders Baggy, at least one OnePiece per sex, no two characters of one sex share style and headwear, and the assembly-boundary test still passes
- [x] 1.2 Add the palette swatches (Bright, Earth, Rental clothing colours, 6 skin tones, 6 hair colours) to `MogulPalette.png` where missing, and `VisitorPalettes` with the swatch lists and the jacket subset; verify with an edit-mode test that every listed index is a valid swatch, the jacket subset holds no white, and the palette edit-mode test still passes
- [x] 1.3 Add `VisitorAppearance` and `VisitorAppearanceGenerator.Create` with its SplitMix64 PRNG and the weights from design §2; verify with edit-mode tests: same inputs give identical looks, the character matches sex and sport, rental gives Rental jacket and trousers, 1,000 snowboarders give at least 70% Earth or Bright, jacket never white or equal to trousers, height scale within 0.94–1.06, and 100 male skiers use all 7 characters with no colour set more than twice
- [x] 1.4 Add a "Visitor characters" note to `docs/visitors.md` §2 (20 adult characters, seven colour regions including skin and hair, palette weights) linking to this change's specs; verify the doc links resolve and the tables render

## 2. Rig, bodies and characters

- [x] 2.1 Build the shared rig and the base female and male bodies in Blender through the MCP server in `art/blender/characters/visitors/visitors.blend` with `build_*.py` scripts (design §3, §7), vertex colour regions per design §5; verify with a Blender script reporting bone count, heights at scale 1.0 within the spec ranges, and every vertex region in 0–7, and a `look` render of both bodies in a T-pose
- [x] 2.2 Build the clothing kits (two-piece, one-piece, baggy; helmet, beanie, cap, hood; hair) and combine them into the 20 characters; verify with a `look` render of each sex's 10 characters side by side in neutral colours showing they read apart
- [x] 2.3 Build the gear meshes (`Skis_OnFeet`, `Skis_Carried`, `Poles_InHands`, `Board_OnFeet`, `Board_Carried`) at the spec lengths, skinned to the gear bones; verify with the Blender report that ski, pole and board lengths are within the spec ranges
- [x] 2.4 Make LOD1 and LOD2 for every character and gear mesh, keeping the jacket, trousers and headwear regions; verify with the Blender report that every character with gear is within 1,500 / 500 / 150 triangles and every LOD has those three regions

## 3. Animation clips

- [x] 3.1 Author the 20 clips on the rig (design §4: standing and walking with gear, two rest clips, ready, Button, T-bar, chair, straight and left and right runs, each in ski and snowboard versions where the stance differs), with seamless loops and corrected for both proportions; verify with `look` renders of a skier and a snowboarder of each sex in every pose, and a Blender check that each loop's first and last frame match
- [x] 3.2 Fit the ride clips to the chair sitting point and tow carrier ridden height using the existing chair and T-bar models; verify with `look` renders of four riders of different heights on a Quad chair with the bar down and two riders on a T-bar showing no clipping

## 4. Export and baking

- [x] 4.1 Export `Visitor_{Id}.fbx` per character, `VisitorGear.fbx` and `VisitorClips.fbx` to `game/Assets/Mogul/Content/Models/Characters/Visitors/` (1 unit = 1 m, LFS); verify with an editor test that every catalogue id has a model with three LODs and the files are stored in LFS
- [x] 4.2 Write the editor importer that bakes the clips into `VisitorBones.asset` (bone texture and clip table, both proportions) and builds `VisitorCharacterSet.asset`; verify with editor tests that all 20 clips are in the table with frame counts and loop flags, the texture is under 1 MB, and every catalogue id maps to its meshes
- [x] 4.3 Add `docs/engine.md` §7 notes on the bone-texture visitor rendering and the content paths; verify the Visitors row in the systems table points to them

## 5. Shader and renderer

- [x] 5.1 Write `Mogul/Visitor` shader and `Visitor.mat` (palette lookup by vertex region and per-instance indices, bone-texture skinning with two-clip blend, 4/2/1 weights by LOD); verify with a play-mode test that one instance drawn with a known clip and frame matches the Blender pose within 1 cm at sampled vertices, and that region colours match the given swatches
  - Done: skinning lives in `Shaders/VisitorSkinning.hlsl` and reads the skinned FBX's BLENDWEIGHTS/BLENDINDICES; `_VisitorInfluences` is 4/2/1 by LOD, capped by the mesh's weight dimension. Clip blending nlerps quaternions and lerps translation and scale per bone. `VisitorShaderTests` checks the skinning maths with a compute shader that uses the same include (worst vertex within 1 cm of `ReadSkinMatrices`), and renders one indirect-drawn instance albedo-only: the pixels are the given swatches and the silhouette spans the CPU-skinned height within 3 px.
- [x] 5.2 Implement `VisitorRenderer` with `IVisitorRenderSource`, the culling and LOD compute pass and `Graphics.RenderMeshIndirect` per character, gear and LOD (design §6), id-hash time offsets and 0.2 s pose blends; verify with play-mode tests that changing one instance's colours changes no material count, rest clips draw no gear, two instances in the same clip have different times, and a pose change blends over 0.2 s
  - Done with the GPU cull pass (no CPU fallback): `Shaders/VisitorCull.compute` tests a 1.4 m sphere per visitor against the frustum, picks the LOD (40 m / 120 m) and appends to per-list slices of one visible-index buffer, counting with `InterlockedAdd` straight into the indirect args. The CPU skips lists no visitor in the source can reach, so a frame makes only the draws it needs. Gear follows the current clip; the clip is remapped to the character's proportion; idle offsets are an id hash over 8 s. Culling is for the camera passed to `Draw`, so off-screen visitors cast no shadows. `VisitorRendererTests` covers the four checks plus LOD and frustum culling, female clip remapping and an on-screen render.
- [ ] 5.3 Add `VisitorAttachPoints` and turn blending (−1…1); verify with play-mode tests that riders placed on a Quad chair and a T-bar carrier do not overlap the chair, bar or neighbours at sampled frames across height scales 0.94 and 1.06, and a turn amount of 0.5 gives a pose between straight and full right

## 6. Integration check

- [ ] 6.1 Build `VisitorGallery.unity` (20 characters × 11 poses, a Quad chair and a T-bar with riders, a skier and boarder pair at the default camera distance, a "Randomise colours" button of at least 44 px usable by click or tap); verify in review screenshots that characters read apart, skier and boarder are told apart at game distance, and randomising changes colours of every visitor
- [ ] 6.2 Add 3,000 visitors in mixed poses to a profiling scene and measure with the Windows Mono profiling player on the Medium tier; verify drawing them takes at most 1.5 ms CPU and 1.5 ms GPU per frame, tuning LOD distances if not, and record the result under this task

## Workflow follow-up

- Follow up with the visitor simulation change (visitor generator, movement, queues, boarding) that uses `VisitorAppearanceGenerator` and feeds `VisitorRenderer`.
- Issue #11 (ski school) can build its male and female teachers on this rig with fixed orange suit colours.
- Archive this change after review, and sync `visitor-character-catalogue`, `visitor-character-models` and `visitor-character-animation` into `openspec/specs/`.
