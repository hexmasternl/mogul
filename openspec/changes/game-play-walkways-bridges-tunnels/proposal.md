# Proposal

> GitHub issue: [#88 [Game] - Village walkways, footbridges, ski bridges and tunnels, and ski-in/ski-out](https://github.com/hexmasternl/mogul/issues/88)

## Why

Visitors walk in straight lines over the terrain between homes, parking lots and lifts, cutting across slopes, and the player has no way to shape how the village moves. `docs/simulator.md` §4 already describes a *Path or walkway* edge in the resort network, and `docs/accomodations.md` §6 counts *ski-in/ski-out* in an accommodation's location, but nothing builds walkways or computes ski-in/ski-out. Walkways, and the bridges and tunnels where they meet slopes and roads, give the player a village layout tool, shorter walks and a reason to build accommodation right by the pistes.

## What Changes

- **Walkway tool (new):** a Walkway card in the Services picker draws a 3 m wide walkway point by point, with per-segment validity, Undo last point, a price and Confirm / Cancel. Walkways stay in the play area, are at most 12° steep along their length, and do not pass through buildings, parking lots, lift stations, lift towers or tow-lift tracks. They may cross and join roads and other walkways, and connect to building, parking lot and lift entrances and slope zones near their ends.
- **Walkway look and costs:** snow-cleared strips with lamp posts about every 25 m that are lit from sunset to sunrise. Priced per metre, with a running cost per metre per game hour.
- **Crossings (new):** where a walkway crosses a slope the tool places a **Footbridge** (default) or **Walkway tunnel**; where a slope crosses a road (once roads exist) a **Ski bridge** (default) or **Ski tunnel**; where a new slope crosses a built slope **At grade** (with a warning, as today) or a **Ski bridge**. The player taps a crossing marker and switches its type with on-screen buttons. Crossings must cross at 45° or more and span at most 60 m; their price is part of the preview's cost. Built crossings are selectable and have a details panel.
- **Visitors use walkways:** walking on a walkway is quicker (1.5 m/s) than off-path (1.2 m/s, unchanged), climbing adds time, and visitors take the quickest walk. Walkways reach beyond the 300 m walk radius (up to 50 m off-path to get on one). A walkway from a slope end zone to a lift base or a village place counts as a green way on in route planning and the network checks.
- **Long walks and mood:** with visitor mood from `game-play-visitor-inspect` (#60), a walk longer than 8 game minutes lowers mood and writes a *Long walk* thought.
- **Slope creator:** no "Dead end" warning when the end zone connects to a lift or a place over a walkway; a new "Slopes cross" warning for at-grade crossings; crossing prices in the cost panel.
- **Ski-in/ski-out (new):** an accommodation whose entrance is within 60 m (straight or along walkways) of a slope end zone and of a slope start zone or lift base entrance is ski-in/ski-out. Its nightly value goes up 15 %, its details panel shows it, and the accommodation placement preview shows whether a spot qualifies.
- **Saving:** walkways and crossings are saved (save version bump); older saves load with none.

Out of scope: stairs, escalators and travelators; road bridges and road tunnels; terrain reshaping at crossings; demolishing walkways or crossings (follows `game-play-demolish-move-structures`); lighting effects on visitor behaviour after dark; collisions at at-grade slope crossings. This change is outside the MVP scope (game plan §15).

## Assumptions & open questions

Carried over from the issue:

- The Walkway card lives in the Services picker beside the Road card of `game-play-parking-roads-shuttle` (#50). Walkways and crossings are available from the start, with no research item.
- All figures are tunable: 3 m width, 12° gradient, 1.5 m/s on walkways, 6 s per metre climbed, 50 m off-path access, 60 m ski-in/ski-out radius, +15 % nightly value, lamps every 25 m, 60 m span, 45° angle. Prices: walkway Tl 80 per metre; footbridge Tl 1,500, walkway tunnel Tl 3,000, ski bridge Tl 4,000 and ski tunnel Tl 6,000 per metre of span.
- Off-path walking keeps today's 1.2 m/s, so a resort without walkways routes exactly as before.
- "Walking time affects satisfaction" goes through the visitor mood of #60. If #60 has not landed when this change is applied, the Long walk requirement waits for it.
- Crossings are models over the existing ground; terrain is not reshaped and slope colours do not change.
- Road crossings depend on #50, which forbids roads crossing slopes; this change relaxes that rule with a crossing. If #50 has not landed, the road crossing requirements wait for it.
- **Open:** should an at-grade slope crossing have a simulation effect (falls, crowding) once collisions exist?
- **Open:** should lighting matter to visitors walking after dark (après-ski)?
- **Open:** should walkways and crossings be removable with the demolition tool of #65?

## Capabilities

### New Capabilities

- `walkways`: the walkway tool, placement rules, connections to entrances and zones, look and night lighting, costs, details and saving.
- `slope-crossings`: footbridges, walkway tunnels, ski bridges and ski tunnels where walkways, roads and slopes cross: detection in the build previews, type choice, limits, prices, look, details and saving.
- `ski-in-ski-out`: when an accommodation counts as ski-in/ski-out, its effect on the nightly value, and how it is shown in the details panel and placement preview.

### Modified Capabilities

- `slope-creator`: the Dead end warning understands walkways, at-grade slope crossings warn, and crossing prices join the cost panel.
- `visitor-movement`: visitors walk along walkways by quickest time, walkways link places beyond the walk radius and count as ways on from slope ends, and long walks lower mood.

## Impact

- Simulation: new `Simulation/Infrastructure/Walkways` (walkway graph, placement checks, crossings, ski-in/ski-out), `Simulation/Visitors/ResortNetwork.cs` (walkway edges, time-based walk cost with climb), `VisitorSystem` (walking along walkway polylines, Long walk mood event), `Simulation/Economy` (price list entries, running cost sources), accommodation nightly value, save snapshot and format version.
- Tools: new walkway tool; slope creator (crossing detection and chooser, warnings, cost parts); road tool of #50 (crossings instead of the slope ban).
- Presentation/UI: walkway mesh and lamp posts with night lighting, crossing models (footbridge, tunnel portals, ski bridge deck), Services picker card, details panels for walkways and crossings, ski-in/ski-out row and preview badge.
- Docs: `docs/simulator.md` §4 and §6, `docs/accomodations.md` (location), `docs/financial.md` (infrastructure prices).
- Related: #50 `game-play-parking-roads-shuttle`, #60 `game-play-visitor-inspect`, #65 `game-play-demolish-move-structures`, `game-play-area-unlocks` (play area checks).
