# Design

## Context

See proposal.md for why. This is what exists on `development` that the change relies on:

- **Lifts.** `LiftRegistry` holds `TowLift`, `ChairLift` and `DetachableLift` lists with shared ids. Each lift has `Start()` and `Stop()` on a `CableDrive` that ramps the speed smoothly, as the `*-lift-operation` specs require. There is no condition, no status beyond `Running`, and no lift name yet.
- **Session.**
  - `GameSession` is advanced in fixed 0.1 s steps by `FixedStepClock`.
  - `SaveSnapshot` has `Economy.BalanceTaler`, a `RandomSnapshot.Streams` map that is still empty ("room for named streams"), and `SaveFormat.Current = 1`.
  - Any new session state must be saved or marked `[NotSaved]`.
- **Money.** `ResortStatus.BalanceTaler` and `PlaceholderStatus.AddToBalance` exist. Real running costs come with #17.
- **Time.** There is no calendar or time of day. `Simulation/Calendar` is empty, and #16 brings the date, the day from 08:00 to 21:00, and 60× speed.
- **Notifications.** The HUD notification drawer reads an `INotificationFeed`. Today only a `PlaceholderNotificationFeed` exists (game-player-hud design §7).
- **Service buildings.** These come from `game-play-build-service-buildings`, which is not merged yet:
  - `ServiceBuildingRegistry` with `BuiltServiceBuilding { Id, DesignId, Centre, Yaw, FloorAltitude, BuiltVehicle[] }`.
  - The snowmobile prefab and the parking spots on the forecourt.
- **Selection.** Nothing in the world can be selected yet. The build tools use `BuildPointer` to tell taps from drags.

Requirements are in `specs/lift-condition`, `specs/maintenance-mechanics`, `specs/mechanic-visuals` and `specs/object-details-panel`.

## Goals / Non-Goals

**Goals:**
- Keep maintenance a pure, deterministic simulation system in `Mogul.Simulation/Maintenance/` with edit-mode tests. Presentation only reads it.
- Give every lift kind the same condition and status through one per-lift record keyed by lift id, without changing the three lift classes' motion code.
- Build one reusable selection and details-panel shell that later changes (ski school hire, hotel details) can add contents to.

**Non-Goals:**
- Maintenance of anything other than lifts.
- Priorities, sending a mechanic to a chosen lift, major services, shifts, and routing over pistes or roads.
- Snowmobile physics, collisions, or avoiding trees and lifts on the way.
- A full lift details panel (capacity, queues, controls). Only condition and status are shown.

## Decisions

### 1. `LiftCondition` side table, not fields on each lift class

`MaintenanceState` (owned by `GameSession`) holds a `Dictionary<int, LiftCondition>` keyed by lift id:

- `LiftCondition { float Percent; LiftStatus Status; int ClaimedBy; }`
- `LiftStatus { Running, BrokenDown, ClosedForSafety }`. The panel works out "Mechanic on the way" and "Being serviced" from the claiming mechanic's activity.

An entry is added when a lift is built, through the registry's add paths or a `LiftBuilt` hook. A lift kind enum (`ButtonLift`, `TBar`, `FixedGripChair`, `Detachable`) picks the row in the `LiftWearTable`.

*Why:* the three lift classes are already big and covered by motion tests, so a side table leaves them alone. Status changes go through each lift's own `Stop()` and `Start()`, so the motion specs keep holding.

*Alternative:* an `ILiftMaintainable` interface on each lift class. Rejected: it adds the same three fields three times and touches the motion tests.

### 2. Wear and breakdown step

Maintenance runs once per **game minute** rather than every 0.1 s step. `GameSession` counts steps and calls `MaintenanceSystem.Tick(minute)` every 600 steps.

- **Wear.** If the lift's cable drive is `Running` and its speed is above 0, the system subtracts `rate / 60`. A lift that is slowing down still counts, which is good enough.
- **Breakdown roll.** One `NextFloat()` per running, non-Critical lift per minute, against `hourlyChance / 60`. The draw comes from the named stream `"lift-breakdowns"`, a `Unity.Mathematics.Random`. Its state goes into `RandomSnapshot.Streams` (engine.md, Determinism).
- **Order.** Lifts are visited in ascending id, so the order of draws is stable.
- **Critical.** Crossing below 25% sets `ClosedForSafety` and calls `Stop()`. A breakdown sets `BrokenDown` and calls `Stop()`. Each raises `LiftBrokeDown` or `LiftClosedForSafety`.

| Lift kind | Wear %/running h | Service min | Repair min |
| --- | --- | --- | --- |
| Button lift | 0.4 | 30 | 60 |
| T-bar | 0.5 | 45 | 75 |
| Fixed-grip chairlift | 0.8 | 90 | 120 |
| Detachable chairlift | 1.2 | 150 | 180 |

| Band | Breakdown chance per running hour |
| --- | --- |
| Good | 0.5% |
| Worn | 3% |
| Poor | 10% |
| Critical | — (closed) |

*Why per minute:* rolling every 0.1 s step would mean 600 draws an hour per lift for the same result. A minute is fine-grained enough at 60× speed, where a game minute is one real second.

*Why these rates:* a Button lift in a 13-hour day loses 5.2%. It turns Worn after about 4 days and Critical after about 14. With one mechanic and a handful of lifts that is a visible but manageable load. The docs' 1% a week is far too slow for play (proposal, assumptions). The tables live in one `LiftWearTable` so they can be tuned.

### 3. Mechanics as a state machine on the same minute tick plus sub-minute travel

`Mechanic { Id, GarageId, SnowmobileVehicleId, Activity, ClaimedLiftId, JobKind, float3 Position, float Heading, float3 Target, double RemainingSeconds }`.

`Activity` is one of `Idle`, `Riding`, `SteppingOff`, `Working`, `SteppingOn`, `Returning`.

- Mechanics move every **fixed step**, not every minute, so presentation can interpolate. Riding moves `8.333 m/s × step` along the straight line from start to target. The line is projected on the height field, and its 3D length is precomputed as a polyline sampled every 2 m. Position and heading are read from that polyline.
- Activity changes and timers run every fixed step as well. Job search runs at the game minute tick for idle mechanics, and right away on a `LiftBrokeDown` event.
- **Claiming.**
  - Candidates are taken in this order: repairs, then services (below 80% or `ClosedForSafety`), then, only when chaining, unclaimed lifts below 90%.
  - Within a group, the nearest top station wins: to the garage for idle mechanics, to the mechanic's position when chaining. Ties go to the lowest lift id.
  - Mechanics are processed in ascending id, so claims are deterministic.
- **Top station position.** This comes from each lift's geometry: the end station for tow lifts, and the top terminal for chairs. The mechanic stops at a standing point 6 m to the side of the station, on the side facing away from the line. The snowmobile parks there too.
- **Finishing work.** Sets `Percent = 100`. If the status was `BrokenDown` or `ClosedForSafety`, it becomes `Running`, the lift's `Start()` is called, and `LiftBackInService` is raised.

*Alternative:* `NavMesh` agents. Rejected: they are not deterministic, are outside the simulation assembly, and there is no network to route on yet.

### 4. Hiring, dismissing, wages

- **`HireMechanicCommand(garageId)`** checks that the building is a maintenance garage and holds fewer than 4 mechanics. It adds a `BuiltVehicle` of kind `Snowmobile` to the garage's vehicle list, at the next free extra parking spot (four spots defined in the garage design beside the groomer spots), and adds a `Mechanic`. It takes Tl 230 from the balance.
- **`DismissMechanicCommand(mechanicId)`** removes the mechanic and their snowmobile vehicle and releases the claim.
- **Wages.** These go through an `IWageSink` (today `ResortStatus.AddToBalance`, later #17's expense ledger) at the start of each game day. Until #16's calendar exists, a game day is 24 game hours of `FixedStepClock.SimulatedSeconds`, counted from the start of the game. When the calendar arrives, `MaintenanceSystem` listens to its `DayStarted` instead, which is a one-line swap behind an `IDayClock` interface.

### 5. Events and notifications

`GameSession` events: `LiftBrokeDown(id)`, `LiftClosedForSafety(id)`, `LiftBackInService(id)`, `LiftsNeedMechanics()`, `MechanicHired(id)`, `MechanicDismissed(id)`.

A `MaintenanceNotificationFeed : INotificationFeed` in `Mogul.UI` turns them into the notification texts from the specs. The lift label is the lift's name when lifts get names; until then it is "<Type> <id>" (for example "T-bar 3").

The "no mechanics" warning is a latch in `MaintenanceState`, saved, and reset when the mechanic count goes from greater than 0 to 0.

### 6. Selection and details panel

- **Selection.** `Presentation/Selection/WorldSelection` raycasts on a `Selectable` layer. Colliders are added to the lift station, pole and cable views (cable as a thin capsule per span) and to service building views. Tap and drag are told apart through the same `BuildPointer` rule (movement under the drag threshold), so a camera pan never selects. Selection is off while `BuildToolRegistry` has an active tool.
- **Panel.** `UI/Details/DetailsPanel.uxml` is a right-anchored panel using design-system tokens, with a header, a close button, and a content slot. `IDetailsContent` implementations are `LiftDetailsContent`, `GarageDetailsContent` and `ServiceBuildingDetailsContent`. Contents poll a read-only view model each frame they are visible, not each fixed step. Escape is handled through `NavigationCancelEvent` like the build row.
- **Confirm.** `ConfirmDialog` is a small modal inside the panel with Confirm and Cancel. It is reused later by demolition.
- **Layout.** `HudLayoutTests` gain a case with the panel open at 1280×720 at the largest UI scale.

*Why a generic shell:* the ski school design (Open Questions) explicitly waits for "a building details panel"; this change brings it.

### 7. Mechanic visuals

- `MechanicView` instantiates the snowmobile prefab from `ServiceVehiclePrefabSet` and a mechanic figure. The figure is the visitor character rig with a work palette (orange jacket, dark trousers, helmet) when `assets-visitor-characters` is present. Otherwise it is a placeholder capsule figure in the same colours, in `Content/Prefabs/Characters/MechanicPlaceholder`.
- **Poses.** Seated while riding. Standing with a "working" loop while working (the rig's idle when no work clip exists). Get-off and get-on are 10 s game-time blends. The placement on the ground uses the height field. Pitch follows the slope between the front and rear ski points.
- **Snowmobiles at home.** These are the `BuiltVehicle` records that the service building presenter already parks. A mechanic's snowmobile is hidden from the parked set while the mechanic is away, and drawn by `MechanicView` instead.

### 8. Saving

`SaveSnapshot` gains:

- `List<LiftConditionSnapshot> LiftConditions` (lift id, percent, status, claimed by).
- `List<MechanicSnapshot> Mechanics` (all fields of §3, path endpoints instead of the sampled polyline, which is rebuilt on load).
- `MaintenanceSnapshot` (no-mechanics latch, next day boundary).
- The `"lift-breakdowns"` stream in `Random.Streams`.

`SaveFormat.Current` goes up by one from whatever it is when this lands (2 if the service buildings change is merged first).

An older save loads with a 100% entry with status `Running` for every lift (a lift saved as stopped keeps its stopped cable), no mechanics, and a fresh stream seeded from the game seed.

## Risks / Trade-offs

- [Straight-line travel drives through trees, lifts and buildings.] → Accepted until a piste network exists. The route is drawn over the terrain, so it never goes under the ground. Open question in the proposal.
- [At 60× speed a snowmobile crosses 500 m per real second, which may look comical.] → The speed is data. Presentation interpolation keeps it smooth. Tune it together with #16's time scale.
- [The day boundary for wages changes when #16 lands, so the first day may be charged at a different moment.] → Behind `IDayClock`, and covered by a test of both clocks.
- [This depends on an unmerged change (`game-play-build-service-buildings`) for garages and snowmobiles.] → Tasks start with a check that it is merged. The simulation work (groups 1–2) only needs a garage id and position, so it can be tested with a fake registry.
- [Colliders on poles and cables add physics cost.] → They go on a dedicated layer with no rigidbodies, raycast only on tap, and cables use one capsule per span.

## Migration Plan

The save format change is additive (see §8). Rolling back means removing `Maintenance/`, the selection and panel, the mechanic views and the snapshot lists. Newer saves would then be refused as "newer version", which is the existing behaviour.

## Open Questions

- Exact wear rates, breakdown chances and travel speed are tuned in play once #16's time scale is in. Only the table values change.
- The work palette colour names in the design-system palette (an existing orange or a new swatch) are settled during the art task.
