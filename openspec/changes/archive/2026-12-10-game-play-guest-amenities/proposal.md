# Proposal

> GitHub issue: [#73 [Game] - Guest amenities: lift pass offices with queues, lockers and toilets with a comfort need](https://github.com/hexmasternl/mogul/issues/73)

## Why

Visitors pay for their lift passes the moment they arrive, there is nowhere passes are sold, and visitors have no needs beyond skiing. Game plan §8 lists the lift pass office and lockers as services, `docs/financial.md` §4–§7 and `docs/simulator.md` §9 already price a ticket office and put the pass decision "at the ticket office", and §9 of the game plan makes comfort and queues part of guest satisfaction. Small amenities give the player a reason to plan the base area around each lift: too few pass offices means morning queues, no toilets near the slopes means visitors cut their day short.

## What Changes

- **Amenity catalogue (new):** three amenities with stable ids: `amenity.pass-office` Lift pass office (10 × 8 m, serves 120 visitors per game hour), `amenity.lockers` Locker room (8 × 6 m, 80 lockers) and `amenity.toilets` Toilet block (6 × 4 m, 6 at once). Provisional prices: Tl 80,000 / Tl 8 per hour, Tl 60,000 / Tl 4 per hour, Tl 40,000 / Tl 5 per hour. Available from the start.
- **Placement:** anywhere on the map, with the slope-side retail rules (max 8°, 1.5 m relief, level on a plinth, no overlap with other buildings either way, trees under the footprint removed). Three cards in the Services picker after the retail cards, placed with the service build tool flow (preview, Rotate left / Rotate right, validity, price, **Place / Back / Cancel**).
- **Models:** one simple alpine-style model per amenity from the shared palette, with the four snow levels.
- **Pass sales at sales points (BREAKING for `lift-pass-sales`):** visitors no longer pay on arrival. A visitor without a pass for today buys it before their first lift at a **sales point**: a built pass office (120 per hour) or the small ticket window every lift's base station has (30 per hour). They pick the lowest walking time plus expected wait, stand in a line, and give up after 45 game minutes or at 16:00 (day visitors go home, stay guests skip skiing that day). Stay guests buy the cheapest combination for the ski days left in their stay, today included, at the price of the moment of purchase. A Warning "Long queue for lift passes" with Show me fires when a sales point's wait passes 20 minutes.
- **Comfort need and toilets (new):** visitors out skiing have a comfort value that falls 9–15 points per game hour. Below 35 they visit the nearest toilet (toilet block, or a food and drink venue with 4 places) within 300 m at their next lift top or slope end, and comfort returns to 100. At 0 with no toilet reached they end their ski day and go home.
- **Lockers (new):** day visitors, and stay guests living more than 300 m from the nearest lift base, rent a locker when a locker room with a free locker stands within 200 m of the lift they set out for. One resort-wide locker price per day (default Tl 5, 0–99); refused above Tl 8 × the group's tolerance. Lockers are freed when the visitor goes home. Locker income is its own income category.
- **Resort value:** the Services checklist gets a **toilets** item (share of lift base stations and slope end zones with a toilet or venue within 300 m) and a **lockers** item (ratio curve of lockers ÷ 30 % of the day-visitor peak).
- **Coverage:** while placing an amenity, and with a **Show coverage** button in an amenity's details panel, a 300 m ring around every built amenity of that kind is drawn and uncovered lift bases and slope end zones are marked. When the overlay control of `game-ui-map-overlays` exists, an **Amenities** overlay shows the same.
- **Details panel:** amenities are selectable; each panel shows the common facts and its own facts (line, sold today, average wait; lockers in use and the locker price row; in use and visits today) and the Show coverage button.
- **Running costs and saving:** built amenities pay their running cost every hour. Amenities, lines, comfort, locker rentals, the locker price and locker income are saved; the save format goes up by one, older saves load with no amenities and visitors already in the resort count as having paid.

Out of scope: online pass sales and faster ticket gates (research), ticket sellers, cleaners and wages, toilet cleanliness, paid toilets, mood and thoughts (wired in after `game-play-visitor-inspect`), docs beyond the three pages below.

## Assumptions & open questions

Carried over from the issue:

- **Assumption:** every lift base station has a small built-in ticket window (30 per hour), so existing saves and a resort without an office still sell passes; "pass sales are limited" means limited to these windows.
- **Assumption:** all footprints, rates, prices and thresholds are provisional and live in one tuning place.
- **Assumption:** the three amenities are available from the start; no research node.
- **Assumption:** food and drink venues count as toilets with 4 places at once; accommodation counts only before going out and after coming home.
- **Assumption:** without the visitor mood of `game-play-visitor-inspect` (#60), satisfaction is reached through the Services checklist and the lost ski day. Mood drops and thoughts ("No toilet anywhere near.", "Handy to leave my bag in a locker.") are added by a task that runs only when that change has landed.
- **Assumption:** the coverage radius is 300 m straight-line for all three kinds.
- **Assumption:** the pass sale moves from arrival to the sales point; stay guests who never go out pay nothing.
- **Open question:** should online pass sales (skip the line) be a research node in the Operations branch next to "Faster ticket gates"?
- **Open question:** should pass offices and toilets need staff (ticket sellers, cleaners) once staff is modelled?
- **Open question:** should toilets get a cleanliness level that drops with use?

## Capabilities

### New Capabilities

- `amenity-catalogue`: the three amenities, their ids, footprints, regions, capacities and prices.
- `amenity-placement`: where amenities may stand, how they sit on the ground, their cards in the Services picker, placing them and saving them.
- `amenity-models`: how the three amenities look, including snow levels.
- `lift-pass-offices`: sales points (pass offices and base-station ticket windows), choosing one, lines, giving up, the queue warning and sales per sales point.
- `visitor-comfort`: the comfort need, toilets (blocks and venues), toilet lines and ending the day at comfort 0.
- `lockers`: who rents a locker, the locker price, refusals, freeing lockers and locker income.
- `amenity-coverage`: the 300 m coverage rule and how coverage is shown.

### Modified Capabilities

- `lift-pass-sales`: passes are bought at a sales point before the first lift instead of on arrival, for the ski days left, at the price of the moment of purchase.
- `resort-value`: toilets and lockers items in the Services checklist.
- `structure-details`: amenity facts and the Show coverage button.
- `running-costs`: built amenities pay their running cost every hour.

## Impact

- **Code:** new `Mogul.Simulation.Services.Amenities` (catalogue, placement, registry, build command) beside `Services/Retail`; `VisitorSystem` (arrival no longer books passes; new partials `VisitorSystem.Passes.cs`, `VisitorSystem.Comfort.cs`, `VisitorSystem.Lockers.cs`), `VisitorTuning`, `IncomeCategories` (Lockers category, lift-pass per sales point), `DefaultPrices`, `RunningCosts`, `ResortValue` Services provider, `Tools/Services/ServiceBuildTool` picker cards, `UI/Details` amenity content, a coverage view in Presentation, notifications.
- **Saving:** a new amenities section and new visitor fields; `SaveFormat.Current` goes up by one with a migration.
- **Docs:** `docs/visitors.md` (§2 comfort, §7 day), `docs/financial.md` (§6 lockers, §7 ticket office), `docs/resort-value.md` (§3 Services items).
- **Related changes:** `game-ui-map-overlays` (#59, Amenities overlay entry), `game-play-visitor-inspect` (#60, mood and thoughts), `game-play-finance-panel` (#46, lockers under Other income), `game-ui-build-cards` (#97, picker cards), `game-visitor-park-evaluation` (checklist availability), the archived `game-play-ski-rental-and-shop` and `game-play-lift-queues` (line and queue patterns this change reuses).
