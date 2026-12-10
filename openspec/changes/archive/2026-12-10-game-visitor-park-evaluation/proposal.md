# Proposal

## Why

Visitors judge the resort with the resort value (`resort-value` spec, `docs/resort-value.md`), which drives the reputation and through it how many and which visitors come. The game plan (§5, §6, §8, §11) makes most lift types and buildings unlock later, through progression or research the player pays for. The valuation does not know this: a factor is either "available" because its game system exists or not, and inside a factor the formulas assume that every item is attainable. Once research locks things, a starting resort would be marked down for what the player cannot build yet: drag-lift comfort compared with detachable chairs, no luxurious beds when no luxurious accommodation can be built, a services checklist that counts first aid or parking before they are unlocked. That costs reputation and visitors for things outside the player's control.

The valuation also lags the game the other way. The live calculation registers only Lift service, Accommodation (apartments only) and Services. Slopes, hotels and restaurants and bars can all be built, but they are never valued, so building them does not change how many visitors come.

Visitors should judge the resort on what the player could have built: everything that is available or invented, and nothing else.

## What Changes

- **Feature availability (new):** each game keeps which buildable features are available: every lift type, apartment and hotel variants, each kind of food and drink venue, the ski school, each service building, the parking lot and slopes. A feature is available or locked; it can become available during play (the hook for research and progression). Until research exists, every feature that can be built today is available from the start, so nothing is locked in play yet.
- **Factors follow the available features:** a factor is valued only when its game system exists *and* at least one feature that feeds it is available. A factor with nothing available is "not available yet": it does not score 0 and is left out of every weighting, as today.
- **Within a factor, only attainable items count:**
  - Lift comfort is measured against the most comfortable *available* lift type, so a resort that can only build drag lifts gets full comfort marks for them. This applies to Lift service and to Value for money.
  - Accommodation's budget match only expects luxurious beds when a luxurious accommodation feature is available; otherwise every bed fits every budget.
  - The Services checklist only contains items whose feature is available (ski school, first aid, parking lot, rental later).
  - Food & drink's mountain-seat bonus is only required when a venue that can stand on the mountain is available.
- **Everything that can be built is valued:** the live calculation also values slopes (Terrain and Value for money), hotels (Accommodation beds) and food and drink venues (Food & drink seats). Piste quality and Snow conditions stay "not available yet" until grooming, surfaces and the conditions score exist.
- **Reasons and explanations** name only available features; the game never asks the player to build something that is locked.
- **Recalculation** also happens when a feature becomes available.
- **Docs:** `docs/resort-value.md` §3 and §9 (worked examples) are updated.

**Player-visible effect:** a resort with lifts but no slopes is now capped by the Terrain essential (value at most 15, "Poor"); a resort with slopes, hotels and venues gets credit for them.

Out of scope: the research tree and any way to unlock features in play, locking build-menu tiles, saving which features are available (it cannot change yet), the real starting set from game plan §5 (drag lifts only), area unlocks, and changes to segments, weights, reputation or the arrival formulas.

## Capabilities

### New Capabilities

- `feature-availability`: which buildable features (lift types, accommodation, food and drink venues, services, slopes) are available in a game, the starting set, making a feature available, and the change signal other systems react to.

### Modified Capabilities

- `resort-value`: "Factors not available yet" now also depends on the available features; new requirements for valuing only attainable items within a factor (lift comfort, budget match, services checklist, mountain seats), for valuing every buildable system (slopes, hotels, venues), for reasons that name only available features, and for recalculating when a feature becomes available.

## Impact

- **Code:** new `Mogul.Simulation.Progression` (or similar) feature catalogue and per-game `FeatureAvailability` on `GameSession`; `ResortValueService` registers all providers and passes availability to them; `LiftRegistrySupply`/`LiftServiceProvider`/`ValueForMoneyProvider` (relative comfort), `AccommodationProvider` and a session bed source with hotels, `ServicesProvider`/`SessionServiceSource` (checklist from availability, parking lots), `FoodAndDrinkProvider` with a session seat source over `VenueRegistry`, a session piste source over `SlopeNetwork`, and `ResortValueCalculator` reasons.
- **Balance:** the live resort value changes noticeably (Terrain becomes an essential in play; hotels raise the peak demand D through beds). The visitor generator reads the same contracts (reputation factor, segment arrival weights), so arrivals follow.
- **Saving:** none. Availability is the starting set until research can change it; the change that adds research also saves it.
- **Tests:** edit-mode tests for the catalogue and the provider rules; existing resort-value tests and the worked examples updated; a play-mode check that a built slope, hotel and venue change the resort value.
- **Related changes:** `game-play-visitor-spawning` adds parking lots (`ServiceBuildingKind.ParkingLot`); if it is not merged first, the parking checklist item stays out until it is.

## Assumptions & open questions

- **Assumption:** this change introduces the availability model and makes the valuation use it, but does not lock anything in play: every feature that can be built today starts available. The research change sets the real starting set (game plan §5: only small drag lifts) and locks build-menu tiles.
- **Assumption:** expectations and weights per segment stay as they are; only what a factor measures is limited to available features.
- **Assumption:** Piste quality and Snow conditions stay unavailable until their systems exist; slopes are counted as open.
- **Open question:** should a locked feature show in the resort value panel (for example "Unlock detachable chairs to raise comfort") as a hint towards research? Left for the research change.
