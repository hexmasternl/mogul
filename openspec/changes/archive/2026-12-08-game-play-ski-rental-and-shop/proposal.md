# Proposal

> GitHub issue: [#49 [Game] - Ski rental and sports shop: retail buildings, gear rental and shop income](https://github.com/hexmasternl/mogul/issues/49)

## Why

Game plan §8 lists a ski rental under Services and shops under Leisure, and §10 counts rentals and shops as income, but the resort has no retail at all. Visitors already carry a `Rental` flag (about half of the beginners) and wear rental clothing, yet nothing charges them for gear, and the resort value's Services checklist keeps an empty slot for rental. Adding a ski rental and a sports shop gives the player a second, smaller income stream next to lift passes and accommodation, a reason to place buildings near the ski school and the base stations, and a visible line at the rental on busy mornings.

## What Changes

- **Four retail designs** in a new retail catalogue, with stable ids, footprints, allowed regions and price-list entries: *Ski rental* (village, valley only), *Slope-side rental* (smaller, anywhere on the map), *Sports shop* (village, valley only) and *Slope-side shop* (smaller, anywhere).
- **Placement** through the existing Services picker and the same preview, rotate, validity, tree-marking and Place/Cancel flow as the service buildings, on the service-building flatness rules (8°, 1.5 m). Retail buildings and other buildings keep clear of each other.
- **Models** in the alpine style from the shared palette atlas, told apart from the default camera distance (ski rack and rental sign; shop window and shop sign), with LODs and the building snow levels.
- **Renting:** on their first skiing day a rental visitor walks to the nearest ski rental before going to a lift, lines up when it is busy, and pays the resort-wide rental price per day for the remaining days of their stay (day visitors one day). Each design serves a fixed number of visitors per game hour. A visitor whose limit is below the price, or who has waited 30 game minutes, goes without (a refusal) and skis anyway; without any rental, rental visitors go straight to the lifts.
- **Rental price:** one resort-wide price per day, Tl 0–999, default Tl 25, set in a ski rental's details panel with − / + and a field.
- **Shopping:** after skiing, some stay guests (in the evening) and day visitors (before they leave) visit the nearest open sports shop for a while; a visit may end in a sale, of which the resort keeps a 25 % margin. A full shop turns visitors away.
- **Income:** rental and shop income are booked to the balance and kept as their own categories, today and this season, next to accommodation and lift passes.
- **Resort value:** beginners' and novices' Services checklist gains a rental item: 100 with a ski rental within 300 m of a ski school or ski garden (any rental when there is neither), 50 with a rental elsewhere, 0 without.
- **Details panels** for ski rentals and sports shops.
- **Saving** of retail buildings, the rental price, rented gear, rental lines and retail income; older saves load without retail.
- **Docs:** `docs/financial.md` (rental and shop numbers in the current game), `docs/resort-value.md` (rental item), `docs/game-plan.md` §8 (retail paragraph).

Out of scope: rental desks inside hotels (accommodation services), rental stock wear and gear condition, per-item or per-period prices, ski vs. board vs. helmet choices, shop stock, staff and wages, research unlocks, a visitor mood model, and a separate Leisure build category.

## Assumptions & open questions

Carried over from the issue:

- "Two building designs (valley and base-station variants)" is read as two designs per kind, four in total: a larger village design limited to the valley and a smaller slope-side design allowed anywhere on the map. Open: should slope-side designs be required to stand near a lift base station?
- Who rents stays as today: about half of the beginners (`Rental` flag). Stay guests rent once for their whole stay and pay price × remaining days at pickup; day visitors pay one day.
- One resort-wide rental price, default Tl 25 per day. A visitor accepts it up to a rental value of Tl 30 × their own tolerance (0.85–1.25), like the accommodation price rule. The shop has no player-set price: sales are drawn per visit and the resort keeps a 25 % margin.
- Visitors without rental gear (none built, refused or waited too long) still ski. Because visitors have no mood yet, "beginners are less satisfied" works through the Services factor of the resort value (and through it reputation and arrivals).
- "Near the ski school" is 300 m straight-line from a ski school or ski garden.
- Provisional numbers, to tune: footprints, service rates (village rental 90 visitors per game hour, slope-side 45), shop capacities (village 20, slope-side 8 shoppers), shopping chance (stay guests 30 % per evening, day visitors 15 %), sale values (Tl 10–80), build and running costs.
- Open: should the sports shop move to a Leisure category once leisure buildings (#52) exist?

## Capabilities

### New Capabilities

- `retail-catalogue`: the four retail designs: ids, names, kinds, footprints, allowed regions, service rates and shop capacities, and their prices in the price list.
- `retail-placement`: where a retail building may stand and how it sits on the ground, how it is built through the Services picker, and how it is saved.
- `retail-models`: how retail buildings look: one model per design at real scale, recognisable features, palette, LODs and snow levels.
- `ski-rental`: renting gear: who rents, choosing a rental, the line and service rate, the rental price and its accept rule, payment, going without, rental income and saving.
- `sports-shop`: shop visits after skiing, capacity, sales and margin, shop income and saving.

### Modified Capabilities

- `resort-value`: the Services checklist gains the rental item for beginner and novice segments.
- `object-details-panel`: new details panels for ski rentals and sports shops.

## Impact

- Simulation: a new `Simulation/Retail` area (catalogue, registry, placement), `Simulation/Visitors` (rental visit before skiing, rental line, shop visit after skiing, `VisitorIncome` categories, rental price), `Simulation/Economy/DefaultPrices` (four entries), `Simulation/Economy/ResortValue/ServiceFactorProviders` (per-skill rental item), placement overlap checks of apartments, hotels, service buildings, ski school items and food venues.
- Presentation/UI: retail prefabs and models under `Content/`, the Services picker cards, the placement preview, details panel content, the rental line drawn at the entrance.
- Save format: version bump for retail buildings, rental price, rented-until day, rental lines and retail income.
- Docs: `docs/financial.md`, `docs/resort-value.md`, `docs/game-plan.md` §8.
- Related: #46 finance panel (its proposed `game-play-finance-panel` change has a Rentals income category but no Shops category; whichever lands later books rental income as Rentals and shop income as Other income, or adds a Shops category), #52 leisure buildings, #60 inspect a visitor (can show the visitor's rented gear), #50 parking and shuttle (day visitors' route past shops).
