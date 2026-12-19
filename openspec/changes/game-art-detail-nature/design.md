# Design

## Context

Trees and rocks are terrain tree instances of LODGroup prefabs, drawn by `TerrainTreeRenderer` (256 m cells, `Graphics.RenderMeshInstanced`, about 54,000 instances on the base map). Today:

- `art/blender/trees.py`: Spruce A–C, Pine A–C, Larch A–B, LOD0 / LOD1 plus a crossed-quad impostor (LOD2) from `TreeImpostors.png` (8 slots of 256 × 512). Budgets 1,500 / 500 (larch 1,200 / 400). Faces painted with palette swatches, including the modelled snow. Material: the shared `Mogul/Palette` (instanced). LOD heights `ModelImport.NatureLodHeights` = 0.15 / 0.025 / 0.002.
- `art/blender/rocks.py`: Boulder A–D and Outcrop A–B, LOD0 / LOD1 (400 / 120, 1,500 / 400). Split per swatch on import into per-swatch `Mogul/SnowLit` materials with no standing snow (`MogulRockSnow_<swatch>`). LOD heights 0.05 / 0.002.
- The clearing highlight tints instances through `_BaseColor` / `_Color` in a property block and puts a ring under them.
- The base-map generator places trees and rocks in `ObjectPasses.Trees` / `.Rocks`, each on its own RNG channel of the base seed; the result is committed.

The foundation (`game-art-detail-foundation`) provides `detail_kit.py`, the finish step (UV0 palette, UV1 `Detail` in metres, `AO` colour with R = AO and G = detail kind), the AO bake, the 4 × 4 detail atlas as a texture array with free cells, `Mogul/PaletteDetail` and a detail variant of the snow-collecting roof material, the review set and the triangle report.

## Goals / Non-goals

**Goals:** the §7.12 look for trees, rocks and small cover; the §5 tree budgets; trees keep or improve their frame cost; tree and rock positions and indices unchanged; the clearing highlight and the impostor keep working.

**Non-goals:** new species or forest layout, deciduous trees, wind animation, the terrain surface, the shacks, tree planting and clearing tools (`game-play-forest-management`).

## Decisions

### 1. Branch cards, not solid cones

Spruce: per whorl, 5–8 branch cards fanning out and drooping (the existing `_frond` placement and seeds), each a bent strip of 2–3 segments, double-sided, with the `needles` atlas cell mapped along it. The card's alpha cutout gives the ragged outline. A thin **snow cap** lies on the upper side of each card as its own strip (8–15 cm above the card, 60–80 % of its width, `snow` kind), so snow sits on the branches and the needles show underneath. Pine: the same cards grouped in the existing cushion clusters at the limb ends, with a longer-needle variant of the cell (UV offset in the same cell). Larch: bare branches as thin tubes (4 sides) with `twigs` cards at their ends; snow strips along the upper side of the main branches only.

Trunks: tube with the `bark` cell, 6 sides at LOD0, 4 at LOD1, visible below the crown and through gaps.

LOD1: about a third of the cards, each larger, so the silhouette and the snow read the same; no separate snow strips (snow painted into the card's upper half by the snow coverage). Alternatives: keep solid cones with a needle texture (rejected: no irregular outline, the thing §7.12 asks for), or modelled needles (far over budget).

### 2. One nature detail material

Trees, shrubs and logs share **`MogulNatureDetail`**: the foundation's `Mogul/PaletteDetail` with an alpha-clip keyword (cutoff 0.5, both faces, alpha from the atlas cell's alpha) and the shared snow coverage from `MogulSnow.hlsl` on upward faces (as `Mogul/SnowLit` does), instanced. The alpha-clip keyword is enabled on this material only, so buildings never pay for it. Rocks move from the per-swatch `MogulRockSnow_*` materials to the foundation's snow-collecting detail variant with no standing snow, so they no longer need splitting per swatch (`SplitRockBySwatch` goes). Both keep `_BaseColor` for the highlight tint. The impostor keeps `MogulImpostor`.

Alternative: separate materials for cards and trunks (opaque trunks are cheaper). Rejected for now: it doubles draws per tree prototype and LOD; revisit only if the measurement shows the clip cost on trunks matters.

### 3. New atlas cells

Added to the foundation's free cells, each with its real-world tile size in the atlas table:

| Cell | Pattern | Alpha | Tile |
| --- | --- | --- | --- |
| `needles` | Dense short needle strokes along the card, darker at the base, a ragged edge | Cutout at the card's edges and gaps | 0.6 m |
| `twigs` | Fine branching twigs (larch, shrubs) | Cutout | 0.6 m |
| `bark` | Vertical plates and furrows (spruce grey-brown, pine red-brown upper trunk by palette) | Opaque | 1.0 m |
| `strata` | Layered bands with cracks, slightly tilted, plus fine grain | Opaque | 2.0 m |
| `lichen` | Soft round patches, used as a second tint on rock faces | Opaque | 1.5 m |

If the foundation's free cells run out, `lichen` is folded into `strata` as a mask variant. Cards map their cell along the card (not the planar `Detail` projection), which is a documented exception to the foundation's UV1 rule for nature only; the real-world scale still holds.

### 4. Rocks

Same layouts and seeds (convex hulls of noisy superellipsoids cut by cleavage planes), with more cuts at LOD0 and a 3–6 cm bevel on fracture edges so they catch the light. Faces get the `strata` cell oriented along each rock's bedding plane (one random tilt per rock), `lichen` on 10–25 % of the side faces as patches (palette `lichen-green` / `lichen-yellow` swatches added if missing), the existing dark-rock patches kept. AO baked per §8.4 with the 1.2 m distance; contact with the ground darkened by weathering. Budgets boulder 800 / 240, outcrop 2,500 / 750 (today 400 / 120 and 1,500 / 400).

### 5. Small cover is decoration bound to a host

Small cover is **not** added to the terrain's tree instance list. Doing that would shift the indices of the removed-cover set and of `game-play-forest-management`'s planted trees, and would make every shrub a priced, saved obstacle. Instead:

- A new generator pass `ObjectPasses.SmallCover` on its own RNG channel places shrubs and logs at forest edges and in clearings: for a sample of edge trees (trees with fewer than N neighbours within 12 m on one side), 0–3 items within 1.5–5 m, never on roads, paths, the valley floor, the apron, or within 6 m of a shack; logs only below 2,000 m; shrubs also among boulders above the treeline (dwarf pine, juniper). Each item stores its kind, position, rotation, scale and **host** (the tree or rock index).
- The list is committed with the base map (a small `SmallCover.bytes` next to `BaseHeights.bytes`). The existing tree and rock passes are untouched, so the audit proves they are byte-identical.
- `TerrainTreeRenderer` draws small cover as extra prototypes in the same cells. An item is hidden when its host has been removed (the renderer already learns of removals through `TreesCleared` / `RocksCleared` and matches by world position) or when it lies inside built ground (slope outlines, building footprints, lift corridors, flattened areas), checked on load and on every cover-removal event, never per frame. Nothing is saved: the hidden set is derived from the saved state.
- Small cover never blocks placement and never appears in a quote.

Budgets: shrub 300 / 90, log 400 / 120; no impostor, culled at a screen height of about 0.01 (a 1.5 m shrub at about 250 m).

### 6. Snow

- **Trees**: the standing snow (modelled caps and strips) stays from the start of a game; the material's snow coverage adds snow on the upward faces of cards and caps with new snow, using the same formula and rate as roofs, so the forest whitens with a snowfall. Susceptibility per tree comes from the snow mask at its position, as for the ground.
- **Rocks**: unchanged behaviour (upward faces fill with new snow, sides stay clear).
- **Shrubs**: a vertex offset in the nature material sinks shrubs into the ground by `new snow cm / 30 cm × their height`, so they poke through thin snow and are gone at 30 cm; vertex colour B marks shrub vertices (0 elsewhere). Logs collect snow on top like rocks.
- **Night**: the snow tint follows the shared snow shader's night tint; nature never emits light.

### 7. LOD and performance

LOD heights stay (0.15 / 0.025 / 0.002 for trees); at 0.15 a 15 m tree is LOD0 only within about 90 m, so the extra cards cost only near the camera. Shadows: LOD0 and LOD1 cast (with alpha clip in the shadow pass), the impostor does not, as today. The measurement uses the full base map at the default camera, at 40, 150 and 350 m and the overview, on the Medium tier, recording `TerrainTreeRenderer` CPU time (rebuild and draw), GPU frame time, draw calls and triangles, before and after. If the budget breaks: first move LOD0's transition (0.15 → 0.2), then drop shadow casting on LOD1, then reduce cards on LOD1. Low tier: LOD bias moves LOD1 closer.

### 8. Highlight and previews

The highlight tint goes through `_BaseColor`, which the nature and rock materials keep, so pending clears still show amber on the new models; small cover bound to a highlighted host is tinted with it. Build thumbnails do not show nature.

### 9. Implementation notes (decisions taken while applying)

- **Atlas cells folded.** The foundation's atlas had only two free cells. Cell 14 `needles` holds three stripes: short needles, long pine needles and larch twigs (`mb.NEEDLE_STRIPES`). Each card stays `NEEDLE_INSET` inside its stripe, and the cell leaves transparent gutter rows at every stripe edge so mips do not bleed between stripes. Cell 15 `strata` also serves as bark (turned along the trunk). `lichen` is not a cell; it uses the existing palette swatch.
- **No new swatches.** The palette atlas has no free cells, so `lichen-green` / `lichen-yellow` were not added. The existing `lichen`, `bark`, `bark-red`, `larch-twig` and `pine*` swatches are used, and `lichen-yellow` is dropped.
- **Lichen at 10–15 %** of the side faces (not 25 %), ranked by noise. Brighter shares read as paint.
- **`Mogul/SnowLitDetail` instead of `Mogul/PaletteDetail`.** The snow-collecting detail shader gained the `_MOGUL_ALPHA_CLIP` keyword, `_Cull`, the clip in every pass, and the shrub sink. Rocks share `MogulRockDetail` on the same shader with no standing snow.
- **LOD1 keeps simple snow strips** rather than painting snow into the card's upper half, so the snow reads the same at the hand-over.
- **Small-cover host stored by position**, not by index. The generator's tree order differs from `BaseMapDefinition.BuildCover`'s, so `SmallCoverVisibility` matches hosts within 0.25 m.
- **Built ground via the cleared cover.** Every construction (slope, building, lift, flatten) and every loaded save already clears the trees and rocks under it, so small cover hides through its host or through a cleared tree or rock within 4 m. It does not test the outlines themselves.
- **Performance (6.6).** Day views at 40 m broke the budget: 7.70 ms GPU-synced against 5.21 ms. Levers 1 (LOD0 0.15 → 0.2) and 2 (only LOD0 casts shadows) brought it to 6.07 ms, with the other views at or below the baseline. Lever 3 was not needed.
- **Review scope trimmed (7.1).** One model per kind (Spruce_A, Pine_B, Larch_A, Boulder_A, Outcrop_B, Shrub_Pine, Log_A). There are no old/new pairs and no forest-edge or rock-field scene.
- **Follow-ups from the design critic:**
  - The spruce top reads as a thin spindle.
  - Larch branches are V-shaped ribbons.
  - Pine snow strips float as wide sheets.
  - Lichen covers whole facets.
  - Strata contrast is weak.
  - The bare and Heavy review views are identical for nature, because its snow is in the body mesh rather than in `SnowCap` objects.

## Risks / Trade-offs

- **Alpha-tested overdraw** in dense forest on integrated GPUs → measured explicitly; LOD0 distance and Low-tier LOD bias are the levers.
- **Atlas cells**: five new cells may exceed the foundation's free cells → `lichen` folds into `strata`.
- **Small cover on built ground** if the built-ground check misses a case → the check uses the same outlines that clearing uses; a test places every kind of construction over small cover.
- **Order with `game-play-forest-management`**: planted saplings will use the new prefabs scaled; the forest measurement is re-run by whichever change lands second.

## Assumptions & open questions

Carried from the issue: larches bare with twigs; one nature material; rock, shrub and log budgets; small cover as host-bound decoration without saving; shrubs gone at 30 cm. Open: GPU cost of alpha clip on Medium and Low; dynamic tree snow versus static (fallback: static only, dropping the tree part of the `snow-cover` delta); order with #71.
