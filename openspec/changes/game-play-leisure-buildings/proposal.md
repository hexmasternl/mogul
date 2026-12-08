# Proposal

> GitHub issue: [#52 [Game] - Leisure buildings: spa & wellness and an ice rink with entry fees](https://github.com/hexmasternl/mogul/issues/52)

## Why

Once skiing ends at 16:00, or on a day a guest doesn't ski, the resort has little to offer. It earns nothing from guests who stay in, and nothing in the resort value rewards caring for them. Game plan §8 lists a Leisure category (spa/wellness, ice rink, shops, events). `docs/visitors.md` §7 and `docs/financial.md` §6 expect non-skiing facilities to keep income going on bad-weather days. Food and drink venues and the evening routine already exist, so the first two leisure buildings can plug into them. The research tree (#35) also has a planned spa node waiting for this feature.

## What Changes

- **Leisure catalogue (new):** two designs with stable ids. `leisure.spa` (Spa & wellness): 24 × 18 m, 50 guests, open 14:00–21:00, default entry Tl 25. `leisure.ice-rink` (Ice rink): 36 × 22 m with a warming hut, 60 skaters, open 10:00–21:00, default entry Tl 8. Both are valley buildings.
- **Placement:** the valley rules of food and drink venues apply: inside the valley, at most 5° and 1.5 m relief, level on a plinth, deterministic.
- **Models:** one simple alpine-style model per design from the shared palette. The ice rink has floodlight masts that are lit from sunset until closing. Both take four snow levels like other buildings.
- **Leisure build tool (new):** a **Leisure** option in the build row directly after Services opens a picker with the two designs. Placement follows the service build tool pattern: preview, move by mouse or touch, rotate buttons, validity reasons, tree marks, price, **Place / Back / Cancel**.
- **Prices:** build cost and hourly running cost for both designs in the price list. Provisional: spa Tl 2,500,000 and Tl 150 per hour, ice rink Tl 600,000 and Tl 80 per hour.
- **Entry fees and leisure income (new):** each building has a fee the player sets (Tl 0–999) in its details panel. Visitors compare it with the building's entry value × reputation factor × their own tolerance and turn away when it is too high. Paid fees go to the balance as leisure income and to the building's revenue today and this season.
- **Visits:** stay guests' evening outing (16:00–21:00) now also chooses open leisure buildings. Guests in luxurious accommodation lean towards the spa, and beginners and novices towards the ice rink. Stay guests who don't ski that day (no loop, arrival in the afternoon, or the day outlook keeps them in) visit open leisure buildings during opening hours. A building at capacity turns new visitors away.
- **Day outlook:** a simple input (Normal / Poor / Storm) sets the share of stay guests who go skiing: 100 % / 50 % / 10 %. It stays Normal until the weather service supplies it.
- **Resort value:** a new **Leisure** factor (0–100): the mean of spa places against 10 % of stay demand and ice-rink places against 5 % of peak demand, both on the ratio curve. It has a low weight that is higher for premium and luxury budgets. It is "not available yet" while no leisure building can be built.
- **Details panel:** leisure buildings can be selected. Their panel shows the common facts, capacity, opening hours, guests inside and today, and the entry fee row.
- **Saving:** leisure buildings, fees and leisure income are saved. The save format goes up by one, and older saves load with none.
- **Docs:** `docs/resort-value.md` §3 (Leisure factor and weights), `docs/visitors.md` §7 and `docs/financial.md` §6 are updated to describe what was built.

Out of scope: shops and events, swimming pools, the hotel Spa option, staff and wages, day visitors using leisure buildings, the weather service and storms (#43), the finance panel (#46), the research tree itself (#35), and per-visitor satisfaction effects.

## Assumptions & open questions

Carried over from the issue:

- **Assumption:** the issue's "amenities factor" doesn't exist. A new **Leisure** factor is added rather than extending the Services checklist.
- **Assumption:** Leisure is its own build-row option directly after Services (game plan §8 category).
- **Assumption:** both buildings are valley-only and use the valley venue rules.
- **Assumption:** footprints, capacities, opening hours, fees and prices are provisional and tunable.
- **Assumption:** the visitor model has no families or non-skiers yet. Beginners and novices stand in for families at the ice rink, and guests in luxurious accommodation for spa lovers.
- **Assumption:** bad-weather days come from a day-outlook input that is Normal until the weather service (#43) or a later storm change supplies it. Tests set it directly.
- **Assumption:** only stay guests use leisure buildings. Day visitors leave between 15:00 and 16:30.
- **Assumption (research):** if `game-research-tree` (#35) has landed, the spa fills `research.hospitality.spa` (no longer planned) and the ice rink gets a new Hospitality root node `research.hospitality.ice-rink` (1 month). If it hasn't landed, both are available from the start. If `game-visitor-park-evaluation` has landed, both become features in `feature-availability`.
- **Open question:** should the ice rink also be allowed on the apron, or the spa get an outdoor pool?
- **Open question:** should leisure buildings need staff and wages once staff exists?
- **Open question:** the build row keeps growing (Snowmaking #42 also adds an option). Should Leisure and food and drink share one "Village" option later?

## Capabilities

### New Capabilities

- `leisure-catalogue`: the leisure designs, their ids, footprints, capacity, opening hours and default entry fees.
- `leisure-placement`: where leisure buildings may stand and how they sit on the ground.
- `leisure-models`: how the spa and ice rink look, including the ice rink's floodlights and snow levels.
- `leisure-build-tool`: the Leisure build-row option, picker, preview, validity, price and Place / Back / Cancel, with mouse, touch and keyboard, and saving built leisure buildings.
- `leisure-visits`: entry fees, guests accepting or refusing them, capacity, evening and stay-in visits, the day outlook, leisure income and saving it.

### Modified Capabilities

- `visitor-day-routine`: the evening outing also goes to leisure buildings, and stay guests who don't ski spend the day at leisure buildings.
- `resort-value`: adds the Leisure factor.
- `structure-details`: leisure buildings can be selected and show their own facts and entry fee row.
- `build-costs`: the price list also covers the two leisure designs.
- `running-costs`: built leisure buildings pay their running cost every hour.

## Impact

- **Code:** new `Mogul.Simulation.Leisure` (catalogue, placement, registry, entry fees, income) beside `Services/FoodAndDrink`. `VisitorSystem.Agents` evening and stay-in branches, `VisitorTuning` (leisure chances, outlook shares), a `IDayOutlookSource` on the visitor world. `ResortValue` gets a `LeisureProvider` and a `ResortFactor.Leisure`. `DefaultPrices`, `RunningCosts`, `VisitorIncome`, `IRevenueSource`. `UI/Build/BuildCategory` gets `Leisure`. New `Tools/Leisure/LeisureBuildTool`. `UI/Details/LeisureDetailsContent`. Presentation: leisure prefabs, floodlights tied to the game clock's sunset.
- **Saving:** a new leisure section (buildings, fees, income). `SaveFormat.Current` goes up by one, and the migration adds an empty section.
- **Docs:** `docs/resort-value.md`, `docs/visitors.md`, `docs/financial.md`.
- **Related changes:** `game-research-tree` (#35, spa node), `game-visitor-park-evaluation` (feature availability), `game-play-weather` (#43, future outlook source), `game-play-finance-panel` (#46, leisure income line), `game-play-snowmaking` (#42, build row order).
