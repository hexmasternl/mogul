# Design

## Context

See proposal.md for the motivation. Current state on `development`:

- `Mogul.Simulation.Slopes`: `SlopeNetwork` holds `SlopeZone`s (id, centre, diameter, exit/entrance lifts) and `Slope`s (id, start zone id, end zone id, control points, width, derived centre line, segments and colour). `SlopesFrom(zone)` / `SlopesInto(zone)` drive routing; `SlopeValleyConnection` walks slopes backwards from valley zones through shared zones.
- `SlopePlanner` / `SlopeEstimate` drive Draw slope: zone snapping (a preview whose centre is inside an existing zone joins it), validity, colour, cost (length, trees/rocks in the outline, smoothing). A shared zone is charged once.
- Visitors ski a slope from its official start point to its official end point, then glide to a lift queue or continue on a slope starting in the end zone (`visitor-movement`). The skill check uses the slope's current colour (`slope-grooming`).
- Grooming plans per slope by area (length × width); groomer kind follows the colour from the steepest stretch.
- `docs/slopes.md` §4 already names junction zones; §8 lists mid-slope junctions as later.

## Goals / Non-Goals

**Goals:**
- A merged slope is an ordinary `Slope` whose end zone is a junction zone on a host slope; nothing about the host changes.
- One colour rule, derived and recomputed, never stored as player input.
- Deterministic routing, grooming and save/load with junctions.

**Non-Goals:**
- Branching off partway down a slope (start zone on a path).
- Splitting the host slope into two slopes at the junction.
- A general difficulty-trap validator (docs/simulator.md §8).
- Editing built slopes.

## Decisions

### D1. Junction zone = zone with a host

`SlopeZone` gains an optional host: `HostSlopeId` and `HostDistance` (metres along the host's run from its official start point). A junction zone is otherwise a normal zone, so zone sharing, drawing as prepared snow and "charged once" work unchanged. The junction zone's centre is the point on the host's centre line at `HostDistance`.

*Alternative considered:* split the host into two `Slope`s at the junction. Rejected: the issue wants groomers to see top and bottom as two slopes (top = merged, bottom = host), it would change the host's id, name, grooming dates and markers, and repeated merges would fragment it.

### D2. Merge candidate and merge point are computed by the planner

In step 3 the planner checks, after every change, the built slopes whose `EndZoneId` equals the preview's end zone id. For each, walk the new centre line from the top at the sample step and find the first sample within half the host's width of the host's centre line, projected to a run distance on the host. A candidate requires that distance to lie above the host's last end section (`SlopeSections`). The first hit from the top wins. The merge itself is a planner edit (so Undo works through the existing undo stack): trim control points below the merge point, add the merge point as the line's end, replace the end zone with a junction zone (new or joined when its centre lies inside an existing junction zone on that host). Diameter: host width rounded up to 10 m, clamped to 40–160 m.

### D3. Colour: steepness colour plus way-on colour

`Slope` keeps its steepness colour (today's `Colour`). The network computes a slope's colour as `max(steepnessColour, wayOnColour)` for slopes ending in a junction zone, where `wayOnColour` is the max segment colour of the host from `HostDistance` to its official end point, max'd recursively with the host's own way-on colour. Slopes always go downhill, so the recursion is acyclic; cache per network version and invalidate on `Changed`. Every consumer that shows or uses the difficulty for visitors (step bar, markers, details, routing, current colour) reads the network colour; the groomer-kind check keeps reading the steepness colour.

*Alternative considered:* store the raised colour on the slope at merge time. Rejected: it would go stale when the host is demolished or when chains change.

### D4. Routing through a junction

The network exposes `WayOnFrom(zone)` returning `(host, distance)` for a junction zone. Visitor movement treats a merged slope's end as a hand-over: the visitor continues skiing the host from `HostDistance` (no glide), reusing the host's skiing path from that distance. The skill check for choosing a merged slope uses the merged slope's current colour, which already includes the way on; for safety the host's current colour below the junction (with moguls) is also checked so a mogulled host keeps visitors off. `SlopeValleyConnection` treats a junction zone as reaching the valley when its host does.

### D5. Price

`SlopeEstimate` already excludes a built shared zone's ground. Extend the outline subtraction to the host's outline: trees, rocks and smoothing samples inside any built slope's outline (host strip and zones) are neither priced nor worked. The length part covers only the merged slope's run.

### D6. Save

`SlopeZone` save data gets two optional fields (`hostSlopeId`, `hostDistance`); absent means an ordinary zone. Old saves load unchanged. Add the fields to the save-coverage checks.

### D7. Demolition

Demolishing a host clears `HostSlopeId` on its junction zones: they become ordinary end zones (dead ends unless a lift entrance lies inside). Colours recompute through `Changed`. Demolishing a merged slope removes its junction zone if no other slope uses it, without restoring trees or ground (as for any demolished slope).

## Risks / Trade-offs

- [The new centre line clips the host's strip only briefly (a crossing) above the real overlap] → The candidate uses the first entry, which can be a crossing; the marked merge point on the preview shows the player where it would cut, and Undo reverts. Revisit if playtesting shows false merges.
- [Visitor hand-over mid-slope] → Reuse the host's path from a distance rather than building a new path; cover with an EditMode test that a visitor reaches the host's end zone.
- [Conflicting deltas] → `game-play-grooming-order` (#138) and `game-play-avalanche-control` also modify the `slope-details` "Slope details panel" requirement. Whichever change is archived later must merge the bullet lists by hand.
- [Raised colour surprises the player] → The confirmation and the details text ("blue on its own") explain it.

## Migration Plan

Additive. Old saves have no junction zones and load unchanged. No rollback concerns beyond reverting the code.

## Open Questions

- Should the merge point snap to a nearby bend of the host rather than the exact first entry? Can be tuned during implementation without changing the specs.
