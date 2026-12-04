# Proposal

> GitHub issue: [#13 [3D] - Visitor characters: recolourable skiers and snowboarders with animations](https://github.com/hexmasternl/mogul/issues/13)

## Why

The resort has lifts, buildings and terrain, but nobody to use them. MVP item 5 (game plan §15, "basic skier simulation") and every visitor feature after it need visible people: skiers and snowboarders who stand in the village, ride lifts and come down the pistes. `docs/visitors.md` §2 already defines how a visitor looks (body by sex, sport, colour set from palettes, outfit style), and `docs/engine.md` decides they are drawn instanced from palette indices. This change makes the characters, their poses and the appearance data, so the simulation changes can put visitors in the world without waiting for art.

## What Changes

- Add a catalogue of **20 visitor characters**: 10 men and 10 women, of each sex 7 skiers and 3 snowboarders, each with a fixed id, sex, sport and outfit style. Characters of the same sex differ in build, hair or headwear and outfit cut (two-piece, one-piece, baggy).
- Add **recolourable clothing**: every character has the same colour regions (jacket, trousers, headwear, accent, skis or board, plus skin and hair). Each visitor picks a colour per region from the shared palette, with no extra material per visitor.
- Add **low-to-mid poly models** made in Blender at real scale on one shared rig, with skis and poles or a snowboard, and three levels of detail.
- Add **poses and animations** for every character: standing while holding the gear, walking while carrying it, resting without gear (standing and sitting), standing ready with the gear on, riding a tow lift (Button lift and T-bar), sitting on a chairlift, and skiing or boarding (straight run, left turn, right turn). Riders fit the existing chair sitting points and tow carrier ridden heights.
- Add a deterministic **appearance generator**: given sex, sport, a rental flag and a seed, it picks a matching character, a palette by the rules of `docs/visitors.md` §2, a colour per region and a small height variation.
- Add **instanced drawing** of visitors: each instance has its own character, colours, pose, animation time and LOD, drawn with no per-visitor GameObject, within the visitor rendering budget.
- Add a **gallery scene** with every character in every pose and a button to randomise colours, for review.
- Not included: children and the Kids palette, non-skiing companions, ski-school teachers (issue #11, which can reuse this rig and colour regions), falls, skill-dependent skiing styles, visitor movement, queues, lift boarding logic, picking a visitor and its details panel, and group colour matching.

## Capabilities

### New Capabilities

- `visitor-character-catalogue`: the 20 characters as data (id, sex, sport, outfit style), the colour regions and palettes, and the appearance generator that turns sex, sport and a seed into a visitor's look.
- `visitor-character-models`: what visitors look like: real scale, distinct characters, equipment per sport, colour regions on one shared material, levels of detail and budgets.
- `visitor-character-animation`: the poses each character can show, how gear follows the pose, fitting riders to lift carriers, and drawing thousands of animated visitors within the budget.

### Modified Capabilities

None. Riders use the sitting points of `chair-lift-models` and `detachable-lift-models` and the ridden pose of `tow-lift-models` as they are specified.

## Impact

- **Simulation** (`Mogul.Simulation/Visitors/`): character catalogue, `VisitorAppearance` value type, palette rules and the appearance generator. Plain deterministic C#, saved with the visitor later.
- **Presentation** (`Mogul.Presentation/Visitors/`): a baked-animation instanced renderer, the visitor shader (palette lookup and GPU skinning from a bone texture) and pose and attach-point helpers.
- **Content**: Blender sources in `art/blender/characters/visitors/` (LFS), FBX exports, baked animation textures and a character set asset in `game/Assets/Mogul/Content/{Models,Textures}/Characters/Visitors/`, and new clothing, skin and hair swatches in `MogulPalette.png`.
- **Docs**: `docs/visitors.md` §2 gets a short note on the 20 adult characters and the skin and hair regions; `docs/engine.md` §7 gets the baked bone texture approach for visitors.
- **Related**: issue #11 (ski school teachers) can build its instructors on this rig and these colour regions.

## Assumptions & open questions

- All 20 characters are adults. Children, with smaller bodies and the Kids palette, come in a later change.
- Walking with gear and standing ready with gear on are added to the requested activities, because the simulation needs them on paths and in queues (`docs/simulator.md` §8).
- Skiing and boarding use a straight run plus a left and a right turn, which the presentation blends by turn direction. Skill-dependent styles (snowplough) and falls are left for later.
- Animation is baked into a texture and played on the GPU, with no skinned mesh renderer or Animator per visitor, so thousands fit in 2 ms.
- Snowboarders ride tow lifts with the front foot strapped in and the back foot free, and sit on chairlifts with the board on the front foot.
- Skin tone and hair colour are colour regions chosen per visitor, so face variety does not depend on the character count. The team may prefer to fix them per character.
- Open question: should later changes add falls, beginner styles and non-skiing companions in casual clothes?
