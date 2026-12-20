# Proposal

> GitHub issue: [#170 3D detail: trees, rocks and forest-edge cover](https://github.com/hexmasternl/mogul/issues/170)

## Why

The forest and the rocks fill most of every view of the mountain, yet they are still the first-round models: spruces and pines built from solid snowy cones, larches from plain sticks, and boulders as smooth faceted lumps without surface texture. Once the buildings, lifts and visitors are converted to the approved look-and-feel level (`docs/look-and-feel.md`, approved 2026-12-18), the mountain itself would look unfinished. Look-and-feel §7.12 sets the target for nature, §5 its budgets, and the foundation (#152, `game-art-detail-foundation`) provides the kit, atlas, materials and review set. This change converts nature, the last group in the suggested order (§10).

## What Changes

- **Spruce and pine rebuilt** (`art/blender/trees.py`): LOD0 from layered branch cards along each whorl, each card carrying a **needle** cell of the detail atlas with alpha-tested edges, so the outline is irregular and light filters through; a trunk with a **bark** cell; snow modelled on the upper side of each branch card as a thin cap. LOD1 keeps the silhouette with fewer, larger cards. Same 8 trees, names, heights, shapes and seeds.
- **Larch rebuilt bare**, as `terrain-cover` requires: branches with **twig** cards (fine alpha-tested twigs, no needles), bark, and snow along the branch tops.
- **Impostor kept**: the same crossed quad and 8-slot `TreeImpostors.png`, re-rendered from the new LOD0s so far trees match near ones.
- **Rocks rebuilt** (`art/blender/rocks.py`): the 4 boulders and 2 outcrops keep their layouts but get broken, faceted shapes with bevelled fracture edges, a **rock strata** cell of the detail atlas and **lichen** patches; snow on upward faces through the shared snow look as today.
- **Small cover, new**: 3 shrubs (dwarf mountain pine, juniper, alpine rose) and 2 fallen logs (`art/blender/nature/small_cover.py`), placed at forest edges and in clearings by a new seeded base-map pass. Shrubs poke through thin snow and sink under deep new snow; logs collect snow on top. Small cover is decoration: it never blocks building, is not charged, and goes when its host tree or rock is removed or when it lies on built ground.
- **One nature detail material** for trees, shrubs and logs: the foundation's palette detail material with alpha clip and the shared snow coverage on upward faces, instanced; rocks move to the foundation's snow-collecting detail variant (no standing snow). The `_BaseColor` tint used by the clearing highlight keeps working.
- **New detail atlas cells** in the foundation's free cells: needles, twigs, bark, rock strata, lichen (needles and twigs with an alpha cutout).
- **Trees collect snow**: standing snow on branches from the start of a game, more on the upper sides as new snow falls, like roofs and boulders.
- **Budgets** (§5): spruce and pine 2,500 / 750, larch 2,000 / 600, impostor 4 triangles; rocks (not in §5) boulder 800 / 240, outcrop 2,500 / 750; shrub 300 / 90; log 400 / 120.
- **Measurement**: `TerrainTreeRenderer` CPU time and the forest's GPU time (alpha-tested overdraw and shadows) on the full base map, before and after, day and night, against the "Terrain, trees, buildings" 4 ms budget; LOD0 switch distance moves closer first if needed.
- **Review set** (§8.10) for trees, rocks and small cover, including a forest edge and a rock field from the game camera at 40 / 150 / 350 m, and a night view.
- Docs: `docs/engine.md` ("Trees and rocks": the nature material, small cover, the measurements) and `docs/look-and-feel.md` §7.12 / §5 (rock and small-cover budgets).
- Tree and rock positions, kinds, counts and indices do not change; no save format or balance changes.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `terrain-cover`: "Snow-laden trees" takes in the detailed branch look (needle and twig cards, bark, snow on the branch tops, the kept impostor) and the new budgets; boulders and outcrops gain the strata, lichen and faceted look; a new requirement adds small cover at forest edges as decoration that never blocks building; "Cover is part of the base map" includes small cover generated without moving existing cover.
- `snow-cover`: trees collect new snow on their branches; shrubs are buried by deep new snow.

## Assumptions & open questions

- **Assumption:** larches stay bare in winter (the `terrain-cover` spec and real larches); the issue's needle texture applies to spruce and pine, larches get a twig texture.
- **Assumption:** trees, shrubs and logs share one new nature detail material (palette detail with alpha clip and snow coverage), rocks use the foundation's snow-collecting detail variant; nature keeps a handful of instanced materials.
- **Assumption:** rock, shrub and log budgets (not in look-and-feel §5) are boulder 800 / 240, outcrop 2,500 / 750, shrub 300 / 90, log 400 / 120; this change adds them to §5.
- **Assumption:** small cover is decoration, not removable saved cover: generated on its own seeded channel (so tree and rock positions and indices, and `game-play-forest-management`'s planted-tree indices after them, stay valid), each item bound to a host tree or rock, hidden when the host goes or when it lies on built ground. No save-format change and no price.
- **Assumption:** shrubs sink with new snow and are fully hidden at 30 cm (tunable).
- **Open:** if alpha-tested branches cost too much GPU time on Medium or Low (overdraw, shadow pass), the LOD0 switch distance moves closer first; Low may switch to LOD1 earlier.
- **Open:** dynamic snow on trees (shader coverage) is the assumption; modelled standing snow only is the fallback if it costs too much, in which case the `snow-cover` delta for trees is dropped.
- **Open:** order with `game-play-forest-management` (#71): both touch `TerrainTreeRenderer`; planted saplings use the same prefabs scaled, so whichever lands second re-runs the forest measurement.

## Impact

- Blender: `art/blender/trees.py`, `art/blender/rocks.py` on the shared `detail_kit` and finish step; new `art/blender/nature/small_cover.py`; new atlas cells in `art/blender/detail_atlas.py`; re-rendered `TreeImpostors.png`.
- Unity: re-exported FBX files in `Content/Models/Nature/`, new shrub and log models and prefabs, a nature detail material (alpha clip, snow coverage) next to the foundation's materials, `Editor/Import/ModelImport.cs` (nature remaps, LOD heights for small cover), `TerrainTreeRenderer` (a small-cover layer with host-bound hiding), the base-map generator (`ObjectPasses`, `MapAudit.Cover`) with a small-cover pass on its own channel, `BaseMapWriter` / `BaseMapDefinition` and the committed base map (small-cover list only).
- Tests: model budget and LOD tests for nature, a base-map test that trees and rocks are unchanged, small-cover placement and hiding tests, snow tests, and a forest frame-time test on the full base map.
- Docs: `docs/engine.md`, `docs/look-and-feel.md`.
- Depends on `game-art-detail-foundation` (#152). Related to `game-play-forest-management` (#71). Outside MVP scope (§15) as an art pass; part of #151.
