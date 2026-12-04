# Design

## Context

See proposal.md for why. `docs/visitors.md` §2 defines the look fields (sex, sport, colour set, outfit style, palettes); `docs/engine.md` §7 says skiers are drawn with `Graphics.RenderMeshIndirect`, a few LOD meshes and clothing colours as palette indices, and §10 gives visitor and carrier rendering 2 ms per frame. `Mogul.Simulation/Visitors/` and `Mogul.Presentation/Visitors/` exist but are empty. Lift specs already give attach points: a fixed sitting point per chair place (`chair-lift-models`, `detachable-lift-models`) and a ridden carrier pose 0.6–0.9 m above the snow (`tow-lift-models`). All shaders use the shared `MogulPalette.png` atlas. Other asset changes build models in Blender through the MCP server with `build_*.py` scripts saved next to the `.blend` (LFS).

Constraints: `Mogul.Simulation` is plain deterministic C# with no Unity scene types; thousands of visitors must be animated, so a `SkinnedMeshRenderer` and `Animator` per visitor is ruled out.

## Goals / Non-Goals

**Goals:**
- A catalogue and a deterministic appearance generator in `Mogul.Simulation` that the visitor generator and saves use later without touching assets.
- One shared rig, one material and one draw call per character mesh per LOD, whatever the number of visitors.
- A renderer API that later simulation-to-presentation code feeds with plain per-visitor data (position, heading, pose, turn, time, look).

**Non-Goals:**
- Moving visitors, queues, boarding logic, falls, picking a visitor.
- Children, non-skiers, ski-school teachers (they can reuse the rig and the regions later).
- Shadows from LOD2 visitors and any cloth or hair simulation.

## Decisions

### 1. Catalogue and look in the simulation

`Mogul.Simulation/Visitors/Appearance/`:
- `VisitorSex { Female, Male }`, `VisitorSport { Ski, Snowboard }` (the visitor profile's `None` sport is out of scope here), `OutfitStyle { TwoPiece, OnePiece, Baggy }`, `ClothingPalette { Classic, Bright, Earth, Rental }`, `ColourRegion { Jacket, Trousers, Headwear, Accent, Equipment, Skin, Hair }`.
- `VisitorCharacter` readonly struct: `Id`, `Sex`, `Sport`, `Style`, `Headwear`. `VisitorCharacterCatalogue.All` (20) and `Get(id)`. Ids are fixed strings `visitor.{sex}.{sport}.{nn}` (e.g. `visitor.female.snowboard.02`), pinned by a test, for save stability.
- `VisitorAppearance` readonly struct: `CharacterId`, `Palette`, `byte[7]`-equivalent fixed fields of palette swatch indices (one per region), `HeightScale` (0.94–1.06). It is a small value type the visitor record stores and saves.
- `VisitorPalettes` holds the swatch index lists per clothing palette, the jacket-allowed subset (bright and strong colours, no white), and the skin and hair lists.

*Alternative:* store RGB colours. Rejected: palette indices are what the shader reads, and they keep the save small and the art direction in one place.

### 2. Appearance generator

`VisitorAppearanceGenerator.Create(VisitorSex sex, VisitorSport sport, bool rental, ulong seed)` uses its own small seeded PRNG (SplitMix64), not `System.Random` or `UnityEngine.Random`, so results are the same on every platform and version.

1. Character: uniform among the catalogue entries with that sex and sport.
2. Palette: rental → Rental. Otherwise weighted: snowboarders Earth 45 / Bright 35 / Classic 20; skiers Classic 45 / Bright 40 / Earth 15.
3. Jacket from the palette's jacket subset; trousers from the palette excluding the jacket colour; headwear and accent from the palette or from Classic neutrals (black, grey, white) at 50%; equipment from Bright plus Classic.
4. Skin and hair from their lists, uniform.
5. Height scale uniform in [0.94, 1.06].

The weights and lists are `const`/`static readonly` on the generator so the tests and later balancing find them in one place.

### 3. One rig, baked into a bone texture

All 20 characters share one humanoid skeleton of about 24 bones plus one gear bone per hand and one per foot. Women and men use the same bone hierarchy with two rest proportions (female and male), so every clip is authored once and retargeted to both. Height scale is a uniform per-instance scale.

Clips are sampled at 30 fps and baked into one `RGBAHalf` **bone texture**: each row is one frame, holding a 3×4 matrix per bone for each proportion. All clips for both proportions fit in about 2,000 rows × 3 × 28 pixels, well under 1 MB. The vertex shader skins each vertex from four bone weights by reading two frames and blending them, plus a second clip for pose transitions and turn blends.

*Alternative:* vertex animation textures per mesh. Rejected: 20 characters × 3 LODs × 11 clips would multiply texture memory, and every new character would need a new bake. With bone textures a new character is just a skinned mesh.

*Alternative:* `SkinnedMeshRenderer` with GPU skinning. Rejected: one renderer and Animator per visitor costs far more than 2 ms at a few thousand visitors.

### 4. Clips and gear

Clips: `Stand_Hold`, `Walk_Carry`, `Rest_Stand`, `Rest_Sit`, `Ready`, `Ride_Button`, `Ride_TBar`, `Ride_Chair`, `Run_Straight`, `Run_Left`, `Run_Right`, each in a ski and a snowboard version where the stance differs (all except the two rest clips), so 20 clips.

Gear is separate meshes skinned only to the gear bones: `Skis_OnFeet`, `Skis_Carried` (skis and poles on the shoulder), `Poles_InHands`, `Board_OnFeet`, `Board_Carried`. Each clip names which gear meshes it shows; the renderer draws them as extra instanced draws with the same per-instance data. Rest clips draw no gear. Turn blending samples `Run_Straight` and `Run_Left` or `Run_Right` by the turn amount (−1…1).

`VisitorAttachPoints` gives the root offset from a chair place's sitting point and from a tow carrier's hand point for the ride clips, so presentation code can place a rider by the lift's own transforms.

### 5. Colour regions in the mesh

Each vertex carries its colour region in the vertex colour's R channel (0–6, and 7 for fixed-colour parts whose swatch is in G). The shader reads the instance's seven palette indices and samples `MogulPalette.png` at the swatch's UV. One material, `Visitor.mat` on shader `Mogul/Visitor`, lit like `Mogul/SnowLit` without snow.

### 6. Instanced renderer

`Mogul.Presentation/Visitors/VisitorRenderer` holds a `GraphicsBuffer` of `VisitorInstance` structs (position, yaw, scale, character index, clip A, time A, clip B, time B, blend, seven palette indices packed in two uints). Each frame:
1. A compute pass culls instances against the camera frustum and picks LOD0 (< 40 m), LOD1 (< 120 m) or LOD2 by distance, appending instance indices into one append buffer per character mesh per LOD and per gear mesh.
2. `Graphics.RenderMeshIndirect` draws each non-empty list: 20 characters × 3 LODs + 5 gear × 3 LODs = 75 possible draws, most empty in practice.

Per-instance time offsets come from the visitor id hash, so idle loops are out of step. Pose changes set clip B and blend over 0.2 s.

`IVisitorRenderSource` is the input interface (count and a span of instances); the gallery and later the simulation presenter implement it.

*Alternative:* a GameObject per visitor with `MaterialPropertyBlock`s. Rejected: too slow for thousands.

### 7. Blender authoring

`art/blender/characters/visitors/visitors.blend` (LFS) with `build_*.py` scripts: a base female and male body on the shared rig, clothing kits per outfit style and headwear set, combined into the 20 characters; three LODs (LOD0 ≤ 1,500 triangles with gear, LOD1 ≤ 500, LOD2 ≤ 150); clips authored on the rig in Blender actions. Export one FBX per character (`Visitor_{Id}.fbx`, LODs as child meshes), one `VisitorGear.fbx`, and one `VisitorClips.fbx` with all actions on the rig. An editor importer bakes the clips into `VisitorBones.asset` (bone texture plus clip table) and builds `VisitorCharacterSet.asset` mapping catalogue ids to meshes.

Palette swatches added to `MogulPalette.png` if missing: the Bright and Earth clothing colours, the Rental colours, 6 skin tones and 6 hair colours.

### 8. Verification

- Edit-mode tests: catalogue counts and pinned ids; every character's style and headwear combination unique per sex; generator determinism, matching character, palette weights on 1,000 samples, jacket rules, 100-sample variety; all swatch indices valid.
- Editor asset tests: every catalogue id has three LOD meshes within budget; every vertex has a region 0–7; all clips exist for both sports and bake into the bone texture; heights at scale 1.0 within the spec ranges; only `Visitor.mat` is used.
- Play-mode tests: riders on a Quad chair and a T-bar carrier, checked for clipping by mesh-bounds overlap against the chair, bar and neighbours at sampled frames; per-instance colour change touches no material.
- `VisitorGallery.unity`: 20 characters × 11 poses in a grid, a Quad chair and a T-bar with riders, a skier and boarder pair at default camera distance, and a "Randomise colours" button (click or tap, 44 px target).
- Profiling scene with 3,000 visitors in mixed poses measured with the Mono profiling player on the Medium tier.

## Risks / Trade-offs

- [Gear clipping on carried skis or in the chair with tall riders] → Height scale is limited to ±6%, and the clipping tests run at both ends of the range.
- [Bone texture skinning cost on integrated GPUs] → Four weights per vertex at LOD0, two at LOD1, one at LOD2; LOD distances are constants that the profiling task tunes.
- [Twenty characters still read as clones at close range] → Skin, hair and height vary per visitor on top of character and clothing; the gallery review checks the line-up.
- [Retargeting one clip set to two proportions shows foot sliding] → Clips are authored on the male rig and corrected on the female rig in Blender before baking; the walk speed per proportion is stored in the clip table for the later movement code.

## Migration Plan

No visitors or saves with visitors exist yet. To roll back, delete `Visitors/Appearance/`, `Presentation/Visitors/` contents, the visitor content folders and the added swatches.

## Open Questions

- Exact LOD distances and whether LOD2 visitors cast shadows: tuned in the profiling task without changing the specs.
- Whether skin and hair should later be fixed per character instead of per visitor: the regions stay either way.
