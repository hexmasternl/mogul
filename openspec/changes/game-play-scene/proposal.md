# Proposal

## Why

The Game scene is still empty: it has a Main menu button and nothing to look at. Every MVP feature after this (the camera rig, the drag-lift build flow, piste drawing, skiers, the village) needs a mountain and a valley to stand on, so the play area has to exist first. Mogul uses **one base map for every level**, so the terrain is generated once, reviewed, and committed as a fixed asset. It is not rebuilt for each game, and it does not drift between versions.

## What Changes

- A **base terrain**, 4 × 4 km, generated once by a seeded editor tool (**Mogul ▸ Generate base terrain**) and committed as Unity assets. Every new game loads this same map. A game works on a runtime copy, so play never changes the committed asset.
- **Altitudes are measured from a fixed reference**: the valley floor is at 1,200 m. The mountain rises **1,600 m** above it to a summit at 2,800 m. The **treeline is 1,000 m above the valley**, at 2,200 m.
- **The valley**: a wide, empty, nearly flat area where the village will be built later. It has no trees, no props and no buildings. The snow lies in patches, so frozen meadow shows through.
- **A gentle apron** at the foot of the mountain stays under 10° for several hundred metres, so the first drag lift and nursery slope always have room (`docs/slopes.md` §2).
- **The mountain**: flatter shoulders and bowls next to steeper faces. The steepness grows with height, and there are sheer rock walls and cliff bands high up. Most of the mountain is snow-covered. Bare rock shows where the ground is too steep for snow to hold.
- **Terrain cover**: snow-covered conifer forest up to the treeline and thinning out below it, boulders and rock outcrops, rock surfaces on steep ground, a few walking paths, a few mountain shacks with snow on their roofs, and a service road that zig-zags from the valley up the mountain.
- **3D assets** (conifers, boulders, shacks) are modelled in Blender through the Blender MCP server. They are low-to-mid poly, use the shared palette, and have LODs. The Blender source files are committed next to the exported models.
- **Snow that builds up**: when it snows in the game, falling snow is shown near the camera. A layer of snow then builds up gradually on the valley ground and on building roofs and other upward-facing surfaces. The patches grow and join until the valley is white. Buildings opt in through a shared snow-accumulating material. The shacks use it now; the village buildings will use it later. Until the weather service exists, a placeholder snowfall source drives this. Development builds have Debug controls to start and stop snowfall and to reset the snow.
- **A fixed overview view and basic lighting** (one sun, sky, distance fog) so the scene can be seen and checked. The interactive camera rig comes in its own change.
- **Docs**: `docs/slopes.md` §2 and `docs/weather.md` §2 are updated to this map's altitudes (summit 2,800 m, treeline about 2,200 m, an empty valley floor). The open question about how the terrain is made (game plan §16, slopes.md §9, engine.md §14) is answered: a seeded generator, run once, with its output committed.

Out of scope: the camera rig and touch gestures, the village and its buildings, locked and unlocked areas, removing trees or rocks and shaping the slopes (the slope creator), the weather service and the per-cell snow model, melting, grooming, the day/night cycle and moving sun, more than one map.

## Capabilities

### New Capabilities

- `base-terrain`: the shared play-area landform. It covers the size, the altitude reference, valley, apron and mountain shape, the steepness variety and cliffs, how the map is generated once and committed, how every game loads it read-only, and how the Game scene shows it.
- `terrain-cover`: what lies on the terrain besides snow. That means the forest and its treeline, boulders and outcrops, rock surfaces, paths, the service road and the mountain shacks: where each may and may not appear, and how they look (snow-laden trees, low-poly, LODs).
- `snow-cover`: how snow looks on the map. That means the standing coverage (patchy valley, snowy mountain, bare cliffs), falling snow, the gradual build-up on the ground and on buildings while it snows, and the contract that lets building models collect snow.

### Modified Capabilities

None. There are no accepted specs yet. The Game scene comes from `main-menu` in the in-flight `game-engine-scaffolding` change; its requirements do not describe the scene's contents, so adding the terrain needs no change to them.

## Impact

- **Depends on** `game-engine-scaffolding` (Unity project, URP, `Game` scene, assemblies, Git LFS). It is independent of `game-player-hud`. Both add to the Game scene, and the HUD draws over the terrain.
- **Code:** `Mogul.Simulation` gets the pure, seeded terrain generation math (heightfield, steepness, placement rules) and a snow accumulation model, both with no UnityEngine types. `Mogul.Presentation` gets the terrain loader (runtime copy), the snow presentation (shader globals, falling-snow particles) and the overview camera. `Mogul.Editor` gets the generator window that writes the assets. `Mogul.UI` gets the development-only snowfall Debug controls.
- **Shaders:** a terrain shader with a snow overlay, and a shared `Mogul/SnowLit` shader for objects that collect snow (URP Shader Graph, or HLSL if Shader Graph's terrain support is not enough).
- **Assets:** about 30–60 MB of terrain data (4 tiles of heightmaps, splat maps and tree instances) under Git LFS. FBX models, `.blend` sources and palette textures are added too.
- **Performance:** terrain, trees and props must fit the 4 ms per-frame budget in `docs/engine.md` §10 on the reference laptop at 1080p Medium.
- **Tests:** edit-mode tests for determinism, landform rules (altitudes, apron, steepness mix, cliffs), placement rules (treeline, no trees in the valley or on roads) and snow accumulation. Play-mode tests check that the Game scene loads the terrain, that the committed asset is never changed, and that snowfall raises the cover.
