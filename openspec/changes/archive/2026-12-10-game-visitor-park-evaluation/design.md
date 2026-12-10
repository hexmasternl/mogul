# Design

## Context

See proposal.md (Why). The relevant current state:

- `ResortValueCalculator` keeps one `IResortFactorProvider` per factor; a factor is available when its provider is registered and reports `IsAvailable` (today: its source is not null). `SegmentAppealCalculator` already leaves unavailable factors out and renormalises the weights.
- `ResortValueService.Calculator` registers only `LiftServiceProvider`, `AccommodationProvider` (over `ApartmentBedSource`) and `ServicesProvider` (over `SessionServiceSource`). Terrain, Piste quality, Snow conditions, Value for money and Food & drink have providers and tests but no session source: `IPisteSource` and `ISeatSource` have no implementation over `SlopeNetwork` or `VenueRegistry`, and `HotelRegistry` is not read for beds.
- The service detects changes through `MarkResortChanged` and a per-step resort `Signature()` (lifts, beds, ski schools, service buildings, day-pass price).
- Comfort constants live in `ResortValueTuning` (`ComfortDrag` 0.6, `ComfortFixedChair` 0.8, `ComfortDetachable` 1.0); `LiftComfortBase` 0.8 is the floor of the comfort multiplier in Lift service and Value for money.
- There is no unlock or research concept in the simulation. The build menu shows "Coming soon" for categories without a registered tool (`BuildToolRegistry`), and the service picker has per-card lock captions; neither is a feature-availability model.

## Goals / Non-Goals

**Goals:**
- One per-game source of truth for which features are available, that research and area unlocks can later write to.
- Every resort-value provider asks it, so "available" means "the system exists and something that feeds it can be built".
- The live calculation values every buildable system.

**Non-Goals:**
- Reading availability in the build menu, the service picker or any placement tool (the research change does that).
- Saving availability, migration of save formats.
- Changing segment shares, weights, expectations, the appeal formula or the reputation.

## Decisions

### 1. A feature catalogue keyed by stable string ids

`Mogul.Simulation.Progression.FeatureCatalogue` lists `FeatureDefinition { Id, Name, Group }` with groups Lifts, Accommodation, FoodAndDrink, Services, Terrain. Ids: `lift.button`, `lift.tbar`, `lift.fixed-chair`, `lift.detachable`, `accommodation.apartment.regular`, `accommodation.apartment.luxurious`, `accommodation.hotel.regular`, `accommodation.hotel.luxurious`, `food.restaurant`, `food.bar`, `food.dancing`, `service.ski-school`, `service.maintenance-garage`, `service.rescue-station`, `service.medical-centre`, `service.parking-lot`, `terrain.slopes`. A static `Features` class exposes them as constants so call sites never spell ids by hand.

Food and drink features are per venue kind (restaurant, bar, dancing) rather than per design: research will unlock categories, and the mountain-seat rule needs to know whether any *mountain-class design* of an available kind exists, which the venue catalogue answers.

- *Alternative:* an enum. Rejected: research items, areas and future content add features often, and string ids survive in save files without renumbering once availability is saved.
- *Alternative:* per design id (all 11 venue designs, every lift design). Rejected for now: too fine for the valuation, and research in the game plan unlocks types, not individual models. The catalogue can grow per-design entries later.

### 2. `FeatureAvailability` on `GameSession`

A small class holding a `HashSet<string>` of available ids, built from a starting set (`FeatureStartingSet`, default = every catalogue feature). API: `IsAvailable(id)`, `AnyAvailable(group)` / `AnyAvailable(params string[] ids)`, `MakeAvailable(id)` (no-op when already available; throws for an unknown id), and `event Action<string> Changed`. It never removes a feature. It is marked `[NotSaved]` with a reason pointing at the research change; a loaded game rebuilds it from the starting set, which today equals the new-game state.

`GameSession` subscribes `Changed` to `ResortValue.MarkResortChanged()`, so a recompute happens on the next step (debounced like every other change).

- *Alternative:* put availability inside the resort-value code. Rejected: build tools, the research tree and tutorials will need the same answer.

### 3. Providers receive availability; the calculator stays unchanged

Each provider gets an `IFeatureAvailability` (read-only interface) in its constructor, and `IsAvailable` becomes `source exists && availability.AnyAvailable(<its features>)`:

| Factor | Feeding features |
|---|---|
| Terrain | `terrain.slopes` |
| Lift service | any `lift.*` |
| Piste quality, Snow conditions | not registered in the live game (systems missing) |
| Food & drink | any `food.*` |
| Accommodation | any `accommodation.*` |
| Services | ski school, rescue station, medical centre, parking lot |
| Value for money | `terrain.slopes` and any `lift.*` |

Because `ResortValueCalculator.Compute` already reads `IsAvailable` per computation, nothing in the calculator or `SegmentAppealCalculator` changes. Test doubles get an `AllAvailable` default so existing tests keep their meaning.

### 4. Relative comfort

`LiftComfort.Best(tuning, availability)` returns the highest comfort among the available lift types (drag 0.6 for Button/T-bar, 0.8 fixed chair, 1.0 detachable; gondola later). `LiftRegistrySupply` keeps returning the absolute capacity-weighted comfort; `LiftServiceProvider` and `ValueForMoneyProvider` compute `relative = min(1, comfort ÷ best)` before applying `LiftComfortBase + (1 − LiftComfortBase) × relative`. Keeping the supply absolute lets the panel still say "drag lifts" in its explanation.

- *Alternative:* rescale the comfort constants per game. Rejected: it hides the rule in tuning data and changes the meaning of the explanation text.

### 5. Budget match without a luxurious class

`AccommodationProvider` asks whether any luxurious accommodation feature is available. If not, the class split is dropped: budget match = 100 × min(1, all beds ÷ stay demand) for every budget, which equals the regular match with class share 1. The 0.6 / 0.4 split, the ratio curve and the premium/luxury expectation offsets are unchanged.

### 6. Session sources for the missing systems

- `SessionBedSource` replaces `ApartmentBedSource`: apartments as today plus hotels, `rooms × BuiltHotel.GuestsPerRoom` guests, luxurious when the hotel design's variant is `Luxurious`. The peak demand D reads the same source, so hotels raise D (intended, per resort-value.md §3).
- `SessionSeatSource` over `VenueRegistry`: seats = indoor + terrace places of each built venue; mountain seats = those of `VenuePlacementClass.Mountain` designs.
- `SessionPisteSource` over `SlopeNetwork`: one `PisteInfo` per slope with its length and colour, open, groomed corduroy and the default conditions; Piste quality and Snow conditions are not registered, so the surface and conditions defaults never reach a score.
- `ResortValueService.Signature()` also hashes slope count and total length, hotel rooms and venue seats, so every build path is caught without new events.

### 7. Services checklist and mountain bonus

`ServiceChecklist` gets `SkiSchoolExists`, `FirstAidExists` and the existing `ParkingExists`/`RentalExists`, now filled from availability (first aid = rescue station or medical centre available) instead of being hard-wired. `SessionServiceSource` counts built parking lots' spaces when `ServiceBuildingKind.ParkingLot` exists (`game-play-visitor-spawning`). A checklist with zero items makes `ServicesProvider.IsAvailable` false.

`FoodAndDrinkProvider` grants the mountain bonus to any resort with seats when no venue kind that has a mountain-class design is available.

### 8. Reasons and explanations

Reason texts in `ResortValueCalculator` take their item list from the provider: `ServicesProvider` exposes the names of its available-but-missing items, and the Services reason becomes "Missing services for {skill} ({items})". `Describe()` texts in every provider list only available items (for example, no "medical centre or rescue station" hint when both are locked). Lift service's text no longer suggests faster lifts when no more comfortable lift type is available.

## Risks / Trade-offs

- [Terrain becomes an essential in play: resorts built in existing saves without slopes drop to "Poor" and reputation falls] → Intended by the design (resort-value.md §4); the reputation falls gradually and recovers once a slope is built. Mention it in the PR.
- [Hotels raise D, so Lift service and Food & drink need more capacity than before] → Matches the documented formula; covered by an updated worked example.
- [Default starting set = everything, so the relative-comfort and budget-match rules have no visible effect yet] → Covered by edit-mode tests with restricted starting sets; the research change turns them on.
- [Availability not saved] → Safe while nothing can unlock in play; the field carries a `[NotSaved]` reason so the save-coverage test points the research change at it.
- [Conflicts with `game-play-visitor-spawning`, which also touches `ServiceChecklist` parking] → Apply after it is merged; if not, leave parking out of the checklist (task 3.4 notes this).

## Migration Plan

No save format change. Loading an older save rebuilds the availability from the starting set and recomputes the resort value; the reputation then moves towards the new value at its normal nightly rate. Rollback is reverting the PR.

## Open Questions

- Should the comfort of a gondola or cable car (1.0) be part of `LiftComfort.Best` once those lifts exist? It will be, by adding their features; no change to this design.
