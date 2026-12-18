# Design

## Context

Issue #115 asks for more accommodation income: about 40 Tl a night for a bare small cabin, up to about double when it is built out, and up to about 200 Tl for a large, fully built-out chalet, with guests accepting those prices at an ordinary reputation and spending left alone. The issue asks triage to first find where income gets lost.

How a night is earned today:

1. `GameSession.NightlyValueOf` picks a table by building kind (`NightlyValue` in `Simulation/Accommodation/Options/StarRating.cs`, constants from `docs/accomodations.md` §6 ÷ unit size) and looks it up at the building's stars. Chalets of every size share one value per guest.
2. `PriceBook.PriceOf` returns the player's price, or `DefaultFor(nightlyValue)`: the value rounded.
3. At 06:00 the generator draws `floor(free beds × ArrivalShare (0.12) × demand × reputation factor × Saturday + random)` candidates per accommodation (`VisitorSystem.Generator.cs`).
4. Each candidate draws a tolerance in [0.85, 1.25] and checks `PriceRules.Accepts`: price ≤ value × (reputation factor ÷ factor at reputation 50) × tolerance.
5. An accepted group pays price × guests × nights on arrival, booked as accommodation income (`VisitorSystem.Pay`).

Where the income goes:

- **The accept rule (main leak).** The resort starts at reputation 20 (`ResortValueTuning.StartReputation`). The factor is 0.3 + 1.2 × r / 100, so 0.54 at the start and 0.9 at 50: a ratio of 0.6. Willingness tops out at 0.6 × 1.25 = 0.75 × value, and the default price is 1.0 × value, so **every** candidate refuses until reputation is about 35. The first-week guarantee runs the same check, so it doesn't help. Players see refusal warnings and almost no accommodation income in the first weeks, exactly when they need it.
- **Reputation counted twice.** Step 3 already scales the number of candidates by the reputation factor (0.54 at the start). That is a fair effect of being unknown; the price check repeats it at full strength.
- **Booking is fine.** Income is booked once per stay on arrival (price × guests × nights); nothing is lost there, it is only lumpy.
- **Tables.** Chalets of every size share one value per guest, so size doesn't count. The type order is broken at the top: 5-star hotel 225 > 5-star chalet 200, 4-star guesthouse 130 > 5-star apartment 100. The values are code constants, against the `balance-parameters` rule.

## Goals / Non-Goals

**Goals**

- A new resort lets its beds at default prices: about half the candidates accept at the start reputation, about 6 in 10 at average reputation.
- Nightly values per guest come from `balance.json`, by type, chalet size and stars, and match the issue's anchors.
- The player sees per-guest and per-building figures in the details panel.

**Non-Goals**

- No change to spending: build costs, running costs, wages, option costs.
- No change to how many candidates arrive (ArrivalShare, demand, reputation factor on the candidate count) or to stay lengths.
- No change to how the stay is booked.
- No location, season-demand or personal-fit multipliers from `docs/accomodations.md` §6 (still later work).

## Decisions

### D1. Prices are per guest per night

The issue's anchors are read as per guest per night, the unit of the existing tables, the price row and the payment rule. The details panel labels the price "per guest" and adds a "Full house per night" row (price × beds), so the player sees both. Alternative rejected: per building, which would cut income to a fraction.

### D2. A softened price reputation multiplier

```
multiplier = 1 + w × (factor(reputation) ÷ factor(50) − 1)
willing    = nightly value × multiplier × tolerance
```

`w` is `visitors.priceReputationWeight` in `balance.json`, shipped at **0.1**:

| Reputation | Factor ratio | Multiplier | Share of tolerances [0.85, 1.25] that accept the default price |
| --- | --- | --- | --- |
| 20 (start) | 0.60 | 0.96 | ≈ 52% |
| 50 | 1.00 | 1.00 | 62.5% |
| 100 | 1.67 | 1.07 | ≈ 79% |

`w = 1` is today's rule, so the change is one tunable number. Alternatives considered:

- Dropping reputation from the price check altogether: simplest, but loses the "a famous resort can ask more" design of `docs/financial.md` §7.
- Raising the start reputation: changes demand, reviews and milestones far beyond this issue.
- Lowering default prices below the value: the issue wants the default to be the anchor price.

`PriceRules.WillingToPay`/`Accepts` keep their shape with the weight passed in (or read from the balance catalogue); the generator call site does not change otherwise.

### D3. Nightly value tables in `balance.json`

A new section, values per guest per night, index = stars (1–5); a missing star clamps to the nearest one present, as today:

```json
"accommodation": {
  "nightlyValuePerGuest": {
    "hotel":        { "1": 35, "2": 50, "3": 75, "4": 125, "5": 180 },
    "apartment":    { "1": 30, "2": 40, "3": 55, "4": 90,  "5": 150 },
    "guesthouse":   { "1": 35, "2": 45, "3": 70, "4": 110 },
    "hostel":       { "1": 35, "2": 45, "3": 60 },
    "chalet.small": { "2": 40, "3": 50, "4": 65,  "5": 80 },
    "chalet.medium":{ "2": 55, "3": 75, "4": 100, "5": 130 },
    "chalet.large": { "2": 75, "3": 110,"4": 150, "5": 200 }
  }
}
```

Hotels and apartments use one table each for both variants: the Luxurious variant already ranges 2–5 stars and Regular 1–4, so the variant shows through the stars. Values are whole Taler, so the default price equals the value.

`NightlyValue` becomes a lookup over the balance catalogue (`BalanceCatalogue.Shipped` plus overrides, like the other sections); `NightlyValueTable` and the ÷ 2 / ÷ 4 / ÷ 8 rule go. `GameSession.NightlyValueOf` passes the lodging size for chalets. The balance checker (`balance-parameters` "The balance file is checked") rejects a table with a missing type, a star outside 1–5, a non-positive value or a value that does not rise with the stars.

Why the others move little: today's tables already sit in the same 35–225 Tl range as the chalet anchors, so a single "proportional" factor would barely move them. They are adjusted only to restore the order of each type's top value: hostel 60 < guesthouse 110 < apartment 150 < hotel 180 < chalet 200.

### D4. Existing saves

Player-set prices are stored and stay as they are. A building the player never priced has a computed default, so it picks up the new value on load. Booked stays keep their `NightlyPriceTaler`. No save version bump is needed.

### D5. Balance tests

EditMode tests read the shipped file and check: the chalet anchors and the type order (`balance-parameters` "Accommodation price targets"); the accept share at reputations 20 and 50 computed analytically over the tolerance range ("New resorts can let their beds"); the accept rule scenarios with seeded groups. The test also logs, per lodging design, the full-house night income at the lowest and highest star next to its daily running cost, as input for the open question below; it does not assert it.

## Risks / Trade-offs

- **Hotels earn less at the top** (5-star 225 → 180 per guest) and guesthouses at 3–4 stars (75 → 70, 130 → 110). Accepted for the type order the issue asks for; with the accept fix their real income still rises from a near-zero start.
- **A small chalet earns less per guest at 2 stars** (50 → 40), as the issue's anchor asks. Its real income still rises because guests no longer refuse.
- **Lodging can't pay its own running costs** (see open questions). This change makes accommodation income real; it doesn't make every building profitable.
- Existing tests with hard-coded Tl 50 / 47.50 / 68.75 values must be updated; they guard the old tables, not behaviour.

## Assumptions & open questions

- **Per guest (assumption, D1).** Confirm the 40 / 80 / 200 Tl anchors are meant per guest per night.
- **"Large, luxurious chalet" = Large chalet at 5 stars (assumption).** Chalets have no Luxurious variant.
- **"Rescaled in proportion" read as "keep the order" (assumption, D3).** The team can retune the tables in `balance.json` without code.
- **Open: lodging running costs vs. income.** Buildings pay running costs 24 hours a day. At the new values and full occupancy: Small chalet 6 × 40 = 240 Tl a night vs. 720 Tl a day running; Small guesthouse 12 × 35 = 420 vs. 480; Small hostel 24 × 35 = 840 vs. 600. With spending unchanged (as the issue asks), most lodging can't pay for itself even when full; the resort's result then rests on the lift passes its guests buy. The issue's last criterion ("a typical early resort's daily income visibly covers its running costs") needs a team decision: lower lodging running costs (a spending change, outside this issue) or higher per-guest anchors. The balance test log (D5) gives the numbers.
- **Open: price reputation weight 0.1.** Tuned for about half of the groups accepting at the start reputation; revisit after play-testing.
