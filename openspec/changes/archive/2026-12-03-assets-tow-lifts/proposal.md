# Proposal

## Why

Tow lifts are the first lifts in Mogul: the game starts with one small drag lift, the tutorial builds one, and the MVP needs a button lift and a T-bar (lifts.md §11, game plan §15). There are no lift models, no lift line logic and no way to place a lift yet, so the drag-lift build flow, skiers and lift-pass income cannot start until tow lifts exist.

## What Changes

- Add **two tow lift types**:
  - **Button lift** (single rider): the rider puts a pole between their legs and leans on a round disc (the "button") at its end, which pulls them up the hill. The top of the pole hangs from the cable.
  - **T-bar** (two riders): the same idea, but the pole ends in an anchor-shaped bar, and two riders lean against it, one on each side.
- Add **3D models made in Blender through the MCP server**, low-to-mid poly in the project palette and alpine style:
  - a **base station** and a **top station** for each type, each with a large electric motor that drives a horizontal wheel (bullwheel), so the cable runs up on one side of the line and down on the other;
  - **support poles** with a crossarm and pulleys carrying both cable sides;
  - **carriers** (button and T-bar hangers) with a short pose for the empty return side and a long pose for when someone rides;
  - the **cable** loop, generated from the line.
- Add **tow lift behaviour**: the cable loop runs at the line speed, both wheels turn, carriers are spaced evenly on the cable and go up one side and down the other, and the lift speeds up and slows down smoothly when it starts and stops.
- Add **automatic line building**: the player places the base station, moves the camera up the hill and places the top station. The game lays the line straight between them and places the support poles and cable itself, about one pole every 30 m, picking each pole's height so the cable stays at the right height above the ground. The player does not move, add or remove poles.
- Add **validity checks** with an icon and a reason for every problem: too short or too long for the type, too steep, the track running downhill, ground under a station too steep, ground too uneven for the cable, and obstacles (shacks, rocks, the road, another lift). Trees on the line are cleared when the lift is built.
- Add the **tow lift build tool**, started from Lifts in the build menu: pick Button lift or T-bar, place the base station (Confirm / Cancel), then place the top station with a live preview of poles and cable (Confirm / Back / Cancel). Everything works with mouse, touch and keyboard.
- Update **`docs/lifts.md`**, the game plan and **`CLAUDE.md`**: for tow lifts, the support poles and cable are placed automatically about every 30 m; the player places only the two stations.
- Not included: riders on the lift, queues, boarding and falling off, ride time effects on visitors, build cost and upkeep, construction time, opening hours, wind closures, the snow-on-track check, research locks, the lift details panel, editing or demolishing a built lift, and saving. Later changes build on the catalogue, the line solver and the running lift from this one.

## Capabilities

### New Capabilities

- `tow-lift-catalogue`: the two tow lift types as data: riders per carrier, line speed, carrier spacing, capacity, length and gradient limits, cable gauge and pole spacing.
- `tow-lift-line`: how a tow lift line is laid out between two stations: the straight line, automatic poles about every 30 m, pole heights and cable clearance, and the validity checks with their reasons.
- `tow-lift-models`: what tow lifts look like: stations with motor and bullwheel, poles, carriers in both poses, the cable, scale, levels of detail and snow on station roofs.
- `tow-lift-operation`: how a built tow lift runs: the cable loop, carrier spacing and movement, turning wheels, starting and stopping, and the line speed setting.
- `tow-lift-build-tool`: how the player builds a tow lift: choosing the type, placing the base and then the top station, the live preview, feedback, and Confirm / Back / Cancel by mouse, touch and keyboard.

### Modified Capabilities

None. No specs have been accepted yet. The build tool plugs into the Lifts option of the in-progress `game-player-hud` `build-menu` spec, using its "Choosing a category starts its tool" and "Build menu gives way to an active tool" requirements as they are.

## Impact

- **Simulation** (`Mogul.Simulation`): new `Lifts/` and `Lifts/Tow/` types: the type catalogue, the line solver (poles, heights, clearance, checks) reading `HeightField`, `MapRegions` and `MapCover`, the running cable state, and a registry of built lifts used for the "another lift in the way" check.
- **Presentation** (`Mogul.Presentation`): a tow lift view that places stations and poles, builds the cable mesh, draws carriers instanced along the loop, turns the bullwheels and hides cleared trees.
- **Tools** (`Mogul.Tools`): the tow lift build tool (steps, terrain picking, previews) behind the Lifts build option.
- **UI** (`Mogul.UI`): the type picker and step bar (Confirm / Back / Cancel, figures, issue reasons) in UI Toolkit.
- **Content**: Blender sources in `art/blender/lifts/tow/` (LFS), FBX exports, prefabs and a cable material in `game/Assets/Mogul/Content/{Models,Prefabs,Materials}/Lifts/Tow/`, new palette swatches where needed.
- **Depends on** `game-play-scene` (terrain, cover, `Mogul/SnowLit`, palette atlas) and `game-player-hud` (build menu). Moving the camera up the hill needs the camera rig, which is not built yet; until it lands, the tow lift test scene has a simple development camera.
- **Docs**: `docs/lifts.md` §2 pole spacing (30–80 m and 50–120 m become about 30 m) and §4 build steps, game plan §5–6 and the `CLAUDE.md` lift-building rule.
