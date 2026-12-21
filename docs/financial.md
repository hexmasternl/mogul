# Finances

> The money side of Mogul: the game currency, what costs money, what earns it, and how visitors decide whether a price is worth paying.
> Builds on §10 of the [game plan](game-plan.md), [seasons.md](seasons.md), [weather.md](weather.md), [visitors.md](visitors.md), [lifts.md](lifts.md) and [simulator.md](simulator.md).

## 1. The currency

Mogul has its own currency, the **Taler** (plural: Taler), written **Tl**. All money in the game is in Taler: the player's balance, every cost, every price and every visitor's budget.

- One Taler is worth about one euro, so prices feel familiar: a day pass costs about Tl 50, a hotel room about Tl 150 a night. Real-world euro figures used for balancing in the other documents (for example lift build costs in [lifts.md](lifts.md) §9) carry over one to one.
- Amounts are whole Taler, shown with thousands separators: **Tl 12,480**. Large amounts are shortened in tight spaces: Tl 1.2 M.
- The HUD shows the balance with tabular figures, and income flashes in `ember` ([design system](../design-system/mogul-design.md)).

Earlier documents and the design showcase use € in examples. Read those amounts as Taler.

## 2. How money flows

```
          ┌──────────── Income ────────────┐
          │ Lift passes                    │
          │ Accommodation                  │
          │ Food & drink, rental, school,  │
          │ shops, parking, spa, après-ski │
          └───────────────┬────────────────┘
                          ▼
                    Player balance
                          │
     ┌────────────────────┼──────────────────────┐
     ▼                    ▼                      ▼
 Building             Running                Maintaining
 (one-off)            (every day open)       (every day, all year)
 lifts, pistes,       energy, operating      maintenance crews,
 snowmaking,          staff, food stock,     spare parts, services,
 buildings, roads     grooming fuel          insurance, loans
```

The player's job is to keep income above running and maintenance costs over a whole season, and to save up for building in the off-season ([seasons.md](seasons.md) §7).

## 3. Starting money, loans and debt

- **Starting capital:** **Tl 2,000,000** in the normal difficulty, read from the balance file (`start.balanceTaler` in `balance.json`, see §12). That is enough for the first drag lift, its pistes, a ticket office and a solid reserve for running costs or a second build. Easier and harder starts change this amount.
- **Difficulty** ([game-plan.md](game-plan.md) §13; `Content/Resources/Game/difficulty.json`): multipliers on top of the balance file, fixed for the game. Starting money × 1.5 / 1 / 0.6 (Easy / Normal / Hard; Tl 3,000,000 / 2,000,000 / 1,200,000, rounded to the money step), construction prices × 0.8 / 1 / 1.25 through the one shared build-price function (lifts, buildings, options, slopes, terrain work and land, so preview, card and booking agree), visitor demand × 1.2 / 1 / 0.85 and lift breakdown rate × 0.5 / 1 / 1.5. Running costs, wages, loans and prices visitors pay are not scaled. Normal changes nothing. A scenario start save keeps its own balance.
- **Sandbox money:** in a Sandbox game the ledger records every booking (Finance panel, statistics, reports) but the balance never moves and every purchase is allowed; the money pill reads "Unlimited". Debt rules and loans are off (a note in the Bank panel), and milestone Taler rewards are recorded as income without moving the balance.
- **Bank loans:** the player can borrow to build faster, in the Bank panel. A voluntary loan is a multiple of Tl 50,000 over 1, 2, 3 or 5 seasons (12 monthly payments a season) at 5 %, 5.5 %, 6 % or 7 % a year. At most 3 voluntary loans run at a time. The **credit limit** is the starter credit (Tl 500,000) plus half the **collateral value** plus 6 × the average monthly result of the last 3 complete months when that is above zero, minus the principal owed, rounded down to Tl 10,000. The collateral value is everything paid to build the standing structures (upgrades and options included) plus everything paid for land; demolishing or replacing a structure removes its cost, a refund lowers it, and there is no depreciation.
- **Payments:** each loan has a fixed monthly annuity payment `P × r / (1 − (1 + r)^−n)` (r = yearly rate / 12), taken at the day change into the 1st of every month, in the off-season too, even when it takes the balance below zero. The interest part is a **Loans** expense; the principal part is **Loan repaid** (financing, never an expense). Example: Tl 1,200,000 over 1 season at 5 % costs Tl 102,729 a month and Tl 32,747 interest in total. A loan can be repaid early in full at any time when the balance covers the remaining principal plus the early-repayment fee (0 % by default); no further interest is charged.
- **Negative balance:** the balance can go below zero (an overdraft). Each day that closes below zero costs overdraft interest of 18 % a year (|balance| × 0.18 / 365, a Loans expense), and while it is negative nothing can be built and research pauses. The game counts the **days below zero** in a row (a day closing at zero or above resets the count): a Warning on day 1, a Warning on day 20 ("the bank will force a loan in 10 days"), and on day 30 the bank forces a **rescue loan** (the shortfall plus Tl 100,000, rounded up to Tl 10,000, over 2 seasons at the 2-season rate plus 6 points, 11.5 %) when the principal owed afterwards stays within the bank ceiling (starter credit plus collateral). When it does not, a 30-day **bankruptcy warning** starts (no new loans; a Critical notification again with 10 days left; ended by a day closing at zero or above). When it runs out below zero, the resort goes into **administration**: all remaining principal plus the shortfall becomes one administration loan at 15 % over 5 seasons, the balance becomes Tl 0 and the game goes on; no voluntary loans until it is repaid. There is no game over in Career; in a scenario, administration loses the scenario at once.

## 4. Costs

### Building (one-off)

Everything the player places costs money once, when they confirm the build:

| Asset | Cost is based on | Rough reference |
| --- | --- | --- |
| **Lift** | Type, a cost per station, a cost per metre of line, terrain (rock, forest clearing), altitude | See [lifts.md](lifts.md) §9: Tl 0.1 M for a rope tow up to Tl 40 M for a gondola |
| **Piste** | Trees and boulders removed, area smoothed (m²), earth moved (m³), crossings, markers; +30% for earthworks in winter. Shown live in the slope creator and paid on Confirm ([slopes.md](slopes.md) §5). | Tl 35,000 (meadow nursery slope) to Tl 300,000+ (rocky black slope) |
| **Snowmaking** | Number of snow cannons, pipes along the piste, water reservoir, pumping station | Tl 30,000 per cannon plus pipes; a reservoir costs Tl 1–3 M |
| **Accommodation** | Type, stars, number of rooms or apartments, facilities | A 20-room 3-star hotel: about Tl 4 M |
| **Other buildings** | Type and size | Ticket office Tl 80,000, mountain restaurant Tl 1.5–3 M, rental shop Tl 250,000 |
| **Infrastructure** | Roads (per metre), parking (per space), bus stops, buses | Road Tl 150 per m, parking space Tl 670, bus stop Tl 15,000, bus Tl 120,000 |
| **Land and permits** | Area unlocks (game plan §11) | Grows with each unlock |

**Round prices.** A one-off price is rounded once, on its total: to Tl 1,000 from Tl 100,000, to Tl 100 from Tl 1,000, and to Tl 10 below that (half away from zero; a price above zero never rounds to Tl 0). The shown parts are rounded to the total's step and add up to it; the difference goes to the largest part, and a part that rounds to Tl 0 shows as "included". Build cards, accommodation options and land prices are round too. Running costs, wages and player-set prices are not rounded.

**Lift prices** (design §6 of game-economy-balance-parameters, build prices halved by game-economy-lift-build-prices; station / per metre / running per game hour):

| Lift | Station | Per metre | Running |
| --- | --- | --- | --- |
| Button lift | Tl 20,000 | Tl 60 | Tl 25 |
| T-bar | Tl 50,000 | Tl 125 | Tl 40 |
| Double chair | Tl 150,000 | Tl 350 | Tl 90 |
| Triple chair | Tl 190,000 | Tl 425 | Tl 110 |
| Quad chair | Tl 225,000 | Tl 500 | Tl 130 |
| Detachable Quad | Tl 900,000 | Tl 1,250 | Tl 250 |
| Detachable Six | Tl 1,100,000 | Tl 1,500 | Tl 320 |
| Detachable Eight | Tl 1,300,000 | Tl 1,750 | Tl 400 |
| Gondola 8 | Tl 1,500,000 | Tl 2,000 | Tl 480 |
| Gondola 10 | Tl 1,700,000 | Tl 2,250 | Tl 550 |
| Cable car 80 | Tl 2,250,000 | Tl 2,000 | Tl 600 |
| Cable car 100 | Tl 2,600,000 | Tl 2,200 | Tl 700 |
| Cable car 150 | Tl 3,250,000 | Tl 2,500 | Tl 900 |

Terrain: Tl 150 per tree, Tl 600 per boulder or outcrop, Tl 8 per m³ of earth moved, Tl 2 per m² reshaped, Tl 20 per metre of slope. A 640 m T-bar costs Tl 180,000; a 1,000 m Double Tl 650,000; a 1,500 m Detachable Quad Tl 3,675,000. All of these live in `balance.json`.

Building takes game time ([lifts.md](lifts.md) §4). Money is paid when building starts. Cancelling a build refunds part of it.

**Demolishing** (game-play-demolish-move-structures) gives back part of the **build value**: what was paid for the structure without tree and rock clearing, recorded when it is built (a structure from an older save uses today's price-list price). The refund is 50 % of the build value in the first game year, 10 points less for every full game year of age, never below 10 %. A lift's refund is also multiplied by its condition (80 % condition gives 80 % of that), and taking a lift down costs a **demolition fee** of 5 % of its build value, at least Tl 5,000 (both in the balance file's `demolition` section); buildings and parking lots have no fee. The refund is booked as Other income and the fee as Construction; when the fee is larger than the refund, the net must be affordable or Confirm stays disabled ("Not enough money: Tl 5,000 needed."). Slopes refund nothing: their money went into clearing and earthworks. Guests sent away from a demolished hotel get their unused nights back (booked against Accommodation). The refund is at most half of what was paid, so building and demolishing never makes money.

**Moving** a building or parking lot costs 25 % of its build value plus the clearing at the new spot, shown in the step bar before Confirm. Lifts and slopes cannot be moved; they are demolished and built again.

### Running (every day the asset is open)

| Cost | Applies to | Depends on |
| --- | --- | --- |
| **Energy** | Lifts, snowmaking, buildings | Lifts: people carried × vertical rise, plus a base load per hour. Snowmaking: water pumped. Buildings: size, heating, more on cold days. |
| **Operating staff** | Lift operators, ticket sellers, ski patrol, groomer drivers, hotel and restaurant staff, ski instructors | Number of staff × daily wage (§5) |
| **Grooming** | Pistes groomed each night | Fuel and machine hours per hectare |
| **Food and drink stock** | Restaurants, bars, hotels with board | A share of what is sold (about 30% of food income) |
| **Rental stock** | Rental shops | Wear and replacement of skis and boards |
| **Marketing** | Optional | Raises reputation and day visitors in the catchment ([visitors.md](visitors.md) §6) |

Closing a lift for the day saves its energy and most operator time. A closed hotel saves little: most of its costs are maintenance and core staff.

### Maintaining (every day, all year)

Every asset slowly loses **condition** as it is used and as it ages. Maintenance keeps condition up. Without it, things break.

- **Maintenance crews** (service mechanics) do the work. The player hires them (§5). Each mechanic works an 8-hour shift, but **travel time between assets counts against it**, so spread-out resorts need more mechanics. See [emergency-services.md](emergency-services.md) §3 for wear, travel and workload.
- **Every asset needs maintenance hours** each week, more for big, complex or old assets:

| Asset | Maintenance hours per week (guide) |
| --- | --- |
| Rope tow / button lift | 4 |
| T-bar | 8 |
| Fixed-grip chairlift | 16 |
| Detachable chairlift | 30 |
| Gondola | 40 |
| Snow groomer | 6 each |
| Snowmaking system | 2 per cannon |
| Hotel (20 rooms) | 20 |
| Mountain restaurant | 12 |

- **Assigning crews:** by default, crews spread their hours over all assets by priority (lifts first, because breakdowns strand visitors). The player can set priorities.
- **Not enough crew:** assets lose condition. For lifts, low condition means lower reliability and more breakdowns ([lifts.md](lifts.md) §8). For accommodation and restaurants, low condition lowers their rating, the prices visitors accept (§7) and satisfaction.
- **Spare parts and services:** each maintenance hour also uses spare parts, a cost per hour. Big jobs (a lift's yearly major service, a hotel renovation) are scheduled in the off-season and cost a lump sum.
- **Insurance:** a yearly cost per asset, paid monthly, higher for lifts and for assets in poor condition.

### Research (every day, while a budget is set)

The player chooses a monthly **research budget** in the Research panel: None, Low, Medium or High (Tl 0, 20,000, 50,000 or 120,000 per month; a new game starts at None). At each day change the resort pays one instalment: the budget ÷ the days in that month in whole Taler, with the rounding remainder on the last day, so a full month costs exactly the budget. Each instalment is booked as one expense in the **Research** category. Research never overdraws: when the balance is below the instalment, nothing is paid that day and research pauses (one Warning) until a day change where the instalment can be paid. Every Tl 1,000 paid buys 1 research point ([game-plan.md](game-plan.md) §11). The panel shows what was spent this month and this season (from 1 November).

## 5. Staff

Staff are hired by role. Each role has a daily wage and a contract type.

| Role | Needed for | Wage per day (guide) |
| --- | --- | --- |
| Lift operator | 1–2 per lift station while open | Tl 170 |
| Maintenance technician | Maintenance crews (8 maintenance hours per day each) | Tl 230 |
| Ski patrol | Safety, closing sweeps, rescues ([simulator.md](simulator.md) §8) | Tl 200 |
| Groomer driver | Night grooming | Tl 210 |
| Snowmaker | Snowmaking at night | Tl 200 |
| Ticket seller | Ticket offices | Tl 140 |
| Ski instructor | Ski school, per group of up to 8 (built: 3–10 per school, hired in the school's panel, paid every season day 1 November–30 April and booked as wages of the school) | Tl 190 |
| Hotel staff | 1 per 4 rooms (more for higher stars) | Tl 130 |
| Restaurant staff | Per seats | Tl 130 |
| Manager | One per 25 staff; without enough managers, staff work less efficiently | Tl 300 |

Contracts:

- **Seasonal staff** are paid from 1 November to 30 April (or from opening to closing day). Most operators, instructors and hotel staff are seasonal.
- **Year-round staff** are paid all year, including the off-season. Maintenance technicians and managers are usually year-round, because the big maintenance jobs happen in summer.
- **Understaffing:** a lift without an operator cannot open. A hotel with too few staff loses rating. A ski school with too few instructors turns visitors away.

## 6. Income

### Lift passes

The biggest income for most resorts. The player sets the prices.

| Pass | Who buys it | Notes |
| --- | --- | --- |
| **Day pass** | Day visitors, stay guests skiing one day | The reference price for everything else |
| **Afternoon pass** | From 12:30 | About 70% of the day price |
| **Multi-day pass** (2–7 days, plus 14) | Stay guests | Cheaper per day the longer it is |
| **Season pass** | Locals, regulars | Sold before the season; about 10–12 day passes |
| **Beginner pass** | Beginners on the nursery lifts only | Cheap or free. Bringing beginners in and getting them hooked is worth it. |
| **Pedestrian ticket** | Non-skiers on gondolas and cable cars | Later, once those lifts exist |

Discount rules (child, youth, senior, family, group) are set as percentages of the adult price. The player sets prices per **period**: peak, standard and low ([seasons.md](seasons.md) §6).

### Accommodation

Stay guests pay per night for a room, apartment or chalet ([visitors.md](visitors.md) §5).

| Type | Sleeps | Typical price per night (standard period) |
| --- | --- | --- |
| Hostel bed | 1 | Tl 35–60 |
| Apartment | 2–6 | Tl 90–400 per apartment |
| Chalet | 6–12 | Tl 300–1,600 per chalet |
| Hotel double room | 2 | Tl 70 (★) to Tl 450+ (★★★★★) |

Stars are not bought: they are earned from a quality score based on room standard, services, condition, staffing, location and reviews ([accomodations.md](accomodations.md) §5). Hotels with half board earn extra per guest per night from dinner. Prices are set per room type and per period (§8). How much visitors accept depends on the stars, the location and the time in the season (§7).

### Other income

| Source | Earns from | Notes |
| --- | --- | --- |
| **Food and drink** | Restaurants, mountain huts, cafés, bars | Lunch, coffee, après-ski. More on cold and bad-weather days. |
| **Rental** | Visitors without their own gear | Per day, skis or board, boots, helmet |
| **Ski school** | Beginners and some Novices | Per lesson session: kids group, adult group or private (see below) |
| **Shops** | Clothing, souvenirs | Small but steady |
| **Parking** | Day visitors by car | One fee per car per day for all lots (Tl 2 to start, Tl 0 = free); its own income category |
| **Spa and pool** | Stay guests | Later buildings; earns most on bad-weather days |

### Retail (game-play-ski-rental-and-shop)

Four retail designs, priced in `DefaultPrices` (build / running per game hour): Ski rental Tl 250,000 / Tl 20 (valley, 16 × 12 m, serves 90 visitors per game hour), Slope-side rental Tl 150,000 / Tl 14 (anywhere, 10 × 8 m, 45 per hour), Sports shop Tl 180,000 / Tl 15 (valley, 14 × 10 m, 20 shoppers at once) and Slope-side shop Tl 90,000 / Tl 10 (anywhere, 8 × 6 m, 8 shoppers). Building charges the design plus the trees under it; running costs are booked with the other hourly costs. Income keeps two more categories next to accommodation and lift passes, **Rental** and **Shops**, today and this season and per building (the `IncomeCategories` view). Beginners who need gear (about half of them) rent at the nearest rental before their first lift: one rental price for every rental (default Tl 25 per ski day, 0–999, set in the rental details) paid for the remaining ski days of the stay when it is at most Tl 30 × the group tolerance; otherwise they ski without gear for the stay. A wait over 30 minutes, or 16:00, means no gear today. Many price refusals (25 and at least 35 % in 5 days) raise a warning. After skiing 30 % of stay guests and 15 % of day visitors visit the nearest open shop (until 19:00) for 15–30 minutes; 60 % buy for Tl 10–80 and the resort books a 25 % margin.

### Guest amenities (game-play-guest-amenities)

Three amenities, buildable anywhere on the map and priced in `DefaultPrices` (build / running per game hour): Lift pass office Tl 80,000 / Tl 8 (10 × 8 m, sells 120 passes per game hour), Locker room Tl 60,000 / Tl 4 (8 × 6 m, 80 lockers) and Toilet block Tl 40,000 / Tl 5 (6 × 4 m, 6 at once). The ticket window every lift has at its base station costs nothing.

- **Lift passes at sales points.** Pass income is no longer booked when a visitor arrives but when a pass office or lift window sells the pass (§7, [visitors.md](visitors.md) §7). It is still Lift passes income, and is also kept per sales point (today and this season), with passes sold, average wait and give-ups today shown in the office's and the lift's details. Visitors who give up in line pay nothing.
- **Locker income.** One locker price per day for every locker room (default Tl 5, 0–99, set in a locker room's details with − / field / +). Each rental books the price as **Lockers** income (the sixth `IncomeCategories` entry, today, this season and per locker room), shown under Other income in the finance panel.
- Toilets are free to use; they earn through resort value (Services) and visitor mood.

### Ski school (game-play-ski-school-lessons)

One price per lesson type for every ski school, set in the ski school panel with − / field / + in steps of Tl 5 (0–999): kids group Tl 45, adult group Tl 55 and private Tl 160 by default. A visitor books when the price is at most the lesson's value (Tl 50, Tl 60, Tl 180) times their group's tolerance; the school earns the price per pupil per session as **Ski school** income (today, this season and per school, the fifth `IncomeCategories` entry). Instructors cost Tl 190 each per season day, booked as wages of their school once a day; the school's running cost in its details includes them. Many refusals for price, or for lack of free instructors (25 and at least 35 % in 5 days), raise a warning.

## 7. Will visitors pay? Value for money

The resort value's Value for money factor and its reference pass values follow this section; see [resort-value.md](resort-value.md) §3.

Visitors do not pay any price. Every purchase is a decision: the visitor compares the **price** with the **value** they see in it **right now**, for **themselves**, and with what their **budget** allows. A very expensive pass for a resort with one slope finds almost no buyers. The same price for a large ski area on a powder day sells out.

### The basic rule

For each purchase, the game calculates a **value** in Taler: what this visitor thinks the thing is worth today. Then it compares the price with that value:

| Price compared to value | Chance the visitor buys |
| --- | --- |
| Below 80% ("a bargain") | Almost certain, and a small mood boost |
| 80–100% ("fair") | Very likely |
| 100–120% ("a bit expensive") | Likely, with a small mood loss |
| 120–150% ("expensive") | About half buy; the rest choose something cheaper or nothing |
| 150–200% ("rip-off") | Few buy, and those who do are unhappy |
| Above 200% | Nobody buys |

Each visitor's **budget** ([visitors.md](visitors.md) §2) moves these limits: economy visitors refuse sooner, luxury visitors much later. Price sensitivity also varies a little per visitor.

### Lift pass value

The value of a lift pass depends on **what this visitor can actually ski, today**:

```
pass value = reference value of the terrain this visitor can ski
           × lift quality
           × conditions today
           × reputation
```

- **Terrain this visitor can ski:** only open pistes within their level count ([simulator.md](simulator.md) §4). A resort with 2 km of green and 15 km of black is worth a lot to an expert and little to a beginner. The reference value grows with the kilometres of piste, the vertical drop, and variety:

| Open piste the visitor can ski | Reference day-pass value |
| --- | --- |
| 1 short piste (< 1 km) | Tl 10–15 |
| 2–5 km | Tl 20–30 |
| 5–20 km | Tl 30–45 |
| 20–60 km | Tl 45–60 |
| 60–150 km | Tl 60–75 |
| More than 150 km (a big linked area) | Tl 75–85 |

- **Lift quality:** fast, comfortable lifts with short queues raise the value. Only drag lifts and long queues lower it.
- **Conditions today:** good snow and sun raise the value; poor visibility, rain or many lifts closed for wind lower it ([weather.md](weather.md) §7). On a powder day, the value can be 20–30% higher than normal.
- **Reputation:** a known, well-liked resort is worth more.

**Example:** the resort has one drag lift and one 600 m green piste. The pass value is about Tl 12. A pass at Tl 50 costs more than four times its value, so almost nobody buys it. Visitors turn back at the ticket office, and their thoughts say "Tl 50 for one slope? No thanks." At Tl 12 most of them buy, and at Tl 9 they feel it is a bargain.

### What happens when visitors refuse

| Visitor | If the pass is too expensive |
| --- | --- |
| Day visitor, deciding at home | Does not come. The generator already lowers day visitors when passes are too expensive compared to the region ([visitors.md](visitors.md) §6). |
| Day visitor at the ticket office | Turns around, or buys an afternoon or beginner pass instead. Leaves unhappy. Lowers reputation. |
| Stay guest | Buys fewer days (skips a day and does something else), buys a cheaper pass type, or skips skiing completely. Unhappy guests leave bad reviews and book elsewhere next time. |
| Anyone | May still spend money in the village: food, shops, spa. |

### Changing value during a stay

Multi-day passes are bought for the whole stay. If the conditions turn bad (rain, many closures), guests who bought an expensive pass feel cheated and lose mood. The player can set a **conditions policy**: an automatic discount or a refund voucher when more than a set share of the terrain is closed. It costs money, but protects reputation.

### Where passes are sold (game-play-guest-amenities)

The pass price is accepted or refused as above, but the purchase now happens at a **sales point**: a lift pass office (120 sales per game hour) or the ticket window at every lift's base station (30 per hour). Visitors pick the one with the shortest walk plus wait, so a single busy window builds a line that a nearby office relieves. A visitor in line for more than 45 minutes gives up and pays nothing that day (a day visitor goes home; a stay guest tries again tomorrow), so slow sales points cost both income and mood.

### Season pass and price periods (game-play-lift-pass-types-periods)

- **Five pass types:** 1, 3, 5 and 7 days and the **Season** pass (`pass-season`, default Tl 450, 0 to 999). Prices are base prices; the season pass is never part of a stay guest's combination.
- **Price periods:** every season date is **peak** (20 December–6 January, 1 February–10 March, Easter Sunday −9 to +8 days), **standard** (the other spring days) or **low** (1 November–19 December, 7–31 January, 17–30 April; the Easter weeks win over late April). Each period has a percentage, 50 % to 200 % in steps of 5, default 100 %. A 1/3/5/7-day pass costs its base price × today's percentage, rounded half up and limited to 0–999 (Tl 45 at 120 % is Tl 54). The season pass ignores periods.
- **The moment of service decides the price:** a visitor pays the period price of the day they are served; a stay guest still buys the cheapest combination, at those prices, and a later period change does not touch what they paid.
- **Season-pass sale:** once per season, in the arrivals of the first open day on which day visitors can come (a parking lot and a ski loop), at the latest 31 December, local skiers buy `round(40 × reputation factor × acceptance)` passes. Acceptance is 1 up to 8 × the standard-period 1-day price, 0 from 16 ×, linear in between (Tl 450 vs Tl 45: 30 passes, Tl 13,500). The money is Lift passes income without a structure. The numbers are in `balance.json` (`seasonPasses`).
- **Sales counts:** passes sold per type, today and this season (a 7 + 3-day stay counts one of each; the season pass counts its holders), shown in the Lift passes panel.
- Still later: the value-for-money refusal at the pass office and the day-visitor price factor (until then prices up to 200 % have no downside), discounts, afternoon, beginner and pedestrian passes, and selling season passes in the off-season.

### Accommodation value

Room value depends on the room, its building and the season. The full model is in [accomodations.md](accomodations.md) §6:

```
room value = base value for the stars and unit type
           × location
           × resort attractiveness
           × season demand
           × personal fit
```

- **Stars:** services, room standard and condition raise the quality score and the stars, which set the base value ([accomodations.md](accomodations.md) §5–6). They are not counted again as separate multipliers.
- **Location:** ski-in, ski-out adds about 25%, under 300 m to a lift about 10%, a mountain view about 10%. Far from the lifts lowers the value, unless there is a ski shuttle.
- **Personal fit:** a visitor who particularly wants a service the building has (a family and the pool) values it 5–15% higher.
- **Resort attractiveness:** a bigger, better resort makes every room in it worth more, the same way as for lift passes.
- **Season demand:** the time in the season matters most for accommodation. Value follows the season phases ([seasons.md](seasons.md) §6):

| Period | Season demand factor |
| --- | --- |
| Christmas and New Year | 1.6 |
| February holidays | 1.4 |
| Easter | 1.25 |
| Standard weeks | 1.0 |
| January | 0.8 |
| Early December, late April | 0.65 |

When the resort is nearly full in a busy week, the value rises further: guests compete for the last rooms. When it is empty, they compare with accommodation in neighbouring towns, and a high price sends them away. Booking decisions use the same price-to-value rule as passes. If no room in the resort is acceptable, the booking is lost ("missed bookings", [visitors.md](visitors.md) §5).

**The accept rule in the game today.** Before a stay-guest group arrives it compares the nightly price per guest with what it will pay:

```
willing    = nightly value × price reputation multiplier × tolerance (0.85–1.25 per group)
multiplier = 1 + weight × (reputation factor ÷ reputation factor at 50 − 1)
```

The weight is `visitors.priceReputationWeight` in `balance.json` (0.1). Reputation already decides *how many* candidates come (the generator multiplies them by the reputation factor), so the price check only feels it mildly: at the start reputation (20) the multiplier is 0.96 and about half of the groups accept a default price, at reputation 50 it is 1.0 and about 6 in 10 accept, and at 100 it is about 1.07 so a famous resort can ask a little more. A weight of 1 is the full factor ratio, under which a new resort's default prices were refused by every group.

### Food, drink and services

- **Mountain restaurants** can charge more than village ones: visitors up the mountain have little choice. Up to about 30% more is accepted without complaint. Beyond that, visitors still eat when they are hungry or cold, but lose mood. Some bring their own lunch.
- **Hunger and cold raise the value** of food and hot drinks. A cold, windy day is a good day for restaurants.
- **Rental** value depends on the gear's condition. **Ski school** value depends on group size and instructor quality.
- Crowded restaurants with no free tables lose sales: visitors move on or go hungry.

## 8. Setting prices

The **pricing panel** lists every product: pass types, accommodation types, food price level, rental, ski school, parking. For each one, it shows:

- The current price for each period (peak, standard, low).
- A **market band:** the range most visitors would accept right now, calculated from the value rules in §7. Prices inside the band sell well; above it, the panel warns how many visitors refused yesterday.
- **Yesterday's results:** how many bought, how many refused, income.

Rules:

- Price changes take effect **the next morning**. Stay guests keep the price they booked at.
- Discounts for children, seniors, families and groups are set once as percentages.
- Later research item: **dynamic pricing**, which adjusts accommodation and pass prices automatically within limits the player sets.

## 9. Reports

| Report | Shows |
| --- | --- |
| **HUD** | The balance in Taler (`Tl 2,000,000`, tabular figures; a negative balance gets a minus sign and a warning icon), with an `ember` flash when it rises, at most once a second ([game-hud spec](../openspec/specs/game-hud/spec.md)). Today’s income on the HUD is a later addition. |
| **Daily report** (each night) | Income and costs by category, visitors, refusals, weather, notes such as "34 visitors refused the day pass (price far above value)" |
| **Finance panel** | Income and costs per day, week and season, as charts and tables; a Financing group (Loan received, Loan repaid) outside the result, and the **Bank** button |
| **Bank panel** | Collateral value, principal owed, available credit, next payment date and total; the debt status (Healthy, Overdrawn with days below zero, Bankruptcy warning with days left, In administration); the loans with Repay; the New loan form with amount stepper, term buttons and a live preview of rate, monthly payment and total interest |
| **Per-asset profit** | Income and costs for each lift, building and piste. Pass income is shared over the lifts by rides and vertical metres, so the player can see which lifts earn their keep. |
| **Season summary** | Profit, best and worst assets, comparison with last season ([seasons.md](seasons.md) §7) |
| **Resort value** | Value of all assets (by condition), minus loans. The bank uses it to decide how much to lend. |

## 10. The off-season

From May to October there is no income, but some costs continue:

- Year-round staff wages.
- Insurance and loan repayments.
- Major services and renovations (lump sums).
- Building projects for next season.

The season summary shows the expected off-season costs, so the player knows how much of the season's profit is free to spend. Season passes for next winter go on sale at the end of the off-season and bring in early money.

## 11. A first season, roughly

An example to check that the numbers make sense: the **reference starter resort** (starter-resort-economy, game-economy-early-game-balance). It is defined once, in `StarterResort.Reference` (editor assembly, `Mogul.Editor.Balance`): two Button lifts of about 400 m, a T-bar of about 640 m and four slopes of about 600 m on the lower slopes of the shipped map, a default Parking lot (60 spaces, 150 day visitors a day) on a 45 m road off the main road, a Lift pass office, a Small Regular apartment (6 beds) and one mechanic (hired at a maintenance garage, which is free), at default prices with research None. The mountain road's switchbacks cross the start area, so the three lifts run diagonally, 40° west of north.

### On paper

The edit-mode tests `EconomyBalanceTests` and `FirstResortPlayThroughTests` work these numbers out from `balance.json` and fail when a change breaks the targets.

| | Amount |
| --- | --- |
| Starting capital | Tl 2,000,000 |
| Two Button lifts, 400 m, 20 trees each | −Tl 134,000 |
| T-bar, 640 m, 20 trees | −Tl 183,000 |
| Four slopes, 600 m | −Tl 208,000 |
| **Left after the lifts and slopes** | **Tl 1,475,000** (they cost 26 % of the start; the target is at most 60 %) |
| A day: 100 day visitors × Tl 45 pass | +Tl 4,500 |
| A day: the three lifts for the 9 opening hours (08:30–17:30, `lift-opening-hours`) | −Tl 810 |
| A day: apartment, pass office, 60 parking spaces and the 45 m road for 24 game hours | −Tl 768 |
| A day: one mechanic | −Tl 230 |
| **A day's result** | **+Tl 2,692**; the running costs (Tl 1,808) are 40 % of the passes' income |

The paper targets (`balance-parameters` "First balance targets"):

- The reference resort's lifts and slopes cost at most 60 % of the start.
- The starter resort's daily running costs (lifts for the opening hours, buildings, lot and road for 24 hours, one mechanic) are at most 60 % of 100 day passes at the default price.
- A 1,000 m Double costs at least a quarter of the start (Tl 650,000).
- A 1,500 m Detachable Quad costs more than the start (Tl 3,675,000), so it stays a goal.

The prices before the first rebalance took about 81 % of the start for the same lifts and slopes and cost more to run than the target allows; before lift build prices were halved they took 42 % (Tl 833,000).

### Simulated

`StarterResortRun` builds the starter resort on the shipped map through the player's build commands (the whole resort costs about Tl 1,071,000, 54 % of the start, since lift build prices were halved; the target is at most 80 %), opens it on 1 November 2026 and runs the real simulation headless to 30 April 2027 with no player actions, at a fixed 0.5 s step (about 4 minutes). Developers run it with **Mogul ▸ Balance ▸ Run starter resort season**, which writes `Logs/starter-resort-<timestamp>.csv`: a row per day with every finance category, the result, the balance, day visitors, stay guests, turned-away visitors and reputation, the season totals and the targets. The tests are `StarterResortSeasonTests` (category `Balance`) and, in the regular suite, a 14-day January slice.

With the shipped values (arrival share 0.24, catchment 600, see [visitors.md](visitors.md)):

| Season, 1 Nov 2026 – 30 Apr 2027 | Amount |
| --- | --- |
| Lift passes | +Tl 1,246,510 |
| Accommodation | +Tl 24,480 |
| Parking fees | +Tl 18,542 |
| Running costs | −Tl 296,081 |
| Wages | −Tl 41,630 |
| **Result, construction excluded** | **+Tl 951,821** (about Tl 5,000 a day) |

The resort fills its lot almost every day (150 day visitors, more turned away) and reputation climbs from 20 to about 46 by the end of January. The biggest running costs are the T-bar (Tl 68,000), the apartment (Tl 65,000, more than its Tl 24,000 of nightly income), the two Button lifts (Tl 43,000–46,000 each), the mechanic, the lot and road (Tl 39,000) and the pass office (Tl 35,000).

The simulated targets, in `StarterResortTargets` so a playtest can tighten them in one place:

| Target | Required | Measured |
| --- | --- | --- |
| Season income ÷ (running costs + wages) | at least 1.5 | 3.82 |
| Days 15 Dec – 15 Mar with a positive result | at least 75 % | 100 % |
| Season result | below a 1,500 m Detachable Quad (Tl 3,675,000) | Tl 951,821 |

The targets describe a passive player; an active one should do better. The values were measured, not tuned: the shipped values already meet the targets, and the starter resort's income is capped by its one lot, so its first expansion is more parking.

## 12. MVP scope

The first playable version (game plan §15) needs:

- **In:**
  - The Taler and the HUD balance.
  - Starting capital.
  - Build costs for drag lifts and pistes.
  - Lift energy and operator wages.
  - One maintenance crew with condition and reliability.
  - A day pass with one price.
  - The value-for-money rule for the pass, based on open terrain within the visitor's level and today's conditions.
  - Refusals at the ticket office, with a thought and a count in the daily report.
  - A simple finance panel.
- **Later:**
  - Accommodation and its value model.
  - Food, rental, ski school, shops and other buildings.
  - Discounts (child, youth, senior, family, group), afternoon, beginner and pedestrian passes, and season-pass sales in the off-season (multi-day passes, the season pass and price periods exist: see below).
  - Staff roles beyond operators and technicians.
  - The pricing panel with market band.
  - Dynamic pricing.
  - Per-asset profit and resort value.

### Implemented so far (game-play-economy)

- **Price list** (`DefaultPrices.List` in `Mogul.Simulation.Economy`, now read from the balance file `Assets/Mogul/Content/Resources/Economy/balance.json`, game-economy-balance-parameters): one table keyed by catalogue ids. Every lift type has a price per station, a price per metre and a running cost per game hour (Button lift Tl 40,000 / Tl 120 / Tl 25 up to Cable car 150 Tl 6,500,000 / Tl 5,000 / Tl 900; see §4); every hotel and apartment design has a build cost and a running cost per game hour, Luxurious above Regular and bigger above smaller. Clearing costs Tl 150 per tree and Tl 600 per boulder or outcrop; terrain edits Tl 8 per m³ of earth moved and Tl 2 per m² reshaped. The same file holds the starting balance, rounding steps, option, land and research prices, wages, inspection fees, visitor money and the player price ranges; nothing economic is a code constant any more. Service buildings, venues and ski schools are not priced yet and still build for free.
- **Build costs:** a lift costs two stations plus its length in whole metres times the price per metre plus the corridor trees (a 640 m T-bar is Tl 360,000 with a tree or two, the total rounded as in §4); an apartment its design plus the trees under it; a flatten its earthworks plus the trees and rocks it clears. Every build tool shows the price and its parts in the step bar and charges exactly that on Confirm or Place. A build that costs more than the balance, or any build while the balance is negative, cannot be confirmed (no overdraft for building).
- **Running costs:** running lifts and standing apartments accrue their hourly cost every simulation step over game (calendar) time and are booked once per game hour in whole Taler, carrying the rounding remainder. Bookings may take the balance below zero. Lifts cost money only while their drive runs; there are no opening hours yet, so a running lift also costs at night.
- **Lift pass prices:** 1-, 3-, 5- and 7-day passes (defaults Tl 45, 120, 190, 250; 0 to 999) set in the Lift passes panel of the Resort menu and saved with the game. Since game-play-guest-amenities they are sold at sales points; game-play-lift-pass-types-periods adds the season pass and the price periods (§7).

### Implemented so far (game-play-finance-panel)

- **Categories:** every booking in the `Ledger` carries a `FinanceCategory` and, when it belongs to one, a structure. Income: Lift passes, Accommodation, Food & drink, Ski school, Rentals, Parking (game-play-parking-lot-upgrade), Other income. Expenses: Construction, Land & permits, Running costs, Wages, Research, Snowmaking, Loans (loan interest, overdraft interest and repayment fees since game-play-bank-loans), Other expenses. Financing (game-play-bank-loans): Loan received and Loan repaid, never income or expense. A refund is income in an expense category and lowers that expense. Inspection fees count as Running costs of the lift.
- **Running costs per structure:** the hourly booking is one balance change made of one part per structure (and a resort-wide part for parking and registered sources); each part carries its own rounding remainder.
- **Records:** `FinanceRecords` keeps totals per category and per structure for today, this month and the season year (1 November to 31 October), the closing balance of every day of the season year, and monthly results (earlier season years keep their 12 months). Saved with the game (format 24).
- **Lift-pass share:** at the day change the day's Lift passes income is shared over the lifts by rides times vertical rise in whole metres (remainder to the largest weight, ties to the lowest id). This only changes the per-structure figures.
- **Finance panel:** Resort menu, Finances: tabs Today, This month and Season, summary with Profit or Loss, one row per category with money, a balance line chart, a result-per-month bar chart (losses hatched below zero), and the structures sorted by operating profit (income minus running costs; build cost shown separately) with a flip button. Tapping a chart shows its value in a caption; tapping a structure row selects it and moves the camera there. Not yet: daily report, season summary, pricing panel, CSV export.

### Implemented so far (game-play-lift-pass-types-periods)

- **Season pass** as a fifth pass type (Tl 450 default) and **price periods** with a percentage each (50–200 %, steps of 5, default 100 %), applied to the 1/3/5/7-day passes at the moment of service (§7).
- **Season-pass sale** to local skiers once per season (base 40 × reputation factor × price acceptance), booked as Lift passes income; **holders** come as day visitors before the paying ones (0.1 of them on weekdays, 0.35 on Saturday and Sunday), take parking spaces and never buy a pass ([visitors.md](visitors.md) §6).
- **Sales counts** per pass type, today and this season.
- **Lift passes panel:** five rows with the price per day (or `= N.N day passes`), `Today Tl X` when the period changes the price and the sales; a Price periods section with date ranges, a demand preview (the period's base demand as a share of peak, not a forecast) and − / + by 5 %; "Today: Low period, until 31 January". The body scrolls; Apply and Cancel stay at the bottom.
- **Saving:** format 33 keeps the percentages, the sale, the counts and the holder flag; older saves load at 100 % with no holders and this season's sale still to come.

### Implemented so far (game-play-parking-roads-shuttle)

- **Infrastructure prices** (the `infrastructure` section of `balance.json`, `InfrastructurePrices.Default`): roads Tl 150 per metre to build and Tl 0.02 per metre per game hour to run (snow clearing); parking Tl 670 per space and Tl 0.135 per space per hour (moved to the `parking` section by game-play-parking-lot-upgrade, below); a bus stop Tl 15,000 and Tl 2 per hour; a bus Tl 120,000 and Tl 30 per hour. The valley road is free. Building books Construction; running costs are booked hourly with the other Running costs (resort-wide part).
- **Examples:** a default 40 × 25 m lot (60 spaces) costs Tl 40,200 plus any trees it clears and Tl 8.10 per hour; a 200 m road Tl 30,000 and Tl 4 per hour; a two-stop line with two buses Tl 270,000 and Tl 64 per hour.

### Implemented so far (game-play-parking-lot-upgrade)

- **Lot prices** (the `parking.types` section of `balance.json`, `PriceList.Parking`): a Parking lot costs Tl 0 base plus Tl 670 per space and runs at Tl 0.135 per space per hour; a Large parking lot costs Tl 60,000 base plus Tl 650 per space and runs at Tl 0.15 per space per hour (snow clearing). A default 80 × 50 m Large lot (240 spaces) costs Tl 216,000; the validator checks that a Large lot at its default size costs more than a Parking lot at its default size and runs dearer per space.
- **Parking fee:** one fee per car per day for the whole resort, a whole number from Tl 0 to Tl 50 (`parking.fee`, default Tl 2), set in the **Parking** section of the Lift passes panel (− / field / +, Apply and Cancel, hint "Visitors pay up to about Tl X"). A change applies to the next car that enters.
- **Willingness to pay:** the base willingness for the number of built lifts (any type, closed ones too) is piecewise linear through `parking.willingness` (Tl 3 at 1 lift, Tl 6 at 11, Tl 10 at 26; flat outside) and is multiplied by the group's price tolerance. A car whose visitors will not pay the fee drives on ([visitors.md](visitors.md) §6) and is a fee drive-on; more than 10 in one day (`parking.tooExpensiveWarning`, threshold 10, period 1 day) raise one "Parking too expensive" Warning with Show me and **Set parking fee**.
- **Parking income:** a car that reaches its bay pays the fee once, booked as **Parking** income (the category listed before Other income) with the lot it parked at, so it counts in the lot's income and profit. Tl 0 books nothing; cars that drive through or on pay nothing. A lot's details show its fee income and fee drive-ons today.
- **Saving:** format 37 keeps each lot's type, the fee, today's fee drive-ons per lot and for the resort, and the warning day; an older save loads with the default fee, no drive-ons and each lot typed by its size (Large when a side is over 60 m).

### Implemented so far (game-play-bank-loans)

- **Bank** (`Mogul.Simulation.Economy.Banking`): voluntary, rescue and administration loans, the credit limit and the bank ceiling, the collateral register, overdraft interest, the days below zero with their warnings, the rescue loan, the bankruptcy warning and administration, all driven by the game day change after the finance records (§3). The numbers are the `bank` section of `balance.json` (starter credit, collateral share, profit multiple, amount step, maximum loans, the rate per term, the early-repayment fee, the overdraft rate, the rescue extra points, term and top-up, the administration rate and term and the day counts 30, 20, 30 and 10).
- **Debt notifications** carry an **Open Bank** action; the spec's Critical ones use the HUD's Urgent severity.
- **Finance panel:** a Bank button next to the period tabs (with the warning icon while overdrawn, under a bankruptcy warning or in administration) and the Financing group with a caption that borrowing and repaying principal is not profit or loss.
- **Bank panel:** see §9; confirmations are an inline Confirm / Cancel row.
- **Saving:** format 34 keeps the loans, the debt state, the raised notifications and the collateral register; an older save loads with no loans, a count of 0 and its standing structures at their current list price plus the land of its bought areas.

## 13. Open questions

- Is "Taler" the right name, or should the currency be named after the region or the resort?
- Should the player be able to sell or lease out land and buildings, for example let a hotel chain build and run a hotel for a share of the profit?
- Should prices and wages rise over many seasons (inflation), or stay fixed?
- How harsh should bankruptcy be in the normal difficulty: game over, or a forced sale of assets?
