# Design

## Context

See proposal.md for the motivation. What exists or is proposed:

- **Code today:**
  - `GameSession` owns the registries for lifts, apartments, hotels and service buildings, and runs on a fixed-step clock (`FixedStepClock`) in `Mogul.Simulation`.
  - `INotificationFeed` and the `Notification` record feed the HUD drawer.
  - Saving goes through `SaveSnapshot`.
  - `VisitorRenderer` and `IVisitorRenderSource` (from `assets-visitor-characters`) draw instanced visitors from palette indices and poses.
- **In-flight changes this one builds on:**
  - The calendar and lift opening time come from `game-hud-time-of-day`.
  - The reputation factor comes from `game-resort-value`.
  - Pass types, prices and the price list come from `game-play-economy`.
  - Stars, the nightly value and the accommodation details panel come from `game-play-structure-details`.
  - The Services build row comes from `game-play-build-service-buildings`.
  - Bars, restaurants and dancings come from `assets-restaurants-and-bars`.
- **Not yet proposed: slopes.** Slopes, start zones and end zones come from the slope-drawing change for issue #23. This design reads them only through the resort network (§2), so the network adapter is the single place that touches slope code.
- **Docs:** `docs/visitors.md` and `docs/simulator.md` describe the full target. This change is the MVP slice of them, with the issue's rules where the issue differs (stay length, same-day arrival).

## Goals / Non-Goals

**Goals:**
- Visitors arrive, ski the network the player built, pay, and go home, deterministically and saved.
- The rules are pure C# in `Mogul.Simulation` and fully covered by edit-mode tests with fake networks.
- 500 visitors as full agents stay inside the frame budget.

**Non-Goals:**
- The full choice score from `simulator.md` §7. This change uses nearest, then random among allowed options, weighted by preferred colour.
- Moods, needs, thoughts and the tap-a-visitor panel.
- The off-screen simple simulation.
- Crowding, collisions and falls.
- Walkway paths. Walking is straight over the terrain, avoiding buildings by their footprints.

## Decisions

### 1. Visitor records and groups

- **Records.** `Visitor` is a plain struct in a `VisitorRegistry` (array plus free list, stable `int` ids). It holds:
  - kind, group id, sex, sport, skill
  - appearance indices
  - home (accommodation id or parking lot id)
  - stay start day and length in days
  - passes bought
  - state and network place
- **Groups.** `VisitorGroup` holds its members and the shared plan. Groups move together loosely: each member is its own agent, and they share the group's start time and target.
- **Why structs in arrays:** at 500 visitors this is cheap to save and iterate, and it maps directly onto the renderer's instance buffer. Alternative considered: a GameObject per visitor. Rejected by `docs/engine.md` (simulation is plain C#, rendering is instanced).

### 2. Resort network adapter

- **`ResortNetwork`** is rebuilt whenever a lift, slope or building is added or removed. Its nodes are:
  - lift base (queue)
  - lift exit
  - start zone
  - end zone
  - building entrance
  - parking lot entrance

  Its edges are:
  - lift ride
  - slope (downhill)
  - walk (between any two walkable nodes in the valley or within 300 m)
- **Connections:**
  - A lift exit connects to a start zone when the exit lies inside the zone.
  - An end zone connects to a lift base when the base-station entrance lies inside the zone, and to a slope when it is a junction (`slopes.md` §4).
- **`easiestWayDown[node]`** is computed by a reverse Dijkstra that minimises the hardest colour on the route (`simulator.md` §7). It drives the skill rule: a lift is allowed when `easiestWayDown[exit] ≤ skill`.
- **`HasSkiLoop`** is true when some lift exit connects to a start zone, and some slope end zone connects to a lift base. It is cached on rebuild.
- **Why an adapter:** the slope change is not specified yet. Only `ResortNetworkBuilder` reads slope data, through an `ISlopeSource` interface (zones with centre and radius, slopes with colour, start zone, end zone and centre line). Until #23 lands, tests use a fake source.

### 3. Generator (once a day at 06:00, plus arrival times)

- **Season demand** `phase` comes from the calendar (`seasons.md` §6). The opening day is fixed at the first Saturday of December, and the season closes on 30 April.
- **Weekday factor:** Mon–Fri 1.0, Sat 2.0, Sun 1.8 for day visitors. For stay guests, Saturday arrivals are ×2.5.
- **Stay guests:**
  - For each accommodation, in id order: `candidates = floor(freeBeds × 0.12 × phase × repFactor × weekday + r)`, with `r` uniform in [0, 1).
  - Candidates are formed into groups of 1–4 (weights 15/35/20/30%) that fit the free beds.
  - Each group draws its stay length N and its tolerance uniform in [0.85, 1.25], then checks the price (§5). Accepted groups get an arrival time uniform from 10:00 to 20:00.
- **Stay length:** `N = 3 + round(11 × Beta(a, b))` with `a = 1 + 3 × rep/100` and `b = 1 + 3 × (1 − rep/100)`. The mean is about 6 at reputation 10 and about 11 at reputation 90.
- **Day visitors:**
  - `count = min(capacity, round(catchment × phase × weekday × repFactor))`, with `catchment = 300` per map for now.
  - They are split into groups and assigned to lots with room, in lot id order.
  - Arrival is uniform from 08:00 to 10:00 and leaving uniform from 16:00 to 18:00.
  - No day visitors come when `!HasSkiLoop`.
- **Random streams.** One `Unity.Mathematics.Random` stream for the generator and one for agent decisions, both saved. This follows `simulator.md` §13, where each part has its own stream.
- **Tuning.** All constants live in a `VisitorTuning` record with code defaults and a `VisitorSettingsAsset` under `Content/Settings/`, like the resort-value tuning.

### 4. Agent state machine

The states are a subset of `simulator.md` §5:

- InAccommodation
- Walking
- Queueing
- Riding
- Skiing
- InVenue
- Stuck
- Leaving

**Decisions** happen on events: arriving at a node, a state ending, the network changing, and at 16:00.

- **Going out:**
  - Each stay guest group draws a start time between lift opening and 11:00.
  - At that time, if `HasSkiLoop`, it targets the nearest allowed node: a lift base whose exit's way down is at most their skill, or a start zone whose slopes are at their level. Nearest is by straight walking distance.
- **At a lift exit:** pick a slope from the start zone at the skill level, weighted ×2 for colours the visitor enjoys (`simulator.md` §4), then uniform.
- **At an end zone:** pick an allowed connected lift or junction slope, nearest first with some randomness. After 16:00, never a lift.
- **Homeward:** from 16:00, the target is the reachable end zone nearest home. The route is found by downhill-only Dijkstra over slopes at the visitor's level. Then they walk home.
- **Evening:** after reaching home, each stay guest has a 60% chance per evening to visit 1–2 venues that are open, for 45–120 game minutes each. They are back by 21:00, when the clock fast-forwards the night.
- **Departure:** at 07:00 on day `start + N`, the group is removed and its beds are freed.
- **Stuck:**
  - The visitor has no allowed outgoing edge and no homeward route. They wait 5 game minutes, and retry on every network rebuild.
  - A `StuckMonitor` groups stuck visitors by node. It raises one Urgent notification per node when the first visitor there becomes stuck, with the count in the message. The count is updated in the message text if the drawer has not been opened. The node can be notified again once its stuck count has returned to 0.
  - At 18:00 the remaining stuck visitors are teleported home, and the day's stuck count is recorded.
- **Movement:**
  - Fixed 1 game-second steps.
  - Walking runs at 1.2 m/s along a straight line on the terrain height.
  - Skiing follows the slope centre line with a sideways offset, at speed by skill (beginner 4 m/s up to expert 12 m/s).
  - Riding takes its position from the lift carrier: tow and chair lifts expose a carrier position by index. When a lift type has no carrier hook yet, the rider is moved along the line at line speed.
  - Queues are ordered lists per lift, boarded at the lift's capacity per hour.
- **Lift hours for this change:** lifts take riders from the clock's lift opening time until 16:00. Queues stay open until 16:00, and those in the queue still ride.

### 5. Accommodation pricing

- **Price storage:** `AccommodationPrice` is stored per apartment or hotel id in a `PriceBook` on `GameSession`. It defaults to `round(NightlyValue)`.
- **Acceptance:** `accept = price ≤ NightlyValue × repFactor × tolerance`.
- **Refusals:** each refusal goes into a ring of day stamps per accommodation. `RefusalMonitor` raises the Warning at 3 refusals within 7 days, and remembers the day it warned and the price it warned about.
- **UI:** the price row is added to `AccommodationDetailsContent` from `game-play-structure-details`, reusing the − / + / field control from the Lift passes panel (`game-play-economy`). Shortcut suppression is shared too.
- **Why the reputation factor and not the full room-value formula** (`financial.md` §7): location, season demand and personal fit need systems that don't exist yet. The factor keeps the issue's rule ("visitors don't value the accommodation high enough") testable now. The other multipliers slot into the same function later.

### 6. Pass sales

- **`PassPlanner.Cheapest(N, prices)`** is a small dynamic programme over N ≤ 14 with the four pass lengths. Cost ties are broken by the fewest passes, then by the longest passes first.
- **Payments:** they go through the economy's ledger, as accommodation income and lift-pass income.

### 7. Parking lot

- **Catalogue entry:** `ParkingLotDesign` is added beside `ServiceBuildingCatalogue` (`id: parking-lot`, 40 × 25 m, valley only, 60 cars) and offered as a fourth entry in the Services row.
- **Registry:** it is placed through `ServiceBuildingPlacement` and stored in its own `ParkingLotRegistry`, because it has no vehicles or staff.
- **Model:** a terrain-conforming quad mesh with bay markings from a decal texture, and an entrance sign prefab. It is not made in Blender, because it is ground markings and one sign.
- **Costs:** the price list gains `parking-lot` build and running costs (provisional Tl 40,000 and Tl 8 per hour).

### 8. Show me

- **Notification:** `Notification` gains an optional `WorldFocus` (`float2` map x/z).
- **Drawer:** the drawer controller shows the button when it is set. It calls `CameraRig.FocusOn(point)`, a new method that eases the focus point there over 0.6 s and keeps the heading, pitch and distance clamped to limits.
- **Why on the notification and not a callback:** notifications are saved later, and a plain value survives saving.

### 9. Saving

- **Snapshot:** `SaveSnapshot` gains:
  - visitors and groups
  - the generator and agent random states
  - queues as visitor-id lists
  - price book and refusal rings
  - parking lots
  - stuck-monitor state
- **Version:** the format version is bumped. Older saves upgrade to empty and default values.
- **Network:** the network is rebuilt on load, not saved.

### 10. Rendering

- `VisitorRenderSource` implements `IVisitorRenderSource` over the registry. It writes position, heading, pose (walk with skis or board, stand, ride, ski or board) and palette indices for each visitor outside a building.
- Positions are interpolated between simulation steps.

## Risks / Trade-offs

- [The slope change (#23) is not specified yet, so the zone shape and connection rules may differ] → All slope access goes through `ISlopeSource`, and the connection rules follow `slopes.md` §4, which #23 also builds on. Adjust the adapter if needed.
- [A new game has no visitors until December] → This follows the season design. The development spawn command makes testing possible. The tutorial work can revisit the opening day.
- [Straight-line walking crosses rivers or steep ground] → It is acceptable for the MVP valley. Walking is capped to the valley and to within 300 m of a station elsewhere. A path network comes later.
- [Stay length differs from `visitors.md` §5] → The doc is updated in task 1.1 to match the issue, and the old stay-type table moves to "later, with advance bookings".
- [500 full agents with Dijkstra per decision] → Easiest-way-down is cached per network rebuild, and decisions only look at adjacent edges. The homeward route is computed once at 16:00 per visitor, from a cached per-skill tree.
- [Show me needs `CameraRig.FocusOn`] → It is a small addition to `camera-navigation` behaviour that is not specified separately. It obeys the existing limits.

## Migration Plan

The save format version is bumped. Older saves load with no visitors, prices at the nightly value, no refusals and no parking lots. There is no rollback concern beyond the version check that already exists.

## Open Questions

- Catchment size and the arrival share (0.12) are first guesses, to be tuned in play-testing through `VisitorSettingsAsset`.
- Whether the stuck notification should suggest fixes (`simulator.md` §10) can be added later without changing these rules.
