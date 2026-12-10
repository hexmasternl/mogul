# Design

## Context

Economic values live in about ten places in `Mogul.Simulation`:

| Where | What |
|---|---|
| `Economy/DefaultPrices` | lift station / per metre / running per hour, building build / running, tree, rock, m³, m², slope per metre, parking |
| `Session/GameSession.Economy` | `StartingBalanceTaler` (Tl 2,000,000) |
| `Accommodation/Options/AccommodationOptionTable` | option build and running costs |
| `Research/ResearchCatalogue` (`ResearchBudgetPresets`) | monthly budgets, `TalerPerPoint` |
| `Maintenance/MaintenanceSystem.Mechanics` | `WageTalerPerDay` (230) |
| `Economy/PassPrices` | default pass prices (45, 120, 190, 250), limits 0–999 |
| `Visitors/VisitorSystem.Retail` (`RentalPricing`) | default 25, expected 30, max 999 |
| `Visitors/VisitorTuning` (+ `VisitorSettings.asset`) | `ToleranceMin/Max`, `SaleChance`, `SaleMinTaler`, `SaleMaxTaler`, `ShopMargin` |
| `Visitors/Pricing` (`PriceBook`) | nightly price limits 0–9,999 |
| `Progression/AreaUnlockSettings` (+ asset) | land prices per area |

The research tree shows the pattern this change follows. It is a JSON `TextAsset` under `Content/Resources`, parsed with Newtonsoft (`ResearchTree.Parse`), checked by `ResearchTreeValidator` in the editor and development builds, and loaded lazily by `ResearchCatalogue.Tree`.

`CostCalculator` builds a `Quote` from labelled parts whose sum is the total. Tools show the total and the parts in the step bar and charge exactly the total. `BuildCardPrices` uses the same calculator.

## Goals / Non-Goals

**Goals**
- One data file is the only source of every economic number. A balancing pass is a data edit.
- Partial overrides merge over the base file, ready for later resort templates.
- One-off prices are round and computed in one place.
- A first rebalance, guarded by an automated reference-resort check.

**Non-Goals**
- Resort templates, difficulty levels, loans, pass types, peak pricing.
- Lift opening hours, grooming costs, new staff wages.
- Changing how visitors decide (value-for-money model). Only where its money numbers come from changes.
- Hot-reloading the file during a session.

## Decisions

### 1. File and shape

`game/Assets/Mogul/Content/Resources/Economy/balance.json`, loaded as `TextAsset` `Economy/balance`. Top-level sections, each an object:

```json
{
  "version": 1,
  "start": { "balanceTaler": 2000000 },
  "rounding": { "steps": [ { "from": 100000, "step": 1000 }, { "from": 1000, "step": 100 }, { "from": 0, "step": 10 } ] },
  "lifts": { "lift.tow.button": { "stationTaler": 40000, "perMetreTaler": 120, "runningPerHourTaler": 25 }, "...": {} },
  "buildings": { "<design id>": { "buildTaler": 400000, "runningPerHourTaler": 15 }, "...": {} },
  "options": { "sauna": { "buildTaler": 60000, "runningPerHourTaler": 120 }, "...": {} },
  "terrain": { "perTreeTaler": 150, "perRockTaler": 600, "perCubicMetreTaler": 8, "perSquareMetreTaler": 2, "perSlopeMetreTaler": 20 },
  "areas": { "lower-slopes": { "landTaler": 750000 }, "...": {} },
  "research": { "monthlyTaler": { "none": 0, "low": 20000, "medium": 50000, "high": 120000 }, "talerPerPoint": 1000 },
  "staff": { "mechanicWagePerDayTaler": 230 },
  "visitors": { "toleranceMin": 0.8, "toleranceMax": 1.3, "rentalExpectedTaler": 30, "shopSaleChance": 0.6, "shopSaleMinTaler": 10, "shopSaleMaxTaler": 80, "shopMargin": 0.25 },
  "playerPrices": {
    "liftPasses": { "pass-1d": 45, "pass-3d": 120, "pass-5d": 190, "pass-7d": 250, "min": 0, "max": 999 },
    "rental": { "default": 25, "min": 0, "max": 999 },
    "nightly": { "min": 0, "max": 9999 }
  }
}
```

The visitor tolerance and sale values above are placeholders. The file takes over whatever `VisitorSettings.asset` holds today, unchanged.

Lifts, buildings, options and areas are keyed by their stable catalogue ids, so an override can change one entry. Options use a stable kebab-case key per `AccommodationOption`. The parsed result is an immutable `BalanceParameters` with typed sections. `PriceList` is built from it.

*Why JSON in Resources rather than a ScriptableObject:* the issue asks for it, it matches `research-tree.json`, it diffs well, and the merge of partial overrides is natural on JSON objects. *Alternative:* a ScriptableObject with an override asset. Rejected because merging partial ScriptableObjects needs a custom "has value" wrapper for every field.

### 2. Loading and access

- `BalanceFile.Parse(string json)` turns JSON into `BalanceParameters`. Parse errors give a readable message with the JSON path.
- `BalanceFile.Merge(JObject baseDoc, JObject overrideDoc)` returns the merged document.
- `BalanceCatalogue.Shipped` loads the resource once, lazily, like `ResearchCatalogue.Tree`. It runs `BalanceValidator` in the editor and development builds and logs an error listing every problem.
- `GameSession` gets a `Balance` property (`[NotSaved]`, a rule of the game), set to `BalanceCatalogue.Shipped` when the session is created.
  - `Prices` becomes `Balance.Prices`.
  - `Ledger` starts at `Balance.Start.BalanceTaler`.
  - The systems that used constants get the values from `Balance`: maintenance wage, research presets, pass defaults and limits, rental pricing, price book limits, visitor money tuning, area land prices.
  - Tests can hand a session a different `BalanceParameters`.
- `DefaultPrices` stays as a thin façade (`DefaultPrices.List => BalanceCatalogue.Shipped.Prices`) so callers outside the session keep working. Its `const` values are removed. Tests read values from the list, not from constants.
- `ResearchBudgetPresets`, `AccommodationOptionTable` and the others keep their public methods but read from `BalanceParameters` (passed in, or `BalanceCatalogue.Shipped` for static callers). The non-money data stays in code: option names and which options a building type has.

### 3. Overrides (template-ready)

The merge is a deep merge on JSON objects:

- An object merges key by key.
- A scalar or array replaces the base value.
- A key in the override that the base file doesn't have is an error, so typos are caught.

Overriding `lifts.lift.tow.tbar.stationTaler` changes only that number. `BalanceFile.Load(baseJson, params string[] overrides)` applies overrides in order, then parses and validates.

Nothing in the game uses overrides yet. They exist so a later template change can ship `templates/<id>.json` with a few values and an id in the save.

### 4. Validator

`BalanceValidator.Check(BalanceParameters, catalogues)` returns a list of problem strings and checks:

- **Catalogue coverage:** every catalogue id has an entry:
  - lift types (tow, chair, detachable, gondola, cable car)
  - hotel, apartment, lodging, retail and parking designs
  - accommodation options
  - areas

  It also reports an entry for an unknown id.
- **Positive values:** every build price, station price, per-metre price and running cost is above zero. The starting balance is above zero.
- **Price order:** the `build-costs` "Bigger and more luxurious costs more" order holds:
  - lift tiers for station price, per metre and running cost
  - hotels and apartments: bigger above smaller, Luxurious above Regular
- **Rounding steps:** each step is positive, the `from` values descend, and the last `from` is 0.
- **Round fixed prices:** fixed one-off prices are already round by the steps:
  - building, option and land prices
  - the starting balance
  - default player prices

  This keeps a hand-edited value from showing as Tl 412,345 on a card.
- **Player prices:** each default lies between its min and max.

An edit-mode test runs the check on the shipped file and expects no problems. This replaces today's "every type is priced" test.

### 5. Price rounding

`PriceRounding` is built from the file's steps.

- `Round(long raw)` takes the step for `raw` (the first step whose `from` ≤ `raw`) and rounds half away from zero to a multiple of it.
- When `raw > 0` and the result is 0, the result is one step (Tl 10). A real cost never shows as free.
- A raw price of 0 stays 0.

Rounding happens once, on the final price:

- `CostCalculator` still computes raw parts as today. It then calls `PriceRounding.RoundQuote(rawParts)`, which:
  1. rounds the raw total to get the total
  2. takes the total's step
  3. rounds every part to that step
  4. adds the difference between the total and the sum of the rounded parts to the largest part
- So every displayed part is a multiple of the total's step, and the parts add up to the total.
- `Quote` keeps `RawTotalTaler` for tests and diagnostics. `TotalTaler` is the rounded total that is shown and charged.
- A part that rounds to 0 but had a raw amount (for example a few trees on a big lift) is still listed, shown as `included`, so the clearing stays visible.

Example, with the rebalanced T-bar (Tl 100,000 a station, Tl 250 a metre) on a 655 m line that clears 3 trees:

| Part | Raw | Shown |
|---|---|---|
| Stations | 200,000 | 200,000 |
| Line | 163,750 | 164,000 |
| Clearing | 450 | included |
| **Total** | **364,200** | **364,000** |

The total's step is 1,000. The rounded parts already add up to 364,000, so no difference goes to the largest part here.

Where rounding applies:

- every `CostCalculator` quote: lift lines, buildings, apartments, flattens and slopes
- accommodation option purchases
- `BuildCardPrices`, which uses the same quotes
- area land prices, which are already round by the validator

Where it doesn't apply:

- hourly running costs and their bookings
- research instalments
- income and sale amounts
- prices the player types in

*Alternative considered:* round each part and sum. Rejected: the issue asks for the final price to be rounded, and summing rounded parts drifts.

### 6. First rebalance

Targets, checked by an edit-mode `EconomyBalanceTests` that uses only the parsed shipped file and `CostCalculator`:

- **Affordable start:** the reference first resort costs at most 60% of the starting balance. The reference resort is:
  - two Button lifts of 400 m and one T-bar of 640 m, each clearing 20 trees
  - four slopes of 600 m, each with 100 trees, 5 rocks, 3,000 m² reshaped and 2,000 m³ moved
- **Pays its way:** the resort's daily running cost is at most the 1-day pass income of 100 day visitors at the default price. The daily cost is the three lifts running 24 h plus one mechanic.
- **Tiers to save for:**
  - a 1,000 m fixed-grip Double costs at least 25% of the starting balance
  - a 1,500 m Detachable Quad costs more than the starting balance

First-pass values (all lift build values are round):

| Lift | Station | Per metre | Running / h (was) |
|---|---|---|---|
| Button lift | 40,000 (50,000) | 120 (250) | 25 (60) |
| T-bar | 100,000 (150,000) | 250 (600) | 40 (90) |
| Double | 300,000 (400,000) | 700 (1,200) | 90 (200) |
| Triple | 380,000 (500,000) | 850 (1,500) | 110 (240) |
| Quad | 450,000 (600,000) | 1,000 (1,800) | 130 (280) |
| Detachable Quad | 1,800,000 (2,500,000) | 2,500 (4,000) | 250 (500) |
| Detachable Six | 2,200,000 (3,000,000) | 3,000 (4,800) | 320 (650) |
| Detachable Eight | 2,600,000 (3,600,000) | 3,500 (5,600) | 400 (800) |
| Gondola 8 | 3,000,000 (4,200,000) | 4,000 (6,400) | 480 (950) |
| Gondola 10 | 3,400,000 (4,800,000) | 4,500 (7,200) | 550 (1,100) |
| Cable car 80 | 4,500,000 (6,000,000) | 4,000 (6,000) | 600 (1,200) |
| Cable car 100 | 5,200,000 (6,500,000) | 4,400 (6,500) | 700 (1,400) |
| Cable car 150 | 6,500,000 (9,000,000) | 5,000 (7,500) | 900 (1,800) |

Terrain:

| Value | Now | Was |
|---|---|---|
| Per tree | 150 | 400 |
| Per rock | 600 | 1,500 |
| Per m³ | 8 | 25 |
| Per m² | 2 | 4 |
| Per slope metre | 20 | 30 |

Everything else keeps its value: buildings, options, land, research, wage, visitor money numbers and player price defaults. These are already round, and the issue's complaint is about lifts and slopes.

Worked check:

- **Build cost:**
  - Button lift, 400 m: 80,000 + 48,000 + 3,000 = Tl 131,000. Two of them: Tl 262,000.
  - T-bar, 640 m: 200,000 + 160,000 + 3,000 = Tl 363,000.
  - Each slope: 12,000 + 15,000 + 3,000 + 16,000 + 6,000 = Tl 52,000. Four: Tl 208,000.
  - Total about Tl 833,000, or 42% of Tl 2,000,000. The old numbers give about Tl 1.62 M, or 81%.
- **Daily cost:** 2 × 600 + 960 + 230 = Tl 2,390. That is below 100 × Tl 45 = Tl 4,500. The old numbers give Tl 5,270.
- **Tiers:**
  - Double, 1,000 m: Tl 1,300,000 (65%).
  - Detachable Quad, 1,500 m: Tl 7,350,000, well above the starting balance.

These are a starting point. The test guards the targets, not the exact values, so playtesting can tune within them.

### 7. Docs

`docs/financial.md` changes in four places:

- §3 states the starting balance comes from the balance file.
- §4 gets the rounding rule and the new lift and terrain values.
- §11 gets the reference resort numbers.
- The "Implemented so far" list points to `balance.json` instead of `DefaultPrices`.

`docs/engine.md` gets a short note on the `Content/Resources/Economy/` data file next to the research tree, if it lists data files.

## Risks / Trade-offs

- **Two sources for visitor numbers:** the money fields move from `VisitorSettings.asset` to the file. *Mitigation:* remove them from `VisitorTuning`, so nothing reads them twice. Tests that build a `VisitorTuning` get the money numbers from `BalanceParameters`.
- **Many tests use price constants.** *Mitigation:* the façade keeps `DefaultPrices.List`. Tests switch to reading values from it, done per area in the tasks. Exact-amount scenarios in other specs that quote old prices (for example "a 640 m T-bar is Tl 684,000") are updated where they live in code tests. Specs that only quote the balance (not a price) stay valid.
- **Rounding hides small costs:** a few trees on a large lift become `included`. *Trade-off accepted.* The tree count stays visible in the preview.
- **Rounding can move a price across the balance:** the affordability check uses the rounded total, which is what is charged, so the two always agree.
- **Rebalance may be too generous.** The area land prices and research costs are now relatively larger. *Mitigation:* the targets are a band, and the open questions ask for playtesting.

## Migration Plan

- No save format change. The balance is `NotSaved`.
- An older save loads with its stored balance and the new prices. Running costs from the next hour use the new rates.
- Rollback is reverting the file and code. Saves are unaffected.

## Open Questions

- Should hourly running costs shown in details panels also be round?
- Should lifts get opening hours so they stop costing at night, and should upkeep then gain a fixed daily part as the issue suggests?
- Starting balance: keep Tl 2,000,000 with cheaper lifts (chosen), or keep prices and raise the start?
- Should area land prices drop with the rest, now that the first lifts are cheaper? Left unchanged in this pass.
- Play-through result (task 5.4, automated as a money run in `FirstResortPlayThroughTests`):
  - The first resort costs Tl 833,000 to build: two 400 m Button lifts, a 640 m T-bar and four 600 m slopes. That leaves Tl 1,167,000 of the Tl 2,000,000 start.
  - Each day the lifts run 24 hours and one mechanic is paid: Tl 2,390 a day.
  - At 100 day passes of Tl 45 a day, the balance grows by Tl 2,110 a day, which is Tl 44,310 over three weeks.
  - No values were tuned after the run.
  - Still open: does the real visitor simulation bring about 100 pass buyers a day to a resort this size? That needs a hand playtest in the editor.
