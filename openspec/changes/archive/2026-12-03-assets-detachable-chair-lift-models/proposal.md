# Proposal

## Why

The detachable chairlift is the next lift tier after the fixed-grip chairlift (lifts.md §2, tier 4; game plan §6): fast on the line, slow and easy in the stations, and the first lift a player can make more comfortable with weather covers. The game has no detachable models, values or behaviour, so the later build tool, riders, research unlock and visitor comfort have nothing to build on.

## What Changes

- Add **three detachable chairlift types**: **Detachable Quad** (4 seats), **Detachable Six** (6 seats) and **Detachable Eight** (8 seats). They share one look and one station and tower kit, sized to each type's cable gauge, and differ in the chair, the gauge and the capacity.
- The chairs are **detachable**: on the line they are clamped to a cable running at up to **5.0 m/s**. Entering a station, a chair lets go of the cable, slows down on a tyre conveyor to **one fifth of the line speed** (1.0 m/s at full speed), goes through the unloading or loading zone and round the turnaround at that speed, then speeds up again and clamps back onto the cable as it leaves. Chairs bunch up in the stations and leave evenly spaced.
- Add **optional weather covers** ("bubbles") per lift, a player choice: a tinted hood above the backrest that riders pull down once the chair is on its way, against wind, cold, snow and sun. Covers are opened in the station before unloading and stay closed on the way down so the seats stay dry. A lift's covers can be fitted or removed at any time; the chairs change model.
- Give each lift a **comfort** and a **weather exposure** value: detachables are more comfortable than fixed-grip chairs, and covers raise comfort further and cut the weather the riders feel. These values are what later visitor and reputation changes read to make a covered lift worth more to visitors; this change only provides them.
- Add **3D models made in Blender through the MCP server**, low-to-mid poly in the project palette and alpine style, a step up from the fixed-grip stations:
  - a **base (drive) station**: a long terminal with a roof over the whole chair rail, the bullwheel, the tyre conveyor along the rail, a machine room with motor and gearbox, an operator cabin with a window onto the loading zone, and a loading zone with a marked load line;
  - a **top (return) station**: the same terminal, rail, conveyor and bullwheel, a tensioning carriage in the station, an operator cabin and an unloading ramp;
  - **towers** of 6 to 25 m from stackable mast sections, with support or compression heads per type;
  - **chairs** per type: detachable grip, hanger, padded seat and backrest, restraint bar with footrest up and down, and, for lifts with covers, the cover open and closed;
  - the **cable** loop, generated from the line.
- Add **detachable chairlift behaviour** on a given line: the cable loop and bullwheels at line speed, chairs on the cable at an even spacing, detaching, slowing, turning, speeding up and attaching in both stations; smooth starting and stopping; chair swing; bar and cover poses.
- Add a **detachable sandbox scene** with one hand-made line per type, one of them with covers, and a dev toggle for covers.
- Update **`docs/lifts.md`** §2 and §3: the detachable row becomes Quad, Six and Eight at 5.0 m/s with their capacities, station speed and covers.
- Not included: the line solver and build tool, riders, queues, loading gates, carrying people down, chair garages and adding or removing chairs, heated seats, cost and upkeep (including the cover price), research locks, the details panel, visitor mood and reputation effects, wind closures and saving. Later changes add these, reusing the fixed-grip and tow work.

This change goes beyond the MVP scope (game plan §15 lists chairlifts as later); it is asked for explicitly.

## Capabilities

### New Capabilities

- `detachable-lift-catalogue`: the three detachable types as data: seats, line speed, station speed, chair spacing, capacity, cable gauge, line limits, and the comfort and weather exposure values with and without covers.
- `detachable-lift-models`: what detachable chairlifts look like: base and top terminals with the chair rail and tyre conveyor, towers, chairs per type with bar and cover poses, the cable, scale, levels of detail, materials and snow on the roofs.
- `detachable-lift-operation`: how a detachable chairlift runs on a given line: cable and wheels at line speed, chairs detaching, slowing, turning, speeding up and re-attaching in the stations, spacing, starting and stopping, swing, restraint bar and cover poses, fitting covers, and the line speed setting.

### Modified Capabilities

None. No specs have been accepted yet. The in-progress `assets-chair-lift-elements` change is not changed in its requirements; this change reuses its shared cable-loop core (`Lifts/Cable/`) and tower kit (design §2, §7).

## Impact

- **Simulation** (`Mogul.Simulation`): new `Lifts/Detachable/` types (catalogue, figures, line record, station track with speed profile, running state, cover setting) on top of the shared `Lifts/Cable/` core.
- **Presentation** (`Mogul.Presentation`): a detachable view that places terminals and towers, builds the cable, turns the bullwheels and conveyor tyres, and draws chairs instanced along the track with swing, bar and cover poses.
- **Content**: Blender sources in `art/blender/lifts/detachable/` (LFS), FBX exports, prefabs and materials in `game/Assets/Mogul/Content/{Models,Prefabs,Materials}/Lifts/Detachable/`, new palette swatches where needed, one shared tinted transparent material for the covers, and `DetachableLiftSandbox.unity`.
- **Depends on** `game-play-scene` (terrain, `Mogul/SnowLit`, palette atlas) and on the shared cable core, cable shader and tower kit from `assets-chair-lift-elements` / `assets-tow-lifts`; if those are not implemented when this is applied, this change creates the shared parts as they designed them.
- **Docs**: `docs/lifts.md` §2 detachable row and description, §3 station speed.
