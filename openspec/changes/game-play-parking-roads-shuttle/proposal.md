# Proposal

> GitHub issue: [#50 [Game] - Parking, roads and a ski shuttle bus: sized lots, day visitors by car, shuttle lines](https://github.com/hexmasternl/mogul/issues/50)

## Why

Day visitors depend on parking, but the parking lot is a fixed 40 × 25 m block, day visitors simply appear on foot at its entrance, and nothing connects the village to the outside world. Game plan §8 lists parking, roads and bus stops as infrastructure, and `docs/visitors.md` §4 and §6 make access capacity (parking, road, bus) the hard limit on day visitors. `docs/accomodations.md` adds a ski shuttle that "removes most of the penalty for being far from a lift". Without roads, cars and a shuttle, the player cannot shape how visitors reach the lifts, and homes far from the lifts have no remedy.

## What Changes

- **Sized parking lots:** the parking lot preview gets corner handles to resize it (each side 20 to 100 m, 5 m steps). Spaces follow the area (0.06 per m², one per 16⅔ m², so 40 × 25 m keeps 60 spaces) and visitor capacity stays 2.5 per space. Build price and running cost (shown as snow clearing) become per space. **BREAKING** for the fixed-size lot rules in `parking-lots`.
- **Road connection:** a lot is connected when its entrance touches a road. An unconnected lot is still built but marked *Not connected* in its preview and details panel and takes no day visitors.
- **Valley road:** every game has a fixed, free road from the map edge onto the valley floor, placed by the game.
- **Road tool:** a Road card in the Services picker draws a 6 m wide road from an existing road, point by point, with per-segment validity, Undo last point, Confirm and Cancel. Roads stay on the valley floor inside the play area, are at most 7° steep along their length, and do not cross buildings, lift stations or corridors, or slopes. Priced per metre, with a snow clearing running cost per metre.
- **Arrival by car:** each day visitor group comes as one car that drives along the roads to a connected lot with room, parks in a bay and lets the group out at the entrance between 08:00 and 10:00. At the end of the day the group walks back and the car drives out to the map edge. Only connected lots count towards the day visitor cap.
- **Ski shuttle bus:** a Bus stop card places a stop beside a road. A Shuttle line card builds a line by picking at least two stops in order. The bus follows the roads between them and loops back. A line has 1 to 4 buses, each with a purchase price and a running cost. Buses run 07:30 to 18:30, carry up to 40 visitors and stop 30 s at each stop.
- **Visitors use the bus:** going from home to the first lift, and back home at the end of the day, a visitor takes the bus when walk, wait and ride together are quicker than walking. A bus also connects homes to lifts beyond the walking radius.
- **Lift access in resort value:** the Services factor gains a *Lift access* item: the share of beds and parking spaces within 300 m of a lift base, or within 150 m of a stop on a line that stops within 150 m of a lift base.
- **Details panels:** parking lot (spaces, cars parked, connected), bus stop (lines, visitors waiting), shuttle line (buses with add and remove, passengers today, Delete line with confirmation).
- **Saving:** roads, lot sizes, stops, lines, buses and parked cars are saved (save version bump). Older saves load their lots as 40 × 25 m with 60 spaces. Each lot gets a free road to the valley road where one can be laid, and a Warning notification names any lot that is left unconnected.
- **Docs:** `docs/visitors.md` §6, `docs/accomodations.md` (Getting there, Ski shuttle), `docs/resort-value.md` (Services checklist) and `docs/financial.md` (infrastructure prices) are updated.

Out of scope: traffic simulation (jams, junction rules), parking fees, stay guests arriving by car, bus or train, a train station, roads beyond the valley floor, demolishing roads, stops or lots, garages and EV chargers, and the map overlays of #59.

## Assumptions & open questions

Carried over from the issue:

- "Size by dragging" means corner handles on the placement preview. Each side is 20 to 100 m in 5 m steps, at 0.06 spaces per m² (one per 16⅔ m²).
- Per-space prices keep today's balance: about Tl 670 per space to build and Tl 0.135 per space per hour to run, so a 60-space lot costs what it costs now. `docs/accomodations.md` says Tl 3,000 per space. **Open:** which value should win?
- The valley road is a fixed, free road that the game places at session start, not part of the generated base map. It cannot be removed.
- Roads stay on the valley floor. Roads up the mountain are left for the planned `research.infrastructure.roads` (*Road extension*) node of the research tree (#35).
- If the research tree has landed when this is applied, Bus stop and Shuttle line are unlocked by `research.infrastructure.shuttle-bus` (no longer planned), and roads and parking stay in the start set. If it has not, they are available from the start.
- Bus figures come from `docs/accomodations.md` and are tunable: 40 seats, 30 km/h, 30 s dwell, 07:30 to 18:30, 1 to 4 buses per line, Tl 120,000 per bus, Tl 400 a day.
- Visitors have no individual mood yet, so the "walking distance penalty" works through the new Lift access item of the Services factor, and through it reputation and arrivals.
- Older saves get a free road from each lot to the valley road where one can be laid.
- **Open:** should parking fees (per car per day, `docs/financial.md`) come with this change or later?
- **Open:** should a full lot turn late visitors away with a satisfaction loss (`docs/visitors.md` §6) once a mood model exists?
- **Open:** should roads and stops be removable once a demolition tool exists?

## Capabilities

### New Capabilities

- `roads`: the valley road and player-built roads: the road tool, placement rules, costs, the road network used by cars and buses, and saving.
- `shuttle-bus`: bus stops, shuttle lines and their buses: placement, line drawing, bus operation, visitors riding the bus, details panels, costs and saving.

### Modified Capabilities

- `parking-lots`: the lot is sized by dragging, spaces and costs follow the size, it needs a road connection, it gets a details panel, and older saves migrate.
- `visitor-arrivals`: day visitors arrive and leave by car along the roads, and only connected lots count towards the cap.
- `visitor-movement`: visitors may take the shuttle bus between home and the lifts.
- `resort-value`: the Services factor counts Lift access.

## Impact

- Simulation: `Simulation/Visitors/ParkingLots.cs` (size, spaces, connection), new `Simulation/Infrastructure/` (road graph, valley road, road placement, bus stops, lines, bus system, cars), `Simulation/Visitors/ResortNetwork.cs` (bus ride edges), `VisitorSystem` (car arrival and departure, bus boarding), `Simulation/Economy` (price list entries, running cost sources), `Simulation/Economy/ResortValue` (Lift access item), save snapshot and format version.
- Tools: `Tools/Services/ServiceBuildTool.cs` (resize handles), new road, bus stop and line tools.
- Presentation/UI: road meshes, parked and driving cars, bus stop and bus models, the Services picker cards, details panel contents.
- Docs: `docs/visitors.md`, `docs/accomodations.md`, `docs/resort-value.md`, `docs/financial.md`.
- Related: #35 / `game-research-tree` (planned shuttle-bus and roads nodes), #36 / `game-play-area-unlocks` (placement follows the play area), #59 map overlays, #60 inspect a visitor.
