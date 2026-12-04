# Design

## Context

- **One coverage formula, two copies.** `MogulSnow.hlsl` (used by `Mogul/Terrain` and `Mogul/SnowLit`) and `Mogul.Simulation.Snow.SnowCoverage` hold the same formula. A play-mode test compares them.
- **The snow mask.** `SnowMaskBuilder` bakes `SnowMask.png`: 1,024 × 1,024 px over the 4,096 m map (4 m per pixel), RGBA 8 bit.
  - R is susceptibility: noise, histogram-equalised over the valley.
  - G is the standing base cover: 0.45 on the valley floor, 1 on the mountain, blended over the apron.
  - B is the rock blocker: `smoothstep(39°, 40°, steepness)`.
- **Ground coverage today:**

  ```text
  coverage = smoothstep(s − e, s + e, level(G, newSnow)) × (1 − B)
  ```

  The mountain's level is already 1 at the start, so new snow changes nothing there. `(1 − B)` does not depend on new snow, so ground at 40° or steeper is bare forever. That is the bug in issue #7.
- **What is drawn underneath.** The terrain's splat (`SurfacePasses.Splat`) paints the Rock layer from 35°, full at 40°. Where coverage is 1, the snow colour hides it completely, so only the mask's rock channel decides what shows as bare.
- **Boulders and outcrops** use `MogulPalette` (not `Mogul/SnowLit`) for their mesh and `MogulImpostor` for their far LOD, so they never collect snow.
- **Pace.** The placeholder clock runs 1 game hour per 6 real seconds. At the Debug heavy rate (4 cm/h), 10 cm of new snow takes about 15 real seconds.

## Goals / Non-Goals

**Goals:**
- Heavy snow covers bare ground on the mountain up to 55°, gradually, without changing the standing cover a game starts with.
- Keep one formula, mirrored in C# and HLSL, and keep it cheap: one extra multiply-add in the terrain shader, no new textures or globals.
- Boulders and outcrops collect snow through the shared look, with no snow logic of their own.

**Non-Goals:**
- Melting, wind, avalanches and the per-cell snowpack (weather.md §6).
- Re-baking the mask after terrain edits (`game-play-terrain-editor`).
- Changing the terrain splat, or any steepness-based rule outside the snow visuals (piste difficulty, cover placement, lift validity).

## Decisions

### 1. The mask's B channel stores steepness, not a fixed blocker

B becomes the ground's steepness, encoded linearly:

```text
B = saturate((steepness − 30°) / (70° − 30°))
```

That is about 0.16° per 8-bit step, fine enough for a 1° soft edge. Values outside 30°–70° are clamped; both ends behave the same as their limit.

- **Alternative: keep B as the blocker and add a second "deep rock" channel in A.** Rejected. A is free today, but steepness in one channel describes both limits and any limit in between, and leaves A for later (for example the terrain editor's edits).
- **Alternative: compute steepness in the shader from the terrain normal.** Rejected. The normal is per pixel and includes detail; the simulation mirror and the map audit need the same value, and they only have the height field. Baking keeps the C# and HLSL results identical.

### 2. The bare limit rises with new snow

The rock factor becomes a function of steepness and new snow:

```text
limit(newSnow) = lerp(40°, 55.5°, saturate(newSnow / 10 cm))
rock           = smoothstep(limit − 1°, limit, steepness)
coverage       = smoothstep(s − e, s + e, level(G, newSnow)) × (1 − rock)
```

- At 0 cm, `limit` is 40°, so `rock` is the same `smoothstep(39°, 40°)` as today. The standing cover does not change.
- At 10 cm or more, `limit` is 55.5°. Ground flatter than 55° has coverage above 0.5 (it shows snow), ground at 55° or steeper does not, and ground steeper than 55.5° stays fully rock.
- The limit moves 0.78° per 0.5 cm of new snow. The share of steep ground covered per step is the share of steep ground in that 0.78° band, which stays well below the 15-point jump limit on the generated mountain. The test in task 1.3 checks this on the committed map.
- Using the same 10 cm as `GroundFullCm` keeps one "fully white" point for the whole map.
- New constants in `SnowCoverage` (and `#define`s in the HLSL): `RockBareStart = 40`, `RockBareLimit = 55.5`, `RockEdge = 1`, plus the encode range (30°, 70°). `SnowCoverage.Rock(steepness)` gains a `newSnowCm` parameter, and `Ground(...)` passes it through.
- **Alternative: let steep ground follow the noise threshold like the valley (patches).** Rejected. Steep ground is thin bands along ridges and rock walls; filling it by steepness (gentler first) reads naturally, as snow sticks to less steep ledges first.

### 3. Boulders and outcrops use the shared snow-collecting look

- Boulder and outcrop models get a `Mogul/SnowLit` material, with the palette colours they use today and `_BaseSnow = 0`. They look as they do today at the start of a game and are fully covered on top after 5 cm (`ObjectFullCm`), like roofs. Their sides stay clear through `Roof(normalY)`.
- The far LOD (`MogulImpostor`) does not collect snow. At the distance where impostors show, a boulder is a few pixels. Task 2.2 checks how it looks; if the impostors stand out against the white ground, they get a version with a lighter top.
- **Alternative: a FIXED snow mode with standing snow on boulder tops.** Rejected for now; the standing cover is unchanged on purpose.

### 4. Bug reproduction comes first

Task 1.1 reproduces the issue in the editor with heavy Debug snowfall and confirms that the remaining bare spots on the mountain are ground with B ≥ 40° and boulders or outcrops. It compares the bare pixels in a screenshot with a debug view of the mask's B channel. If other bare spots appear (for example a mismatch between the mask and the drawn terrain, the apron's Meadow layer, or ground flattened by the terrain editor), they are listed in the change and the design is updated before task 1.2.

## Risks / Trade-offs

- **The mountain can look too uniform after heavy snow.** Rock walls above 55° stay bare, and the shading already varies snow from white to `sky` blue. If more texture is wanted, a later change can let the susceptibility noise break up the edge.
- **The map audit's snow numbers change.** `MapAudit.Cover` and the snow tests that count snow-free steep ground read the new formula. Standing numbers stay the same because the formula at 0 cm is unchanged.
- **Mask re-bake.** `SnowMask.png` is regenerated from the same seed; only the B channel changes. A test checks that R and G are byte-identical to the previous mask.
- **Terrain editor.** The open `game-play-terrain-editor` change edits heights without re-baking the mask. Flattened steep ground keeps its old B value and fills in late or never. That is the same limitation as today and is left to that change.

## Assumptions & open questions

- **Assumption:** the bare spots are rock ground (≥ 40°) and boulders/outcrops; task 1.1 confirms this.
- **Assumption:** 55° and 10 cm, as above.
- **Assumption:** the cover is visual only; steepness rules read the ground itself.
- **Open question:** should snow later slide off steep ground (avalanches, sun, melt) once the snowpack model exists?
- **Open question:** is about 15 real seconds of heavy placeholder snowfall to reach full cover the right pace? Unchanged here.

## Reproduction (task 1.1)

Done in the unattended auto-coder session, so no editor screenshot could be taken; the reproduction was done on the data instead.

- The committed `SnowMask.png` B channel is `smoothstep(39°, 40°, steepness)`, and both coverage copies multiply by `(1 − B)` with no new-snow term (`SnowCoverage.Ground`, `MogulGroundCoverage`). For any new snow, a mask pixel with B = 1 gives coverage 0, so ground steeper than 40° stays bare forever.
- Every other mountain pixel has G = 1, so its level is 1 from the start and it is already fully covered; new snow cannot reveal or hide anything there. The only bare mountain pixels after 20 cm are therefore the B > 0 pixels (ground ≥ 39°).
- Boulders and outcrops are drawn with `MogulPalette` and `MogulImpostor`, which do not include `MogulSnow.hlsl`, so they never gain snow.
- No other source of bare spots was found (the apron's Meadow layer is under G < 1 ground that fills by 10 cm; the terrain editor is not applied yet). The design stands as written.
