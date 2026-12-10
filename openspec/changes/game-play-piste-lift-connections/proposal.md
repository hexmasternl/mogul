# Proposal

> GitHub issue: [#103 [Game] - Piste start and end areas that connect to lifts, with tow-lift clearance mid-piste](https://github.com/hexmasternl/mogul/issues/103)

## Why

A slope cannot touch a lift today: its whole strip is invalid where it covers a lift station, a tower or a tow track, so the player has to start and end slopes beside the stations instead of at them. The zones that are meant to join slopes to lifts (`docs/slopes.md` §4) are invisible once built, and visitors jump from a lift exit to an abstract zone centre. At the same time nothing stops a tow lift being built straight across the middle of a piste, which is the one real hazard. Game plan §3 step 5 and §7 expect pistes to run "between lift exits and lift entrances", and the first-lift flow of the MVP (§15) needs that join to feel right.

## What Changes

- **Zones become part of the piste (slope-network):** a built slope's start and end zones are drawn as prepared snow, cleared of trees and rocks and smoothed like the strip, and their clearing is priced. A shared zone is built and paid for once. Zones never change a slope's colour.
- **Official start and end points (slope-network):** where the centre line leaves the start zone and enters the end zone. The **end sections** are the first and last 50 m of the centre line beyond those points (a quarter of the length each on slopes shorter than 200 m); the rest is the **middle section**.
- **Lift overlap near the ends only (slope-creator):** zones and end sections may overlap lift stations, towers and tow tracks, and zones may overlap other zones and slopes. In the middle section the strip must keep 10 m from tow tracks and tow stations and 5 m from aerial stations and towers; passing under an aerial cable stays allowed. This replaces the old blanket "crosses a lift station or tower / tow track" check; it is looser near the ends and stricter (a clearance, not just no overlap) in the middle. Already built slopes are not re-checked.
- **Adjust zones in the Shape step (slope-creator):** a placed zone can be selected, moved by dragging its handle, and resized with Smaller / Larger, with Undo. A joined zone stays fixed. The preview marks the end sections.
- **Lifts respect slopes (slope-network):** a lift whose stations, towers or tow track would break a built slope's middle-section clearance cannot be built ("A slope is in the way."). Lift stations may stand on zones and end sections, and slopes no longer block them there.
- **Visitors glide through zones (visitor-movement):** riders leaving a lift glide on skis from the exit to the slope's official start point; at the bottom skiers glide from the official end point to the connected lift's queue entrance.

Out of scope: grooming cost for zone area (no grooming service yet), how shared zones show on the piste map (#93, `game-ui-piste-map`), slope-to-slope crossing rules (`game-play-walkways-bridges-tunnels`), editing built slopes.

## Assumptions & open questions

Carried over from the issue triage:

- **Assumption:** end sections are measured along the centre line from the zone edges (the official points), not from zone centres, so a 160 m zone does not swallow them.
- **Assumption:** on slopes whose centre line between the official points is shorter than 200 m, each end section is a quarter of that length, so at least half the slope is middle section.
- **Assumption:** middle-section clearance is 10 m from tow tracks and tow stations, 5 m from aerial stations and towers; aerial cables may be passed under, as today.
- **Assumption:** clearing and smoothing never touch lift stations, towers or tracks inside zones and end sections; the ground under a lift footprint is not smoothed.
- **Assumption:** visitors glide at skiing pace in the skiing pose, not walking with skis carried.
- **Assumption:** zone sizes stay 40–160 m.
- **Assumption:** older saves load with their zones drawn as snow; their trees and ground are left as they were.
- **Open:** final clearance distances per lift type (tuning values, not spec structure).
- **Open:** does zone area count towards piste area for grooming cost once grooming exists?
- **Open:** how overlapping zones show on the piste map (#93).

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `slope-network`: zones are part of the slope's outline (drawn, cleared, smoothed); official start and end points; end and middle sections; lifts built later respect the middle section; lift stations allowed on zones and end sections.
- `slope-creator`: section-based lift checks replace the blanket lift-overlap check; placed zones can be moved and resized in the Shape step; end sections shown on the preview; Undo covers zone edits.
- `tow-lift-line`: a new slope clearance check ("A slope is in the way.") for station footprints and the corridor.
- `cable-car-line`: a new slope clearance check for station and tower footprints.
- `visitor-movement`: visitors glide from a lift exit to the official start point and from the official end point to the lift's queue entrance.

## Impact

- Simulation: `Simulation/Slopes` (`SlopeOutline`, `SlopePlanner`, `SlopeEstimate`, `SlopeSmoothing`, `SlopeZone`, `SlopeNetwork`), the obstacle checks of the lift line solvers (tow, chair/detachable, gondola, cable car) and `Simulation/Visitors` (`ResortNetworkBuilder` connection edges and agent movement along them).
- Presentation: `Presentation/Slopes` (`SlopeNetworkView` draws zone discs; `SlopePreviewView` gets zone handles and end-section marks) and the Draw slope step bar.
- Economy: slope quotes count trees, rocks and smoothing inside zones.
- Saving: no new data (zones are already saved); load draws zones.
- Docs: `docs/slopes.md` §4 and §5 checks, `docs/simulator.md` connection description.
