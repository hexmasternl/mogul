# Design

## Context

See proposal.md for the motivation. The specs (`structure-details`, `accommodation-options`, `lift-speed-control`) define the behaviour; this document fixes the data, the formulas and the code shape.

Current state this change builds on:

- `game-play-lift-maintenance` (open) adds `WorldSelection` on a `Selectable` layer, the right-anchored `DetailsPanel` with `IDetailsContent`, `ConfirmDialog`, `LiftDetailsContent`, `GarageDetailsContent` and `ServiceBuildingDetailsContent`, lift condition and the mechanics' service history.
- `game-play-economy` (open) adds the price list, the ledger that charges builds, the affordability rule (`build-costs`) and hourly running costs (`running-costs`).
- `game-hud-time-of-day` (open) adds the game calendar.
- The simulation already has `HotelAddOn` flags and `AllowedAddOns` per hotel design (`Simulation/Accommodation/Hotels/HotelTypes.cs`), and a line speed setting on the cable drive (`Simulation/Lifts/Cable/CableDrive.cs`) that `detachable-lift-operation` "Line speed setting" covers.
- Apartments have fixed included services per variant (`apartment-catalogue`).

## Goals / Non-Goals

**Goals:**
- One panel shell, one content type per structure kind, with a shared common facts block.
- Options, stars and lift speed as simulation state changed only through session commands, so they are deterministic, saved and testable without UI.

**Non-Goals:**
- The full quality score of `docs/accomodations.md` §5 (room standard, condition, staff, location, reviews, minimum requirements, weekly update).
- Bookings, occupancy and revenue calculation. The panel reads them from a provider that returns 0 until the visitor simulation exists.
- Room prices per period, renovation, expansion, demolition, staff per service.
- Speed controls for fixed-grip chairlifts and tow lifts.
- Hiring instructors at the ski school (left to the ski school follow-up, which can add an `IDetailsContent` on this shell).

## Decisions

### 1. Selection extends the existing raycast

Apartment, hotel and food and drink views get colliders on the `Selectable` layer, and `WorldSelection` maps the hit to a `StructureRef` (kind + id). The tap/drag rule and "off while a build tool is active" stay as they are in `game-play-lift-maintenance`.

*Alternative:* a separate selection system per building kind. Rejected: one rule for tap versus drag is what keeps touch behaviour consistent.

### 2. Common facts block

`StructureFactsBlock` (UXML) shows name, type, build date, running cost per hour and revenue today and this season. It reads a read-only `IStructureFacts` view built by `StructureFactsQuery` in the simulation, which takes:

- **Build date** from a `BuiltOn` game date stored on every lift and building record when its build command runs. `null` (older saves) shows "Before records".
- **Running cost** from the economy's running-cost source for that structure, so option costs, speed factors and wages are already included.
- **Revenue** from an `IRevenueSource` that returns 0 today. Visitor spending will implement it later.

Each kind's content (`LiftDetailsContent`, `AccommodationDetailsContent`, `FoodAndDrinkDetailsContent`, `GarageDetailsContent`, `ServiceBuildingDetailsContent`) puts the block at the top and adds its own section. Contents poll their view model each visible frame, like the lift-maintenance contents.

### 3. Lift facts

- **Length**: the line length from `LiftGeometry`.
- **Capacity**: the catalogue's capacity at the current set speed (detachable) or the type's fixed capacity.
- **Last maintenance**: the game time of the last completed service or repair, recorded by the maintenance system when a mechanic restores a lift. Shown as whole days when 1 day or more, otherwise whole hours, otherwise "Just now"; "Never" when no service happened.

### 4. Accommodation options

**Data.** An `AccommodationOptionTable` (tunable data, like the price list) gives each option a price and a running cost per day; the hourly cost is the daily cost ÷ 24. Starting values from `docs/accomodations.md` §4 where the doc has them, the rest provisional:

| Option | Applies to | Price | Running cost / day |
| --- | --- | --- | --- |
| Swimming pool | Hotel | Tl 900,000 | Tl 700 |
| Sauna | Hotel | Tl 60,000 | Tl 120 |
| Bar | Hotel | Tl 80,000 | Tl 250 |
| Restaurant | Hotel | Tl 250,000 | Tl 600 |
| Spa | Luxurious hotel | Tl 350,000 | Tl 500 |
| Massage salon | Luxurious hotel | Tl 150,000 | Tl 300 |
| Nightclub | Luxurious hotel | Tl 300,000 | Tl 450 |
| Sushi restaurant | Luxurious hotel | Tl 280,000 | Tl 650 |
| Ski room | Apartment | Tl 40,000 | Tl 30 |
| Playroom | Apartment | Tl 25,000 | Tl 20 |
| Laundry | Apartment | Tl 20,000 | Tl 30 |
| Grocery delivery | Apartment | Tl 10,000 | Tl 60 |
| Ski pass desk | Apartment | Tl 10,000 | Tl 140 |

Hotel option prices do not scale with hotel size yet. That is a known balancing gap (`docs/accomodations.md` §2 already notes the large hotels need balancing).

**State.** `AccommodationOptions` per building: a flags value (`HotelAddOn` for hotels, a new `ApartmentAddOn` for apartments) and the price paid per enabled option, so the refund is 50 % of what was actually paid even if the table changes later.

**Commands.** `EnableOptionCommand(buildingId, option)` checks the option is allowed, then charges the price through the economy ledger using the same affordability check as builds; refused when unaffordable. `DisableOptionCommand(buildingId, option)` credits 50 % of the paid price (rounded down to whole Taler). Both raise `AccommodationChanged`, which the running-cost source and `game-resort-value`'s "resort changed" signal listen to.

**Stars.** `StarRating.For(variant, enabledCount, optionCount)` = lowest star (Regular 1, Luxurious 2) + ⌊3 × enabled ÷ count⌋. It also returns the number of further options the next star needs. Stars are computed on demand, not stored, so loading can never disagree with the options.

**Nightly value.** `NightlyValue.For(kind, stars)` looks up `docs/accomodations.md` §6: the hotel double-room column divided by 2 per guest for hotels, the apartment-for-4 column divided by 4 for apartments. This is the hook the booking simulation will use; nothing consumes it yet besides the panel and the resort value's accommodation factor.

*Alternative:* the full quality score from the doc. Rejected for now: most of its inputs (staff, reviews, condition of buildings, location) do not exist, and the issue asks for the simple rule.

### 5. Confirm dialogs for options

The switch does not flip on tap. It opens `ConfirmDialog` with the option name and either "Price Tl X" (enable) or "Refund Tl Y" (disable). Only Confirm sends the command; the switch then follows the state. When unaffordable, Confirm is disabled with the same reason text the build step bars use.

### 6. Lift speed

`SetLiftSpeedCommand(liftId, speed)` clamps to [1.0, type max] and snaps to 0.5 m/s, then sets the existing line speed setting, so the smooth change, chair swing and station speed of `detachable-lift-operation` apply unchanged. The panel's − / + stepper sends the current setting ± 0.5.

- **Running cost factor** `0.6 + 0.4 × s ÷ max`, applied by the running-cost source for detachable lifts.
- **Wear factor** `0.85 + 0.15 × s ÷ max`, applied by the maintenance wear tick. It uses the set speed, not the momentary cable speed, so the result does not depend on how long the ramp takes.

Both factors are 1 at the maximum, so existing tests of `game-play-economy` and `game-play-lift-maintenance` with default lifts keep passing.

### 7. Saving

`SaveSnapshot` gains:

- `BuiltOn` (nullable game date) on every lift and building snapshot.
- `AccommodationOptionsSnapshot` per apartment and hotel (flags, paid price per option).
- The set line speed per detachable lift, if the existing lift snapshot does not already hold it.

`SaveFormat.Current` goes up by one. Older saves get `BuiltOn = null`, no options and the maximum speed.

## Risks / Trade-offs

- [Depends on three open changes.] → Apply after `game-play-lift-maintenance` and `game-play-economy`. If the calendar is not in yet, record the build date as game seconds and format it once the calendar lands.
- [50 % refund lets the player toggle options to move money around.] → Each round trip loses half the price, so it never gains money.
- [Simple star rule may conflict with the doc's quality score later.] → Stars sit behind `StarRating`, so the formula can be swapped without touching the UI or saves. Open question in the proposal.
- [Hotel option prices ignore hotel size.] → Data only; balancing pass later.
- [The panel grows long for a Luxurious hotel (8 options plus facts).] → The content area scrolls; `HudLayoutTests` cover the panel at 1280×720 at the largest UI scale.
