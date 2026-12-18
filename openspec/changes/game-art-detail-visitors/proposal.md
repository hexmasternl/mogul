# Proposal

> GitHub issue: [#154 3D detail: 20 redesigned visitor characters with randomised clothing colours](https://github.com/hexmasternl/mogul/issues/154)

## Why

Visitors are the most numerous thing on screen, and today they read as blocky figures: plain tubes with one flat colour per region, paddle hands and no recognisable clothing parts. The look-and-feel standard ([docs/look-and-feel.md](../../../docs/look-and-feel.md) §7.1, §8.8) was approved on 2026-12-18 after a pilot that rebuilt all 20 designs: at the closest game camera the crowd reads as different people in real winter clothing. This change brings the production figures to that level. It is a sub-issue of #151 (all 3D elements to the look-and-feel level).

## What Changes

- **Rebuild the 20 visitor figures** (per sex 7 skiers and 3 snowboarders) from the §8.8 recipe in `art/blender/characters/visitors/`: jacket wider than the body with flared hem, stand-up collar, accent shoulder yoke, zip and hip pockets with accent flaps (quilted down on 4 designs, a stowed hood roll when no hood is worn); trousers looser than the legs and gathered over the boots (baggy wider, hem over the boot); mittens with a gauntlet and a thumb; ski boots with buckles, softer snowboard boots; a head with jaw, nose and ears and no facial features; hair styles and beards; helmet with vents and goggles, beanie with turn-up and bobble, cap with peak, open hood; sunglasses; backpack.
- **Rebuild the gear**: skis with sidecut, raised tip and tail and bindings on a plate; poles with tapering shaft, grip and basket; snowboard with raised nose and tail, base plates, highbacks and straps. Gear stays separate meshes on the existing gear bones.
- **The 20 designs** follow the §8.8 table (cut, headwear, hair, extras). Quilted down is a variant of the two-piece cut. Ids, builds, hair and beards stay as in today's catalogue.
- **Nothing in the contract with the game changes**: same ids, seven colour regions, fixed swatches, 24 body bones plus 4 gear bones in the same order, the 22 baked clips, the FBX names and the look generator (a seed gives the same look as before).
- **Shading**: fabric smooth-shaded and matte, fixed parts and equipment flat-shaded with sharp edges, and equipment, helmets and lenses glossy, through a per-vertex gloss value in the one shared `Mogul/Visitor` material. No new materials or textures.
- **New budgets** (look-and-feel §5): with gear at most 3,000 / 900 / 250 triangles at LOD0 / LOD1 / LOD2, plus a **card** in the jacket colour at overview distance. Pilot designs over budget are trimmed (pocket boxes on quilted designs, one torso ring) before any budget moves.
- **Drawing budget kept**: 3,000 visitors in view within 1.5 ms CPU and 1.5 ms GPU on Medium. LOD0 is tried up to 60 m (today 40 m) and moves back closer if the budget is not met.
- **Lift fit re-checked**: riders still fit the T-bar, button and chair carriers.
- **Review set** (§8.10, visitor part): each design posed, new next to current in the same colours; one design in eight random looks; a 36-visitor crowd from the game camera at 40 m at true pixel size; a triangle report.
- **Docs**: visitors.md §2 drops "being rebuilt" and describes the new figures as current.

Out of scope: the staff uniforms on this figure (#155, `game-art-detail-staff-uniforms`, built on top of this change); the shared detail kit, detail atlas and review stage of #152 (this change needs only the review set); a fabric detail texture; child characters and the Kids palette; new clips; night lighting (visitors do not light up, look-and-feel §6.1). This is art polish of an MVP element (game plan §15), not new gameplay. No interaction changes, so the touch and desktop rules are unaffected.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `visitor-character-models`: *Levels of detail and budgets* moves to 3,000 / 900 / 250 with a far card; *Alpine style* becomes the look-and-feel style (matte smooth fabric, flat glossy equipment, no facial features, still one material); new requirement *Winter clothing and gear detail* with the §7.1 must-haves.
- `visitor-character-catalogue`: new requirement *Design extras per character* (cut variant, headwear, hair and extras per id as in look-and-feel §8.8), with the ids, colour regions and generator unchanged.

## Impact

- **Art scripts**: `art/blender/characters/visitors/visitor_kit.py`, `build_visitors.py`, `export_visitors.py`, `report_visitors.py`, plus the review renders; `animate_visitors.py` only for the pose solver used by the review and the lift fit.
- **Models**: the visitor and gear FBX files in `game/Assets/Mogul/Content/Models/` are re-exported with the same names; the baked bone texture is re-baked.
- **Unity**: `Presentation/Shaders/Visitor.shader` (per-vertex gloss), `Presentation/Visitors/VisitorRenderer.cs` and `VisitorCull.compute` (card level, LOD0 distance), `VisitorCharacterSet` (fourth level).
- **Specs**: `visitor-character-models`, `visitor-character-catalogue`. The drawing budget in `visitor-character-animation` is unchanged and is re-measured.
- **Docs**: `docs/visitors.md` §2.
- **Depends on**: #152 (`game-art-detail-foundation`) only for the shared review set; the figure does not need the detail atlas. **Followed by**: #155 staff uniforms.

## Assumptions & open questions

- **Card distance**: assumed from about 600 m (the overview band of look-and-feel §3); tuned in the drawing-budget check.
- **LOD0 distance**: look-and-feel §5 says "up to about 60 m for people", today it is 40 m. Assumed: try 60 m, fall back to 40 m if the drawing budget is not met.
- **Gloss without a new material**: assumed as a per-vertex value in the free blue channel of the vertex colour, read by `Mogul/Visitor`.
- **No baked AO on visitors**: look-and-feel §8.1 asks for vertex AO on every model, but visitors are skinned and animated, so AO baked in the T-pose would be wrong in most poses. Assumed not done for visitors; open question for the team.
- **Fit on lifts**: the wider jacket may clip through chair backs or T-bars; assumed fixed by small pose or seat offsets, not by narrowing the figure.
- **Order with #155**: staff reuse this figure, so this change is applied first.
- **Open (look-and-feel §10)**: a closer inspection zoom (20 m) would show LOD0 better.
