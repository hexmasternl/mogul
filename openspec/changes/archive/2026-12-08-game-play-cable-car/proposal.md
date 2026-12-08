# Proposal

> GitHub issue: [#39 [Game] - Aerial cable car to the summit](https://github.com/hexmasternl/mogul/issues/39)

## Why

The cable car (aerial tramway) is tier 6 of the lift ladder (game plan §6, `docs/lifts.md` §2): two large cabins shuttling back and forth on fixed track ropes, with very long spans and few or no towers. It is the only lift that can reach the 2,800 m summit over the cliffs and rock bands of the summit and ridge zone (`docs/slopes.md` §2), where regular towers are impossible, and reaching the summit is one of the game's guiding goals (game plan §13). The game has tow lifts, fixed-grip chairs and detachable chairs, but nothing that shuttles, nothing that spans more than a few hundred metres, and nothing that can be built on summit rock.

## What Changes

- Add **three cable car types** that differ only in cabin size: **Cable car 80**, **Cable car 100** and **Cable car 150** (people per cabin). They share one station, tower and cabin kit, sized per cabin.
- **Shuttle behaviour on a given line**: two cabins on their own pair of track ropes, pulled by one haul rope, so one goes up while the other comes down and they pass halfway. Each trip: speed up at 0.5 m/s², cruise at the line speed (up to 12 m/s), slow down at 0.5 m/s², then a **120 s dwell** with doors open in both stations. Smooth stops and restarts, cabin swing, repeatable motion.
- **Capacity follows from trip time**: `cabin size × 3600 / (travel time + dwell)`, so a longer line carries fewer people per hour. The figures are shown live while the line is placed.
- **The cable car line**: a straight line of 1,000–3,500 m from base to top with **0–3 towers**, spans of up to 2,500 m, a sagging track rope, a steepest gradient of 60°, a cabin clearance of 15 m above the ground and 5 m above trees, and a top station that can stand on steep summit rock (up to 45° and 25 m relief). Trees and rocks are only cleared in footprints and station approaches, not under the whole line. Every failed check has a reason and a place.
- **A cable car build tool**: Cable car 80/100/150 appear in the lift type choice. Step 1 base station, step 2 top station with the towers the game suggests and a live preview (length, rise, steepest gradient, towers, longest span, trip time, capacity, price), and an optional **Towers** step where the player moves, adds (up to 3) or removes towers along the line. Every step has explicit **Confirm / Back / Cancel** buttons and works by touch alone.
- **Riders**: visitors queue at the base station and board in **cabin loads** during the dwell, up to the cabin size; they ride up and step out at the top. The top station's exit connects to slope start zones like any lift, so the summit station is a lift zone for slopes. The cable car carries riders up only in this change.
- **Summit station**: a cable car (or any lift) whose top station exit is at 2,600 m or higher is a **summit station**. The details panel shows it, the game can be asked whether any lift reaches the summit (for the milestones change), and a **Panorama restaurant** within 200 m of a summit station gets a **Summit view** mark for later appeal rules.
- **Research lock**: every cable car type carries the id of the Cable car research node; it shows locked in the type choice until that node is invented. While no research system exists, it counts as unlocked.
- **3D models** in the alpine style: a base station with boarding hall, platform, drive room and counterweight shaft; a top station on a rock plinth with platform, rope anchorage and viewing terrace; lattice steel towers of 15–60 m with saddles for the track ropes; a cabin per size with carriage, hanger, doors open and closed and standing points; the track and haul ropes.
- **Price, running cost and saving**: a price list entry per type, cable cars and their cabin positions saved and loaded.
- Update `docs/lifts.md` §2–§4 (cable car row and description, trip-time formula and example, the cable car build steps) to match.

Not included: carrying riders down, pedestrians and non-skiers, wind and weather closures (#43), the queue area and queue-time feedback (#40), the milestone itself (#37), the research node's cost and place in the tree (#35, this change fills in the planned node's unlock), a speed control in the details panel, a mid-station, angle stations, building over game days, the restaurant bonus's effect on visitors, and evacuation. This change goes beyond the MVP scope (game plan §15 lists only drag lifts); it is asked for in the issue.

### Assumptions and open questions (from triage)

- **Values follow `docs/lifts.md`, not the issue text, where they differ.** The issue says 0–2 towers and spans up to about 1.5 km; `docs/lifts.md` §2 says 0–3 towers and spans up to 2,500 m. This change uses 0–3 towers and 2,500 m. The issue says cabins of 80–150, `docs/lifts.md` says 60–150; this change offers 80, 100 and 150 and updates the doc.
- **Build order.** The tool places the base station, then the top station, and the game suggests the towers; the player may adjust them in an optional Towers step. This mirrors the tow lift tool (towers follow from the two stations) and `docs/lifts.md` §4 ("the game suggests pole positions; the player can move, add or remove them"). The visible order of the build stays base station → towers → end station in the preview and the build. Open question: is this an acceptable reading of the "base → poles → end" rule for lifts with player-adjusted towers?
- **Dwell and acceleration** (120 s per station, 0.5 m/s²) are balancing starting points chosen to land in the capacity range of `docs/lifts.md` (about 1,000 p/h for a 2,500 m line with 100-person cabins).
- **Summit threshold.** 2,600 m, the top of the upper mountain band in `docs/slopes.md` §2 (summit 2,800 m). Any lift type counts, so the game plan's "Build a gondola to the summit" goal works with gondolas too.
- **Panorama restaurant bonus.** The issue asks for a bonus but doesn't say what it does. This change only marks the restaurant (**Summit view**) and exposes the mark; how much it adds to visitor appeal or resort value is left to a later change. Open question: what should the bonus be?
- **Up only.** `docs/lifts.md` says cable cars carry visitors both ways; riding down needs pedestrians and the end-of-day descent rules, which come later.
- **Tree heights.** The 5 m clearance above trees assumes the game's tree data gives a crown height per tree; if it doesn't, the check uses the tallest tree model's height.

## Capabilities

### New Capabilities

- `cable-car-catalogue`: the three cable car types as data: cabin size, line speed, acceleration, dwell, line limits, tower heights, trip time and capacity, derived line figures, comfort and weather exposure, and the research id.
- `cable-car-line`: how a cable car line is laid out and checked: straight line, suggested and adjusted towers, track rope sag, clearance, spans, gradient, bends, station and tower ground, obstacles, crossing other lifts, and what is cleared.
- `cable-car-operation`: how a cable car runs on a given line: haul rope and bullwheels, the two cabins shuttling with acceleration, cruise and dwell, door poses, swing, stopping and restarting, the line speed setting, riders boarding in cabin loads and unloading at the top, repeatable motion, and saving.
- `cable-car-models`: what cable cars look like: base and top stations, lattice towers with saddles, cabins per size with carriage, doors and standing points, the ropes, scale, levels of detail and materials.
- `cable-car-build-tool`: how the player builds a cable car: the steps, the live preview with capacity and price, the optional Towers step, Confirm, Back and Cancel, feedback, and mouse, touch and keyboard.
- `summit-stations`: which lift stations count as summit stations, how that is shown and queried, and the Summit view mark on Panorama restaurants near one.

### Modified Capabilities

- `tow-lift-build-tool`: the lift type choice that Lifts opens also lists Cable car 80, 100 and 150, shows locked types disabled with their research, and choosing a cable car starts the cable car build tool.

## Impact

- **Simulation** (`Mogul.Simulation`): new `Lifts/CableCar/` (catalogue, line solver and plan, shuttle state and system, figures, riders in cabin loads) next to the shared `Lifts/Cable/` core; `LiftRegistry`, the occupancy, the resort network for visitor routing, `DefaultPrices`, `LiftWearTable` and the save snapshot learn about cable cars; a summit query and the Summit view mark. Save format goes up one version.
- **Tools** (`Mogul.Tools`): a `CableCarBuildTool` next to `TowLiftBuildTool`, sharing its station preview and step bar.
- **Presentation** (`Mogul.Presentation`): a cable car view (stations, towers, ropes, two cabins with doors, swing and visible riders) and the details panel additions.
- **UI**: the lift type choice, the step bar for the Towers step, the details panel's cable car and summit facts.
- **Content**: Blender sources in `art/blender/lifts/cablecar/` (LFS), FBX exports, prefabs and materials under `game/Assets/Mogul/Content/{Models,Prefabs}/Lifts/CableCar/`.
- **Depends on** the shared cable core and the tow lift build tool (done). Coordinates with in-flight changes: `game-play-gondola-lift` (#38) also modifies `tow-lift-build-tool` "Start from the build menu", so whichever lands second merges both type lists; `game-research-tree` (#35) owns the planned Cable car node this change fills in; `game-play-milestones` (#37) can read the summit query; `game-play-lift-queues` (#40) owns the queue area and wait time.
- **Docs**: `docs/lifts.md` §2 (cable car row and description), §3 (trip-time formula and example), §4 (cable car build steps).
