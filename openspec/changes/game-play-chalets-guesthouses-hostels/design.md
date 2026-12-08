# Design

## Context

See proposal.md (Why). What is on `development` today:

- **Apartments:** `Mogul.Simulation.Accommodation.Apartments` holds `ApartmentCatalogue` (8 designs, ids `apartment.<size>.<variant>`), `ApartmentPlacement` (15°, 3 m, poles, overlap, trees), `ApartmentRegistry` and `BuildApartmentCommand`. `ApartmentBuildTool` (+ `.Input`) and `ApartmentDesignPicker` in `UI/Build/Apartment` are started by the build menu's **Accommodation** category.
- **Hotels:** catalogue, layout, placement and registry exist (valley only, 5°, 1.5 m), but there is no hotel build tool.
- **Options and stars:** `AccommodationOption` / `AccommodationOptionTable` (price, running cost per day, ÷ 24 per hour), `AccommodationOptions` (per-building flags), `StarRating.For(luxurious, enabled, count)` and `NightlyValue.PerGuest(hotel, stars)`; `GameSession.Accommodation` maps a `StructureRef` (`StructureKind.Apartment` / `Hotel`) to its options and stars.
- **Prices:** `DefaultPrices` keyed by catalogue id; `running-costs` books per game hour.
- **Visitors:** `VisitorWorld.Accommodations` is a list of `VisitorHome` (kind, id, position, capacity, nightly value, name). `VisitorSystem.Generator` draws stay candidates per home, checks price, books income and refusals. `VisitorGroup` has no budget.
- **Resort value:** `AccommodationProvider` builds a `BedSupply(regular, luxurious)` from apartments (and, after `game-visitor-park-evaluation`, hotels) and compares it with the budget shares of the stay demand.
- **Saving:** `SaveSnapshot`, `SaveFormat.Current = 12` (other open changes also bump it; take the next free number when applying), and the `[NotSaved]` reflection test.

## Goals / Non-Goals

**Goals:**
- Add the three types with as little new machinery as possible, by reusing the apartment placement, build tool, options, pricing and visitor flow.
- Make "each type attracts its own segment" concrete and testable: a budget per stay group and per-type bed classes in the resort value.

**Non-Goals:** the full §5 quality score and per-type requirement lists, room mixes, room standards, staff, renovations, letting a chalet whole to one party, a hotel build tool, research locks (they come from `game-play-research-panel` / `game-research-tree`), spending by budget (shops, food), mountain huts, campsites and aparthotels.

## Decisions

### 1. One `Lodging` family instead of three new kinds

`Mogul.Simulation.Accommodation.Lodging` gets `LodgingType { Chalet, Guesthouse, Hostel }`, `LodgingSize { Small, Medium, Large }`, `LodgingDesign` (id, type, size, guests, units, footprint, levels, included services, allowed regions, budget mix), `LodgingCatalogue`, `LodgingPlacement`, `LodgingRegistry` and `BuildLodgingCommand`, with one new `StructureKind.Lodging`. The three types differ only in data, so one registry, one save list and one selection kind keep the code small.

*Alternative:* three kinds (`Chalet`, `Guesthouse`, `Hostel`). Rejected: triples registries, save code and switch cases for no behavioural gain.

### 2. Placement reuses the apartment check

`LodgingPlacement` calls the shared slope/pole/tree logic of `ApartmentPlacement` (extract it into a shared helper if needed, without changing apartment results) and adds the region rule "outside the valley" for valley-only types, using the same valley region test as `HotelPlacement`. Overlap is checked against all built accommodation, venues and service buildings through the existing structure footprint query, so apartments also see lodging as "space taken". Reason order: outside the map, outside the valley, too steep, too uneven, space taken.

### 3. One accommodation picker

`ApartmentDesignPicker` becomes `AccommodationPicker`: a scrolling list with section headings Apartments, Chalets, Guesthouses, Hostels and the existing card template plus a "where it may stand" line for lodging. `ApartmentBuildTool` keeps its state machine and input handling but works on an `IAccommodationDesign` (footprint, name, type noun, placement check, build command), so apartments and lodging share preview, rotation, tree marks and keyboard rules. The step bar texts use the type noun ("Place the chalet", "Good spot for the hostel."). The overlap text becomes "Space taken by another building." for all designs. Hotels stay out of the picker until a hotel build tool exists.

### 4. Stars, options and nightly value per type

`StarRating.For(lowest, top, enabled, count)` replaces the `luxurious` flag (the old overload stays as a wrapper: Regular 1–4, Luxurious 2–5), so a hostel can stop at 3. `AccommodationOption` gains HotTub, PrivateChef, HalfBoard, PetFriendly, ApreSkiBar (Sauna, Bar, SkiRoom, Laundry, GroceryDelivery already exist); `AccommodationOptionTable` adds per-type option lists. The option flags are per building, so a guesthouse's Sauna and a hotel's Sauna share an enum value but are stored separately. Check that the flag word still fits the new enum values; widen it to `ulong` if needed and keep the save layout readable for older saves.

`NightlyValue` becomes a lookup by value table: hotel double ÷ 2 (hotels, guesthouses), apartment for 4 ÷ 4, chalet for 8 ÷ 8, hostel bed. Values per guest are in the `lodging-guests` spec; out-of-range stars clamp to the type's range.

### 5. Budgets

`VisitorBudget` (already in `ResortValue`) moves to a shared place (or is referenced from `Visitors`). `VisitorHome` gets a `BudgetMix` (four shares). `StayCandidate` draws the budget from the home's mix with `_generatorRandom` after the price check, so the existing random sequence before the price check is unchanged; `VisitorGroup.Budget` is saved. Apartment and hotel mixes: Regular economy/standard 50/50, Luxurious premium/luxury 50/50, matching how `AccommodationProvider` already classes their beds. Groups loaded from an older save get a budget from a hash of their group id over their home's mix (deterministic, no draw from the live random source).

The price check stays the same for every budget: in this change the budget decides *who* stays, not *whether* they accept. Budget-driven willingness to pay and spending are later work.

### 6. Resort value

The session bed source adds lodging capacity: hostel and guesthouse beds to `Regular`, chalet beds to `Luxurious`. If `game-visitor-park-evaluation` lands first, add lodging to its session bed source; if this change lands first, that change adds hotels next to the lodging beds. Whether chalets count as a "luxurious accommodation feature" for that change's availability rule follows from whatever feature list exists then.

### 7. Models

Built like the apartment models (Blender, shared palette atlas, snow-collecting roof material, LOD0/LOD1/impostor, the four snow-level variants driven by `BuildingSnowPresenter`). One prefab per design, registered by id the same way apartment prefabs are. Footprints and pole layout come from the catalogue, so the view never decides placement.

### 8. Saving

`SaveSnapshot` gets a lodging list (id, design id, position, rotation, floor height, build date) and the group budget. Options, prices and refusals already save per `StructureRef`, so they work once `StructureKind.Lodging` exists. `SaveFormat.Current` goes up by one; older saves load with no lodging and with group budgets derived as in §5.

## Risks / Trade-offs

- **Bigger buildings on apartment slope rules:** a Large hostel (24 m) fails "too uneven" on most slopes over ~7°. Acceptable: it is valley only, and the valley is gentle.
- **Chalets let per bed:** several groups can share one chalet, which is unlike real chalets. Kept for simplicity; noted as an open question.
- **Option enum growth:** new option values may change the option flag word; covered by the save round-trip and older-save tests.
- **Parallel changes bump `SaveFormat.Current`:** take the next free number when applying and rebase the version test.
- **Research locks:** if `game-play-research-panel` lands first, its locked-card mechanism should be applied to the accommodation picker cards; nothing here starts locked.

## Open Questions

- Should a chalet host only one party at a time (whole-house letting)? Assumed no for now.
- Once research exists, should the chalet be a Hospitality research item while guesthouse and hostel join the start set (`docs/accomodations.md` §2)? Assumed all available from the start here.
- Balancing of footprints, prices, option costs and the budget mixes (first values in the specs).
