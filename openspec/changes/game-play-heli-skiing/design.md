# Design

## Context

See proposal.md (Why). Relevant code and specs today:

- Service buildings (`Services/ServiceBuildingCatalogue`), retail (`Services/Retail`) and the proposed amenities (`game-play-guest-amenities`) all use the one Services picker of `ServiceBuildTool`, with preview, rotate, validity, price and **Place / Back / Cancel**. Valley designs use the valley placement rules (up to 5°, 1.5 m relief, plinth).
- Visitors have a `VisitorSkill`. Stay groups have a `VisitorBudget?` and a price `Tolerance` (`VisitorRegistry`). Day visitors have no budget. The rental detour (`VisitorSystem.Retail.cs`) is the model for a detour before skiing: a line, serving, giving up, and income per `StructureRef`.
- `ResortNetwork` knows slope zones and lift base stations. Visitors loop lift → slope → lift (`visitor-movement`) and head home from 16:00 (`visitor-day-routine`).
- The weather service gives wind by height and exposure and a visibility category (`weather-service`). Avalanche danger per area comes with `game-play-avalanche-control` (#44), which is not landed yet.
- `IncomeCategories`, `DefaultPrices`, `RunningCosts`, the research data file and `research-locks` give the money and unlock hooks. `play-area-bounds` answers whether a point is in a revealed area.

## Goals / Non-Goals

**Goals:** a buildable helipad and helicopter; player-marked drop zones with a validated descent; bookings by expert premium and luxury visitors with a fee; deterministic flights and descents; weather grounding with a notification; a resort value bonus; touch-ready UI; saving.

**Non-Goals:** rescue and construction flights, drawn freeride areas, descent injuries, several helicopters, staff, mood.

## Decisions

### 1. A heli namespace beside the other services

`Mogul.Simulation.Services.Heli` holds `HelipadDesign` (one design, id `service.helipad`), `HelipadRegistry`, `BuildHelipadCommand`, `DropZone`, `DropZoneValidator`, `HeliOperations`, `HeliGrounding` and `HeliTuning`.

- *Alternative:* a fourth entry in `ServiceBuildingCatalogue`. Rejected: the `service-building-catalogue` spec fixes exactly three buildings with parked vehicles, and the helipad has drop zones, a fee and visitors.

### 2. The helicopter is a job queue

Each helipad owns one `Helicopter` with a state (`AtPad`, `Loading`, `Outbound`, `Unloading`, `Returning`) and a FIFO queue of `HeliJob`s. The only job kind in this change is `HeliDrop` (drop zone id, guest ids). Later changes add `Rescue` (#54) or `Construction` (#68) kinds without changing the flight model. The queue is processed one job at a time; a job's timing is fully determined by its start time and the distances.

- *Alternative:* hard-code the drop cycle. Rejected: #54 and #68 already plan to share the helicopter.

### 3. Drop zones and descents

A `DropZone` has an id, its helipad, a drop point, a return point (a `NetworkPlace` that is a slope start or end zone, or a lift base station), a descent polyline, and an open flag. The descent is the straight line from drop to return in plan view, sampled every 5 m on the terrain height. `DropZoneValidator` returns the first failing reason, in this order:

1. "Outside the open area": the drop point is not in a revealed area (`play-area-bounds`).
2. "Too low": the drop point is below 2,200 m.
3. "Too steep to land": the mean slope within 10 m of the drop point is over 25°.
4. "Space taken": the drop point is within 15 m of a slope, lift line or structure.
5. "Pick a slope or lift base": the return point is not a slope zone or a lift base station.
6. "Not enough drop": the return point is less than 300 m lower.
7. "Too far": the horizontal distance is more than 4 km.
8. "Descent too steep": a 20 m stretch of the descent is steeper than 45°.
9. "Too many drop zones": the helipad already has 3.

The descent may cross forest and other slopes; it does not clear trees and is not a slope (no grooming, no colour, not in `slope-network`). When the return place disappears (its slope or lift is demolished), the drop zone closes with the reason "Closed: no way back" and can only be removed or re-marked.

- *Alternative:* let the player draw a free descent path. Rejected for now: #69 will add drawn freeride areas, and one straight line keeps validation and movement simple.

### 4. Bookings

When an Expert visitor whose group budget is Premium or Luxury goes out in the morning (after any rental and pass purchase), a seeded draw on (visitor id, day) decides with 30% whether they want a drop today. They book only if a helipad has an open drop zone, flights are not grounded, the time is before 15:00 and the fee ≤ Tl 450 × the group tolerance. They pick an open drop zone by seeded draw, weighted equally, and walk to the nearest helipad that owns it. Otherwise they ski as usual; a refusal on price is counted as "refused today" in the panel. A visitor books at most one drop a day.

### 5. Waiting and flights

Guests wait at the helipad lounge in arrival order, grouped per drop zone. A `HeliDrop` job is queued when a group for one drop zone reaches 4, or 15 game minutes after its first guest arrived. Flight time = loading 3 min + distance ÷ 180 km/h + unloading 3 min, then the return leg. The fee is booked through `Income.Heli(helipad, taler)` per guest at loading, and fuel (Tl 250) is booked through `RunningCosts` as an expense when the job starts. No job starts after 15:00; guests still waiting then go skiing without paying. The helicopter's position is a pure function of the job start time and the distances, so it doesn't depend on frame rate.

### 6. Descent and rejoining

At unloading, the guests are placed at the drop point and move along the descent polyline at the expert slope speed of `VisitorTuning`, drawn as skiing. At the return point they continue exactly as a visitor who reached that place at the end of a slope: they join the lift queue, or start the slope there. From 16:00 they head home from the return point, as `visitor-day-routine` describes.

### 7. Grounding

`HeliGrounding` evaluates every open drop zone every 10 game minutes, and at once when a job is about to start. Its reasons, in order of priority, are: "lightning" (when the weather service reports thunder; until then never), "strong wind" (the mean wind at the drop point's height and exposure is 50 km/h or more), "poor visibility" (the visibility category at the drop point is Poor or Whiteout), and "avalanche danger" (once `game-play-avalanche-control` has landed: the area's danger is 4 or more). A grounded drop zone takes no new bookings and starts no jobs. A flight already in the air completes. The helipad is Grounded when all of its open drop zones are grounded. The first reason found is the one shown.

The Warning notification "Heli-skiing grounded: <reason>" with Show me (to the helipad) is raised when a helipad goes from not grounded to grounded, so at most once per grounding spell. Waiting guests for a grounded drop zone leave the line and go skiing without paying.

### 8. Resort value

The Terrain provider gets a flag "heli skiing available": a helipad with at least one open drop zone that is not closed for "no way back". When the flag is set, Terrain for the expert segments (all budgets) and the freerider profile is raised by +10, and the Premium and Luxury expert segments get another +5, each capped at 100. Weather grounding does not clear the flag, so the value doesn't flicker.

### 9. UI and placement tool

- Helipad card in the Services picker (after the amenity cards when those have landed), shown locked until the node is invented (`research-locks`).
- The `DropZoneTool` is started from **Mark drop zone** in the Helipad panel. It has two steps: tap the drop point, then tap the return point. The preview shows the flag, the descent line (green when valid, red when not), the vertical drop and length, and the reason. **Confirm / Back / Cancel** buttons are at least 44×44 px; a tap never confirms on its own.
- Panels go through `structure-details`: the Helipad facts and controls, and a drop zone panel opened by tapping the flag marker.

### 10. Saving

A new `heli` save section holds helipads (design id, position, rotation, build date), drop zones (points, return place, open flag, closed reason, drops today), the fee, the helicopter state and its job queue, waiting guests, guests on a descent (polyline progress), today's counts and the grounding state per helipad. `SaveFormat.Current` goes up by one; the migration adds an empty section and the default fee.

## Risks / Trade-offs

- [The straight-line descent can cross cliffs or other slopes] → the 45° rule rejects cliffs; crossing slopes is accepted for now and visitors on a descent are not counted as on that slope.
- [Few eligible visitors make the helipad a money loser] → all numbers live in `HeliTuning`; the panel shows income and flights so the player can judge it.
- [Grounding before #44 and thunder exist] → those checks are no-ops behind feature checks, so this change can land in any order.
- [The save format bump conflicts with other changes] → take the next free version when applying, as other changes do.

## Open Questions

- Should rescue flights (#54) take priority over and interrupt heli drops?
- Should descents carry an injury risk tied to avalanche danger?
- Should a second or bigger helicopter be a research item?
- Should freeriders book drops once visitors carry that profile?
