# Proposal

> GitHub issue: [#115 [Game] - Raise accommodation income: guests accept default prices at a new resort, nightly values by size (chalets ≈40–200 Tl per guest)](https://github.com/hexmasternl/mogul/issues/115)

## Why

Accommodation earns far less in play than its price tables promise, so a young resort's income does not keep up with spending that otherwise feels right. Triage found the main leak in the price check, not in the tables: a new resort starts at reputation 20, and the accept rule scales what a guest will pay by the reputation factor relative to an average resort (0.54 ÷ 0.9 = 0.6). With a tolerance of at most 1.25, no group will pay more than 75% of the nightly value, while a new building's default price *is* the nightly value. Until reputation reaches about 35, **every** stay-guest candidate refuses the default price, and even at reputation 50 only about 6 in 10 accept. Low reputation is already punished once by fewer arriving candidates (the generator multiplies candidates by the same reputation factor); the price check punishes it a second time, hard.

On top of that, the nightly values are code constants (against the `balance-parameters` rule that every economic value lives in `balance.json`), every chalet size has the same value per guest so size does not count, and the type order is broken at the top (a 5-star hotel is worth more per guest than a 5-star chalet, a 4-star guesthouse more than a 5-star apartment).

## What Changes

- **Price check is milder about reputation.** What a group will pay becomes nightly value × a *price reputation multiplier* × tolerance, where the multiplier is `1 + weight × (reputation factor ÷ average factor − 1)` with the weight in `balance.json` (0.1 to start). At the start reputation (20) about half the groups accept a default price, at average reputation about 6 in 10, and a famous resort can still ask a little more. Reputation keeps its full effect on *how many* candidates come.
- **Nightly values move to `balance.json`.** Per guest per night, by type, by size for chalets, and by stars. The code reads them from the balance catalogue and keeps no copy.
- **New nightly value tables** (per guest per night):
  - Chalets by size: Small 40 → 80 Tl (2 to 5 stars), Medium 55 → 130 Tl, Large 75 → 200 Tl. A bare small chalet asks about 40 Tl, a fully built-out one about double, a fully built-out large chalet about 200 Tl.
  - Other types adjusted only where needed so the order of each type's top value is hostel < guesthouse < apartment < hotel < chalet: hostel unchanged (35 / 45 / 60), guesthouse 35 → 110, apartment 30 → 150, hotel 35 → 180.
  - A new building's default price still is its nightly value rounded, so the player earns these prices without tuning by hand.
- **The panel says what the number means.** The price row reads "Nightly price per guest" and a new "Full house per night" row shows price × beds, so the player sees both the per-guest and the per-building figure.
- **Balance check.** An automated test checks the anchor prices, the type order, and that at the start reputation at least half of the stay-guest candidates accept a default price.
- Spending (build costs, running costs, wages) is unchanged.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `accommodation-pricing`: the accept rule uses the price reputation multiplier; the new-chalet scenario starts at Tl 40; the price row shows "per guest" and the full-house figure.
- `accommodation-options`: the nightly value per guest comes from the balance file's tables instead of the `docs/accomodations.md` §6 base values ÷ unit size.
- `lodging-guests`: new nightly value table per lodging type, with chalet values by size.
- `balance-parameters`: the balance file also holds the nightly value tables and the price reputation weight; new balance targets for accommodation prices.

## Impact

- Code: `Simulation/Accommodation/Options/StarRating.cs` (`NightlyValue`), `Simulation/Session/GameSession.Accommodation.cs` (`NightlyValueOf`, by size), `Simulation/Visitors/Pricing.cs` (`PriceRules`), `Simulation/Visitors/VisitorSystem.Generator.cs` (price check call), `Simulation/Economy/Balance/` (catalogue, parser, checks), `UI/Details/AccommodationDetailsContent.cs`.
- Data: `Content/Resources/Economy/balance.json` gets an `accommodation` section and `visitors.priceReputationWeight`.
- Tests: EditMode tests for the tables, the accept rule and balance targets; existing tests that assume Tl 50 chalets, Tl 47.50 guesthouses or a value-÷-unit-size rule need their expected numbers updated.
- Docs: `docs/accomodations.md` §6 and `docs/financial.md` §7 follow the new tables and accept rule.
- Saves: prices the player set are kept as they are. A building the player never priced picks up the new default automatically (the default is computed, not stored). Stays already booked keep the price they were booked at.

## Assumptions & open questions

- **Per guest, not per building (assumption).** The issue's 40 / 80 / 200 Tl are read as per guest per night: that is the unit of the existing tables, the price row and the payment rule, and the issue's own notes compare them with the 50–200 Tl per guest of today's chalet table. A per-building reading (40 Tl for a whole cabin) would cut income, the opposite of what the issue asks. The panel now shows both figures so the player is never unsure.
- **"Large, luxurious chalet" = a Large chalet at 5 stars (assumption).** Chalets have no Regular/Luxurious variant; "luxurious, fully built out" is read as all options enabled.
- **"Rescaled in proportion" (assumption).** Today's tables already sit in the 35–225 Tl per guest range of the new chalet anchors, so the other types are only adjusted where the order hostel < guesthouse < apartment < hotel < chalet was broken (by top value), rather than scaled by one factor. The values are data, so the team can retune them without code.
- **Open question: lodging running costs vs. nightly income.** Buildings pay running costs around the clock. A small chalet costs 30 Tl/h = 720 Tl a day, while 6 guests at 40 Tl bring at most 240 Tl a night. A small guesthouse (480 Tl a day) brings at most 420 Tl at 1 star, a small hostel (600 Tl a day) at most 840 Tl. With the issue's anchors and unchanged spending, single lodging buildings can't pay for themselves even when full. The issue's last criterion ("a typical early resort's daily income visibly covers its running costs") then depends on lift-pass income and occupancy. This change fixes the refusal leak, which is what made accommodation income collapse, and leaves the cost question to the team: either lodging running costs come down (out of scope here: the issue says spending stays), or the per-guest anchors go up. The balance test reports the full-house margin per lodging design so the decision can be made from numbers.
- **Open question: weight 0.1.** The price reputation weight is chosen so that about half the groups accept a default price at the start reputation. A higher weight makes reputation matter more for prices; the team may want to tune it after play-testing.
