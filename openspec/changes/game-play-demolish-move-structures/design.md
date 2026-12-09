# Design

## Context

See proposal.md for the motivation. Today:

- Every structure kind has its own registry: `LiftRegistry` (shared lift id space over `TowLift`, `ChairLift`, `DetachableLift`, `GondolaLift`, `CableCar`), `SlopeNetwork`, `ApartmentRegistry`, `HotelRegistry`, `LodgingRegistry`, `VenueRegistry`, `RetailRegistry`, `ServiceBuildingRegistry`, `SkiGardenRegistry` / `SkiSchoolRegistry` and `ParkingLotRegistry`. Each is filled by a build command on `GameSession` (partial classes per kind); none has a remove path.
- `StructureRef(StructureKind, id)` and `BuildDateBook` identify structures and their build dates. Slopes and parking lots are not `StructureKind`s and are not selectable (`SelectionKind`).
- Running costs register as `IRunningCostSource` and can be removed (`GameSession.RemoveRunningCostSource`). Maintenance jobs and mechanics refer to lifts and garages by id (`MaintenanceSystem`, `Mechanic.GarageId`).
- `Ledger.Charge` / `Book` / `Receive` handle money; `PriceList` quotes builds with parts (structure, line, clearing).
- Slope zones connect to lifts through `LiftEnds` (`slope-network` "Zones connect to lifts"); `visitor-day-routine` already checks for a lift-and-slope loop.
- Stay guests pay their whole stay at arrival (`lodging-guests`, `accommodation-pricing`).
- The open change `game-play-lift-upgrades` adds a lift works state (close queue, let riders unload, stop). `game-play-avalanche-control` adds slope selection and a slope details panel. Several open changes (area unlocks, milestones, statistics, guest reviews, terrain park, avalanche control) need a "structure removed" hook.

## Goals / Non-Goals

**Goals:**
- One demolition flow and one confirmation for every structure kind, driven by a small per-kind adapter.
- A single removal event other systems subscribe to, so later features don't each patch every registry.
- Reuse each building's existing placement tool for Move instead of a second placement implementation.

**Non-Goals:**
- A general network validator or health panel; only the three demolition warnings.
- Demolition animations, rubble or scars.
- Moving lifts or slopes.

## Decisions

### 1. `IDemolishable` adapter per kind, one `Demolition` service

Each kind gets a small adapter (`LiftDemolition`, `SlopeDemolition`, `BuildingDemolition<TRegistry>`, `ParkingLotDemolition`) that can: describe the structure (name, build value fallback, footprint), report the people affected, start removal and finish removal. A `Demolition` service on `GameSession` builds the `DemolitionQuote` (refund, fee, net, warnings, affected people) and executes it. The UI only talks to `GameSession.QuoteDemolition(ref)` and `GameSession.Demolish(ref)`.

`StructureKind` gains `Slope` and `ParkingLot` so every structure has a `StructureRef`; `SelectionKind` gains the same two.

*Alternative:* a `Demolish` method on every registry called from each details content. Rejected: the refund, warnings and event logic would be duplicated per kind.

### 2. Build values in a `BuildValueBook`

Like `BuildDateBook`: a dictionary `StructureRef → long` filled by every build command with the quote total minus its clearing part. The fallback for missing entries asks the adapter for today's price-list price of the same design, line or size without clearing. Move does not change the build value.

### 3. Resale as a pure function

`ResaleValue.Refund(buildValue, ageGameSeconds, condition?)` and `ResaleValue.LiftFee(buildValue)` in `Simulation/Economy`, with the share table (50 %, −10 points per full game year, floor 10 %) and the fee (5 %, minimum Tl 5,000) as constants in one place so they can be tuned. Age is now minus the build date, or minus the game's start date when no build date is recorded.

### 4. Network warnings by comparing reachability before and after

`DemolitionImpact` takes the slope network and the lift ends, removes the target in a copy of the adjacency (not the real network), and compares:
- slope start zones reachable from any lift top or slope end, before vs after → stranded slopes;
- lifts whose top has at least one slope starting there, before vs after → lifts without a way down;
- the `visitor-day-routine` loop test, before vs after → last loop lost.
Only items that change from OK to broken are listed, so pre-existing problems are not blamed on the demolition.

*Alternative:* full `docs/simulator.md` §8 validator. Deferred: needs difficulty traps, opening hours and the village path model.

### 5. Removal states for lifts and slopes

A lift being demolished enters a `Demolishing` state that closes the queue and refuses opening, wear, breakdowns, running cost and mechanic jobs; the lift family's tick removes it when its rider count reaches 0. A stopped or broken-down lift's riders are put at the station they were riding to and it is removed at once. If `game-play-lift-upgrades` lands first, its works emptying phase is reused; otherwise this change adds the emptying phase and that change reuses it.

A slope being demolished is marked closed-for-demolition: route planning treats it as gone, visitors on it keep skiing to its end zone, and the network removes it when its skier count reaches 0. If `game-play-avalanche-control` lands first, its closed-slope handling in route planning is reused.

Money is booked at Confirm, not at removal, so the confirmation's numbers are exactly what the player gets.

### 6. `StructureRemoved` and `StructureMoved` events

`GameSession` raises `StructureRemoved(StructureRef)` after the registry entry is gone, and `StructureMoved(StructureRef, oldFootprint, newFootprint)` after a move. Subscribers in this change: running costs, `BuildDateBook`, `BuildValueBook`, maintenance jobs, visitor plans and targets, footprint caches, selection (closes the panel), presentation views. The open changes above subscribe to these instead of adding their own hooks.

### 7. Re-housing guests and staff

Re-housing walks the target's guest groups in arrival order and asks the accommodation search used for arriving groups for an accommodation with enough free beds for every remaining night, ignoring price acceptance (the guest already paid). A group with no match gets `remaining nights × guests × price paid per guest-night` booked with `Ledger.Book` in the accommodation category and leaves through the normal departure path. Mechanics and instructors use the existing assignment rules of their kind to find a base with room; the rest go through the existing dismiss path.

### 8. Move reuses the build tools

Each building build tool gets a "relocate" mode started with a `StructureRef`: it loads the building's design and rotation, excludes the building's own footprint from obstacle checks, and quotes `25 % × build value + clearing at the new spot` instead of the build price. On Confirm, `GameSession.Move(ref, centre, yaw)` charges the quote, clears the new spot, updates the registry entry's footprint in place (same id and state), moves parked vehicles and entrance targets, and raises `StructureMoved`. Terrain under the old footprint is left untouched.

### 9. Saving

A new save format version adds: the `BuildValueBook` entries, the set of lifts and slopes in their removal state, and the next-id counters already in use stay authoritative so freed ids are never reused. Moved buildings need nothing new: their footprint is already saved. Older saves load with no build values (fallback) and no removal states.

## Risks / Trade-offs

- [A lift whose riders never reach a station (stuck in a broken state) never finishes emptying] → a broken-down or stopped lift is removed at once with its riders placed at their destination station.
- [Every system that holds a structure id may keep a dangling reference] → the `StructureRemoved` event plus an edit-mode test that demolishes one structure of each kind and runs the simulation for a game day, asserting no exception and no reference to the removed id.
- [Re-housing could overbook beds] → the same free-bed check per night as arriving groups.
- [Concurrent open changes add their own demolish assumptions] → this change owns the event and the refund rules; the related changes note how they react.
- [Players may build and demolish for profit] → the refund is at most 50 % of what was paid, so it always loses money.

## Migration Plan

New save version with a loader for the previous version (no build values, no removal states). No rollback beyond the usual: older builds cannot read the new version.

## Open Questions

- Fee for large buildings (`docs/financial.md` §4): left out; adding it later only changes `ResaleValue`.
- Rubble or scars after a demolition: a presentation-only addition later.
