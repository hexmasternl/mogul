# Proposal

> GitHub issue: [#3 Terrain editor: flatten surface](https://github.com/hexmasternl/mogul/issues/3)

## Why

The base map is generated once and fixed, so a station spot, a building plot or a slope landing can only go where the ground already happens to be gentle enough. The player needs a way to shape the ground. The first and most-needed shaping tool is making a patch of ground flat, with the edges blended smoothly into the slope around it.

## What Changes

- The build menu gets a **Terrain** entry that opens the **terrain editor**. This is a build tool whose options bar holds the terrain shaping options. This change brings one option, **Flatten surface**, and the bar is built so later options (raise, lower, smooth, regrade) can be added.
- **Flatten surface** shows a square **mask** on the ground.
  - The mouse wheel makes the mask smaller or larger while the tool is active. **Smaller** / **Larger** buttons do the same by tap, so it works without a wheel.
  - A click or tap **pins** the mask there and shows a preview of the result. **Confirm** applies the flatten and **Cancel** unpins the mask. This follows the project's preview-then-Confirm rule rather than changing the ground on the click itself.
- Applying a flatten makes the ground inside the square flat at the **average height of the masked ground**. Around the square, a **blend band** eases the ground from that height back to the untouched terrain, with no step or seam.
- The mask is shown as **invalid**, with the reason, when:
  - it covers a lift, a shack or another building
  - it reaches outside the revealed play area
  - flattening would cut or fill deeper than the limit
- Trees and rocks inside the affected area (the square plus the blend band) are removed when the flatten is applied.
- The change edits the running game's height field (what the simulation, the lift tools and the camera read) and the game's own terrain-tile copies (what is drawn). It never touches the committed map.
- Flattening is **free for now**. The preview shows the volume of earth moved, so pricing (slopes.md §5, Tl 12/m³) can be added once the economy exists.
- While Flatten surface is active, the wheel resizes the mask instead of zooming the camera. The camera's on-screen zoom buttons and pinch still zoom.

## Capabilities

### New Capabilities
- `terrain-editor`: the terrain editor build tool and its shaping options, starting with Flatten surface. Covers the mask and its size, pinning and previewing, validity and its reasons, how the flattened and blended ground is computed, what is cleared, and how the edit reaches the simulation and the drawn terrain, by mouse, touch and keyboard.

### Modified Capabilities
<!-- None. base-terrain already requires that edits during play never reach the committed map; this change relies on that. -->

## Impact

- **Simulation** (`Mogul.Simulation`): a new pure terrain-edit module computes the flattened heights, the blend band, the volume moved and validity on a `HeightField` region. It applies the result to the session's height field. `GameSession` gains a terrain-edited event and the removal of trees and rocks in an area.
- **Presentation**:
  - `BaseMapLoader` writes edited regions into the cloned `TerrainData` tiles (across tile seams) and removes rocks as well as trees.
  - A mask/preview renderer draws on the terrain.
  - `CameraInput` gets a way for a tool to claim the scroll wheel, like the existing pointer claim.
- **Tools / UI**: a `TerrainEditorTool` (`IBuildTool`, id `terrain`, label "Terrain") with its options bar and step bar, registered with the existing `BuildMenu`.
- **Coordination**: the in-flight `game-player-hud` change fixes the build row to Slopes, Lifts and Accommodation. That change will need a Terrain option, or Terrain shaping under Slopes, when it is applied.
- **Docs**: `docs/engine.md` gets a section on the terrain editor. `docs/slopes.md` §5 keeps pricing for later.
