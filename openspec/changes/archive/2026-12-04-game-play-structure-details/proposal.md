# Proposal

> GitHub issue: [#20 Structure details panel: properties, accommodation options and stars, lift speed](https://github.com/hexmasternl/mogul/issues/20)

## Why

The player can build lifts, apartments, hotels, restaurants, bars and service buildings, but once something is built there is no way to see what it is doing or to change it. Accommodation services and star ratings (`docs/accomodations.md` §4–5, §9), hotel add-ons (`hotel-catalogue`), the detachable line speed (`detachable-lift-operation`) and running costs (`game-play-economy`) all exist or are planned in the simulation, but none of them has a place in the UI. The open `game-play-lift-maintenance` change brings world selection and a details panel shell for lifts and service buildings; this change extends that panel to every structure and adds the decisions the player makes from it: which options an accommodation has (and so its stars), and how fast a detachable lift runs.

## What Changes

- **Select any structure.** With no build tool active, a click or tap on any built lift, apartment, hotel, restaurant, bar, dancing or service building selects it and opens its details panel. This extends the selection of `game-play-lift-maintenance` (lifts and service buildings) to accommodation and food and drink buildings.
- **Common facts** for every structure: name and type, build date, running cost per game hour, and revenue (today and this season; Tl 0 until visitors spend money there).
- **Lift details**: length, capacity (riders per hour at the current speed), build date, last maintenance ("3 days ago", or "Never"), condition and band, status and running cost per hour.
- **Accommodation details** (apartments and hotels): capacity (guests) and current occupation, running cost per hour, revenue, and the **star rating** (1 to 5 stars).
- **Accommodation options**: the panel lists the building's optional add-ons, each with an on/off switch, its one-off price and its running cost.
  - Hotels use their existing add-ons (Regular: swimming pool, sauna, bar, restaurant; Luxurious adds spa, massage salon, nightclub, sushi restaurant).
  - Apartments get a new list of optional add-ons on top of the services their variant always includes: ski room, playroom, laundry, grocery delivery and ski pass desk.
  - **Enabling** an option charges its price (after Confirm) and raises the running cost.
  - **Disabling** an option refunds **50 %** of its price (after Confirm) and lowers the running cost again.
- **Stars from options.** An accommodation's stars follow its variant and how many of its options are enabled: a Regular building ranges from 1 to 4 stars, a Luxurious one from 2 to 5. Only a Luxurious building with every option enabled reaches 5 stars. More stars raise the nightly value guests are willing to pay (`docs/accomodations.md` §6), which the later booking simulation uses.
- **Lift speed** for detachable chairlifts: the panel has − / + buttons that set the line speed between 1.0 m/s and the type's maximum in steps of 0.5 m/s. A higher speed raises the capacity per hour, the running cost and, slightly, the wear.
- **Food, drink and service buildings** show the common facts plus their seats or vehicles. The maintenance garage keeps its mechanics list with Hire and Dismiss from `game-play-lift-maintenance`, and its running cost now includes the mechanics' wages.
- **Saving**: build dates, enabled options and lift speeds are saved. Older saves load with an unknown build date ("Before records"), no optional add-ons enabled, and detachable lifts at their maximum speed.

Assumptions carried over from the issue:
- The issue's simple star rule (more options, more stars; all options on a luxurious building is 5 stars) replaces the full weekly quality score of `docs/accomodations.md` §5 for now. Room standard, condition, staff, location and reviews come later and will feed the same star value.
- The variant sets the star range: Regular 1–4, Luxurious 2–5. Stars = the variant's lowest star + the enabled share of options × 3, rounded down, so the top star needs every option.
- Disabling an option refunds 50 % of its price, as the issue asks. This differs from `docs/accomodations.md` §4 ("the build cost is not refunded"); the doc is updated as part of this change.
- Apartments keep the services their variant includes (`apartment-catalogue`); the issue's "options" are extra add-ons. The add-on list and all prices are provisional data taken from `docs/accomodations.md` §4.
- Occupation and revenue are shown but stay at 0 until the visitor simulation books beds and spends money; the panel says "No guests yet".
- "Advanced lifts" means detachable chairlifts only. Fixed-grip chairlifts and tow lifts keep their fixed speed in the panel.
- Running cost at speed: the type's running cost × (0.6 + 0.4 × speed ÷ max). Wear at speed: the type's wear rate × (0.85 + 0.15 × speed ÷ max). At the maximum speed (the default) both are unchanged.
- Changing speed and toggling options take effect at once; there is no build time and no off-season restriction yet.

Open questions for the team:
- Should the star rating switch to the full quality score of `docs/accomodations.md` §5 (weekly update, minimum requirements per star) when the visitor simulation lands, or keep the simple option-count rule?
- Should a disabled option keep a "closed" state (no running cost, re-enable for free) as the doc describes, instead of being removed with a 50 % refund?
- Should fixed-grip chairlifts also get a speed control? Their simulation already has a line speed setting.
- Should the ski school building get its Hire / Dismiss instructor buttons in this panel, or in a ski school follow-up?

## Capabilities

### New Capabilities

- `structure-details`: selecting any built structure, and the facts its details panel shows per kind (common facts, lift, accommodation, food and drink, service buildings), including build date and saving it.
- `accommodation-options`: the optional add-ons each apartment and hotel can have, enabling and disabling them with their price, refund and running cost, the star rating that follows from them, and saving them.
- `lift-speed-control`: setting a detachable chairlift's line speed from its details panel, and how speed changes capacity, running cost and wear.

### Modified Capabilities

None in `openspec/specs/`. The panel shell and the lift and garage contents come from `object-details-panel` in the open `game-play-lift-maintenance` change, and running costs from `running-costs` in the open `game-play-economy` change; neither is in `openspec/specs/` yet, so this change adds its requirements as new capabilities that build on them. The `apartment-catalogue` requirement "Included services by variant" stays as it is: add-ons come on top.

## Impact

- **Simulation** (`Mogul.Simulation`):
  - A build date on every built lift and building, from the game calendar.
  - An `AccommodationOptions` area: the add-on lists per design, the price table, enable / disable commands that charge or refund through the economy ledger, the running cost adjustment and the star calculation.
  - A `SetLiftSpeedCommand` for detachable lifts using the existing line speed setting, plus speed factors for the running cost and the wear rate.
  - Save snapshot entries and a `SaveFormat` bump.
- **Presentation** (`Mogul.Presentation`): selection colliders on apartment, hotel and food and drink views.
- **UI** (`Mogul.UI`): new `IDetailsContent` implementations for accommodation and food and drink, a common facts block, an options list with switches and confirm dialogs, and a speed stepper on the lift contents.
- **Docs**: `docs/accomodations.md` §4–5 (simple star rule, 50 % refund, apartment add-ons) and §9.
- **Depends on**:
  - `game-play-lift-maintenance`: selection, the details panel shell, `ConfirmDialog`, lift condition and the last service time, the garage contents.
  - `game-play-economy`: the price list, charging, refunds to the balance, running costs.
  - `game-hud-time-of-day`: the game calendar for build dates and "x days ago".
  - `assets-restaurants-and-bars` and `game-play-build-service-buildings`: the food and drink and service buildings to select.
- **Related**: `game-resort-value` consumes the stars in its Accommodation factor.
