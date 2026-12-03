# Proposal

## Why

After the tow lifts, the fixed-grip chairlift is the next lift tier (lifts.md §2, tier 3): visitors sit instead of being pulled, so the line can cross any terrain and carry more people. The game has no chairlift models, no chairlift values and no way for a chairlift to run, so a later chairlift build tool, riders and research unlock have nothing to build on.

## What Changes

- Add **three fixed-grip chairlift types**: **Double** (2 seats), **Triple** (3 seats) and **Quad** (4 seats). They share one look and one station and tower kit, sized to each type's cable gauge, and differ in the chair, the gauge and the capacity.
- The chairs are **fixed-grip**: clamped to the cable, they never detach and go through the stations at line speed. The line speed is **3.2 m/s** at most for all three types: faster than the tow lifts (2.5 and 3.0 m/s), far below a detachable chairlift (5 m/s).
- Add **3D models made in Blender through the MCP server**, low-to-mid poly in the project palette and alpine style, a step up from the tow lift stations:
  - a **base (drive) station**: concrete platform, steel portal carrying the horizontal bullwheel under a canopy roof, a machine house with the electric motor and gearbox, an operator hut with a window onto the loading area, and a marked loading area with a load line;
  - a **top (return) station**: the same portal, canopy and bullwheel, a counterweight tensioning tower, an operator hut and an unloading ramp sloping away from the line;
  - **towers**: tubular steel masts on a concrete foundation, built from stackable sections with a ladder so every height from 6 to 20 m looks right, with a crossarm carrying sheave trains under (support) or over (compression) both cables;
  - **chairs** for each type: cable grip, hanger, seat and backrest with the right number of places, and a restraint bar with footrest in an **up** and a **down** pose;
  - the **cable** loop, generated from the line.
- Add **chairlift behaviour** on a given line: the cable loop runs at the line speed, both bullwheels turn, chairs are spaced evenly and go up one side, around the top wheel and down the other at line speed, also through the stations; the lift speeds up and slows down smoothly, and the chairs swing a little along the line when it does.
- Add a **chairlift sandbox scene** with one hand-made line per type on the base map, for review.
- Update **`docs/lifts.md`** §2: the fixed-grip chairlift becomes Double, Triple and Quad at 3.2 m/s, with their capacities.
- Not included: the chairlift line solver (tower placement, heights, chair ground clearance, validity checks), the build tool, riders, queues, loading and misloads, carrying people down, cost and upkeep, research locks, the details panel, bubbles, saving, and detachable chairlifts. A later change adds the line solver and build tool, reusing the tow-lift ones.

This change goes beyond the MVP scope (game plan §15 lists chairlifts as later); it is asked for explicitly.

## Capabilities

### New Capabilities

- `chair-lift-catalogue`: the three fixed-grip chairlift types as data: seats per chair, line speed, chair spacing, capacity, cable gauge, station cable height, and the length, gradient and span limits for the later line solver.
- `chair-lift-models`: what chairlifts look like: drive and return stations, towers of any height with support and compression heads, chairs per type with the restraint bar up and down, the cable, scale, levels of detail and snow on the roofs.
- `chair-lift-operation`: how a chairlift runs on a given line: the cable loop, chair count and spacing, chairs through the stations at line speed, turning wheels, starting and stopping, chair swing, the restraint bar pose, and the line speed setting.

### Modified Capabilities

None. No specs have been accepted yet. The in-progress `assets-tow-lifts` change is not changed in its requirements; the cable loop and running-cable code are shared between the two (design §2).

## Impact

- **Simulation** (`Mogul.Simulation`): new `Lifts/Chair/` types (catalogue, figures, `ChairLiftLine` layout record, cable path, running state) and shared `Lifts/` cable-loop types used by both tow lifts and chairlifts.
- **Presentation** (`Mogul.Presentation`): a chairlift view that places stations and towers, builds the cable, draws chairs instanced along the loop with swing and bar poses, and turns the bullwheels.
- **Content**: Blender sources in `art/blender/lifts/chair/` (LFS), FBX exports, prefabs and materials in `game/Assets/Mogul/Content/{Models,Prefabs,Materials}/Lifts/Chair/`, new palette swatches where needed, and `ChairLiftSandbox.unity`.
- **Depends on** `game-play-scene` (terrain, `Mogul/SnowLit`, palette atlas) and shares the cable shader, cable path and running-cable code with `assets-tow-lifts`; whichever lands first creates the shared parts.
- **Docs**: `docs/lifts.md` §2 fixed-grip row and description.
