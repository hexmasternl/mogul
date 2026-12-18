# Proposal

> GitHub issue: [#65 [Game] - Demolish structures and move buildings, with a partial refund](https://github.com/hexmasternl/mogul/issues/65)

## Why

Game plan §14 puts **demolish** in every details panel, and `docs/lifts.md`, `docs/slopes.md` and `docs/accomodations.md` all list it, but the game has no way to remove or move anything: a lift in the wrong spot, a slope that traps beginners or a hotel built too far from the village stays forever. Several open changes (area unlocks, milestones, statistics, guest reviews, terrain park, avalanche control) already describe what happens "when a structure is demolished" and wait for the hook.

## What Changes

- **Demolish** button in the details panel of every lift, slope, accommodation (apartment, hotel, chalet, guesthouse, hostel), food and drink venue, retail building, service building, ski school, ski garden and parking lot.
- **Demolition confirmation** with on-screen Confirm / Cancel that shows the refund, the lift demolition fee, the net amount, the network warnings and who is affected. A net cost follows the "cannot build without the money" rule.
- **Resale value**: the structure's recorded build value (price paid without clearing) × a resale share of 50 % when new, minus 10 points per game year of age, never below 10 %; lifts also × their condition. Lifts pay a demolition fee of 5 % of their build value, at least Tl 5,000. Slopes refund nothing. Older saves without a recorded build value use the current price-list price.
- **Network warnings** before a lift or slope demolition: slopes that would become unreachable, lifts whose top would have no slope leaving, and losing the last lift-and-slope loop.
- **Safe removal**: a lift closes its queue and lets its riders finish their ride before it disappears; a slope takes no new skiers and disappears once empty; visitors inside a building are put outside and choose again; stay guests are re-housed in another accommodation with free beds or refunded for the remaining nights; mechanics and instructors move to another base with room or are dismissed.
- **Ground stays**: flattened ground stays flat and cleared trees and rocks do not come back.
- **Move** button for every building kind and parking lot: the normal placement preview with validity checks and **Confirm / Cancel**, costing 25 % of the build value plus clearing at the new spot. The building keeps its id, name, settings, guests, staff, build date and statistics.
- **Selecting slopes and parking lots**, with a minimal details panel (if `game-play-avalanche-control` has not added the slope panel first).
- **Removal event** in the session that every system subscribes to (running costs, maintenance jobs, visitor plans, stats), and that the open changes listed above can hook into.
- **Saving**: build values, lifts and slopes still emptying, and moved positions are saved; saves without them load with fallbacks.

Out of scope: moving lifts or slopes, demolishing roads and bus stops, undo, demolition that takes game time, trees regrowing, a full network health panel, selling structures to a third party. This is beyond the MVP scope (game plan §15).

## Capabilities

### New Capabilities

- `structure-demolition`: the Demolish action for every structure kind, the confirmation, resale value and demolition fee, recorded build values, network warnings, emptying lifts and slopes, re-housing guests and staff, what happens to the ground, and saving.
- `building-relocation`: the Move action for buildings and parking lots, its preview, price, validity, what a moved building keeps, and saving.

### Modified Capabilities

- `structure-details`: selecting also covers built slopes and parking lots, with their own facts.

## Impact

- Simulation: a remove path per registry (`LiftRegistry` and each lift family, `SlopeNetwork`, `ApartmentRegistry`, `HotelRegistry`, `LodgingRegistry`, `VenueRegistry`, `RetailRegistry`, `ServiceBuildingRegistry`, `SkiSchoolRegistries`, `ParkingLotRegistry`), a `StructureRemoved` / `StructureMoved` event on `GameSession`, a `BuildValueBook` next to `BuildDateBook`, a `ResaleValue` calculator in `Simulation/Economy`, a `DemolitionImpact` check over the slope network, removal states for emptying lifts and slopes, guest re-housing in `Simulation/Accommodation`, staff re-basing in `Simulation/Maintenance` and the ski school.
- UI: Demolish / Move buttons in `UI/Details/*`, a demolition confirmation dialog, the move flow reusing each building's placement tool, slope and parking lot details contents.
- Saves: a new format version with build values, removal states and the ids freed by demolition.
- Docs: `docs/financial.md` §4 (resale share and fee) and `docs/slopes.md` §5 once implemented.

## Assumptions & open questions

- Resale share 50 % new, −10 points per game year, floor 10 %; lifts × condition. The issue asked for "50 % when new, falling over time"; `docs/financial.md` says about 10 %, which becomes the floor. Tunable data.
- Demolition fee only for lifts (5 % of build value, at least Tl 5,000). Open: should large buildings get a fee too, as `docs/financial.md` suggests?
- Build value is the price paid without clearing, recorded from now on; older saves fall back to the current price-list price.
- Slopes refund nothing and cost no fee.
- Moving costs 25 % of the build value plus clearing at the new spot, and is instant like building today.
- Mechanics of a demolished garage move to another garage with room, otherwise they are dismissed; instructors of a demolished ski school likewise. The confirmation lists this.
- Buildings disappear at once; lifts and slopes empty first.
- Open: should demolished lifts and slopes leave rubble or scars for a while?
- Open: should the player be able to sell a building to a third party instead (`docs/financial.md` open question)?
- Related: `game-play-lift-upgrades` (#66) gives a 20 % salvage credit on replacement; align it with the resale share here. `game-play-avalanche-control` also makes slopes selectable; whichever lands first provides the slope panel and the other adds its rows.
