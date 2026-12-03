# Proposal

> GitHub issue: [#7 [Snow] Heavy snowfall leaves bare spots on the mountain uncovered](https://github.com/hexmasternl/mogul/issues/7)

## Why

A heavy snowfall never covers the bare spots on the mountain: after minutes of heavy snow the brown/grey patches look exactly as they did when the game started. The mountain starts fully snowed in apart from ground steeper than 40°. The coverage formula multiplies by a rock factor that does not depend on new snow, so those patches stay bare forever. Boulders and outcrops do not use the shared snow-collecting look, so they never gain snow either. A player should see a heavy snowfall bury the mountain, with only near-vertical rock faces left bare.

## What Changes

- New snow also covers steep ground. Ground between 40° and 55° starts bare, as today, and fills in as new snow builds up, gentler slopes first and steeper ones later. All of it is covered after 10 cm of new snow, the same point at which the valley floor turns fully white.
- Ground steeper than 55° (near-vertical rock walls) never holds snow, so the mountain keeps its rock character.
- The fill-in is smooth: the covered share of steep ground never jumps in one step, the same rule the valley floor already follows.
- Boulders and outcrops collect snow on their upward faces through the shared snow-collecting look, driven by the same new snow as shack roofs.
- The Debug reset brings back the standing cover, bare rock included. The standing cover at the start of a game does not change.
- A first task reproduces the bug and confirms where the bare spots come from before the formula is changed.

## Capabilities

### New Capabilities
<!-- None. -->

### Modified Capabilities
- `snow-cover`: new snow now covers steep ground up to 55°, only steeper faces stay rock, and boulders and outcrops collect snow.
- `terrain-cover`: the rock-surface requirement describes the standing cover; under new snow, rock up to 55° is covered as `snow-cover` describes.

## Impact

- **Simulation** (`Mogul.Simulation.Snow.SnowCoverage`, `Mogul.Simulation.Terrain.Generation.SnowMaskBuilder`): the rock factor takes new snow into account, and the mask's rock channel stores how steep the ground is between 40° and 55° instead of a fixed blocker. The committed `SnowMask.png` is regenerated.
- **Shaders** (`MogulSnow.hlsl`): the ground formula mirrors the new `SnowCoverage`. The play-mode test that compares the two is updated.
- **Content**: boulder and outcrop prefabs/models move to the shared snow-collecting material (`Mogul/SnowLit`), with standing snow on their tops.
- **Tests**: the edit-mode snow coverage tests and the map audit get the new thresholds (40° bare at the start, ≤ 55° covered after 10 cm, > 55° always rock).
- **Docs**: `docs/engine.md` ("Snow on the ground") describes the rock channel's new meaning.
- No change to piste difficulty, which still derives from the ground's steepness, or to any other simulation value.

## Assumptions & open questions

- **Assumption:** the "empty spots" in the issue are the ground the snow mask marks as rock (steeper than 40°), plus boulders and outcrops. All other mountain ground starts fully white. Task 1 confirms this in the running game. If the spots turn out to be something else, for example a mask/terrain mismatch or ground flattened by the terrain editor, the design is adjusted before the formula is changed.
- **Assumption:** 55° is the steepness above which ground never holds snow, and 10 cm of new snow covers everything up to it. Real slopes hold snow up to about 50–60°.
- **Assumption:** the cover on steep ground is visual only. Steepness-based rules (piste difficulty, tree and rock placement, lift validity) still read the ground itself.
- **Open question:** should snow on steep ground slide off later (avalanches, sun, melting) once the snowpack model of weather.md §6 exists? Out of scope here.
- **Open question:** at the Debug heavy rate, full cover takes about 15 real seconds (placeholder clock: 6 s per game hour). Is that the right pace, or should the build-up wait for the real simulation clock? Not changed by this change.
- **Out of scope:** melting, wind, avalanches, the per-cell snowpack, snow on trees (already shown as snow-laden), and re-baking the snow mask after terrain edits (`game-play-terrain-editor`).
