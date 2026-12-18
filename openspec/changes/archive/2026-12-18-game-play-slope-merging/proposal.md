# Proposal

> GitHub issue: [#143 Merge a new slope into an existing slope that ends in the same zone](https://github.com/hexmasternl/mogul/issues/143)

## Why

A slope can only run from a start zone to an end zone. When the player builds a second slope from another lift top down to the same lift base, and it runs over an existing slope on the way, the game just draws both on top of each other and charges the full length twice. Real resorts branch: an upper run flows into a lower one. `docs/slopes.md` §4 already describes this ("When a slope ends on the path of another slope, it joins it at a junction zone"), but it was left for later. Merging makes upper slopes cheaper to build, keeps the network tidy and lets the game enforce the skill pattern of game plan §7 ("a green piste should not run into a red one").

## What Changes

- **Merge offered while drawing.** In step 3 of Draw slope, when the new slope's end zone is the same zone as a built slope's end zone and the new centre line runs into that slope's strip above its last end section, the step bar shows **Merge into Slope N**.
- **Cut at the merge point.** Merging ends the new slope where its centre line first enters the built slope's strip, in a new **junction zone** on the built slope's centre line. The lower part of the new slope is dropped and its price is recalculated; ground already in the built slope's outline is not charged again. Undo takes the merge back.
- **Several tops.** Several slopes may merge into one built slope; a merge point inside an existing junction zone joins that zone.
- **Difficulty rule.** The *way on* from a junction is the built slope below it (and that slope's own way on, if it is merged too). A merged slope's colour is the harder of its own steepness colour and the way on's colour. When merging would raise it, the player is asked first ("This slope will become red, because the slope it joins is red below the junction.") with **Merge** / **Cancel**.
- **Two slopes.** The merged (top) and built (bottom) slope stay separate slopes for grooming, details and demolition. The groomer kind keeps following each slope's own steepness colour.
- **Network and visitors.** A junction is a node of the slope network. Visitors at the end of a merged slope ski on along the built slope from the junction; their skill check uses the way on's colour.
- **Details, save, demolish.** The details panel shows "Joins Slope N" and the raised colour; save/load keeps junctions; demolishing the bottom slope turns the top into a dead end with its own colour, demolishing the top removes an unused junction zone.

## Capabilities

### New Capabilities
- `slope-junctions`: merging a slope into a built slope that shares its end zone: the merge candidate, the merge point, junction zones on a built slope, the way-on colour and the raised colour, routing through junctions, grooming, saving and demolishing merged slopes.

### Modified Capabilities
- `slope-creator`: the Merge button, the difficulty confirmation, cutting the preview, pricing and the step bar texts for a merged slope.
- `slope-network`: a zone can be a junction on another slope's path; a slope's colour is split into its steepness colour and its (possibly raised) colour; the network query includes junctions.
- `slope-grooming`: the current colour starts from the slope's colour including the raise.
- `slope-details`: the panel shows what a slope joins or is joined by, and a raised colour.

## Impact

- Simulation: `Mogul.Simulation.Slopes` (`SlopeZone` gains a host slope and distance along it, `SlopeNetwork` junction queries and colour, `SlopePlanner`/`SlopeEstimate` merge detection, cut and price, `SlopeValleyConnection` follows junctions), visitor routing and skiing along a slope from a junction, grooming candidate colour, save data (new optional fields; old saves load unchanged), demolition of slopes.
- Presentation/UI: Draw slope step bar (Merge button, confirmation dialog, "Joins Slope N"), slope preview cut, slope details panel text, marker colour follows the raised colour.
- Docs: `docs/slopes.md` §4 Junctions and §8 Scope, `docs/simulator.md` junction nodes.
- Scope: docs/slopes.md §8 lists mid-slope junctions as later than the first version; this change brings the joining half forward. Branching off partway down a slope stays out of scope.

## Assumptions & open questions

- **Assumption:** "the exact same endpoint" means the new slope's end zone is the same (joined) zone as the existing slope's end zone; the player draws the slope all the way down first and then merges.
- **Assumption:** the "bottom part" whose difficulty counts is the existing slope below the junction, not the whole existing slope.
- **Assumption:** "top part will change difficulty to [x]" raises the merged slope's shown colour (step bar, markers, details, visitor choice). The groomer kind keeps following its own steepness colour.
- **Assumption:** the bottom slope stays one slope over its whole length; it is not split at the junction.
- **Assumption:** a merge is offered only when the overlap starts above the built slope's last end section (50 m, or a quarter of a short run).
- **Assumption:** a junction zone does not loosen the built slope's middle-section lift clearance.
- **Open question:** should a merge also be possible by placing the end zone directly on another slope's path, with a different end zone (the docs/slopes.md junction)?
- **Open question:** should an easier slope ending in a zone where only a harder slope starts (no merge) also be raised, or only warned about as a difficulty trap (docs/simulator.md §8)?
