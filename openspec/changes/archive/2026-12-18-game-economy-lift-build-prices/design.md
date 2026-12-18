# Design

## Context

- Lift prices live in `balance.json` under `lifts`, one entry per lift type with `stationTaler`, `perMetreTaler` and `runningPerHourTaler` (`balance-parameters`). `PriceList` and `CostCalculator` turn them into a line price (`build-costs` "Lift price follows its length"), rounded once on the total (`price-rounding`).
- `BalanceValidator` checks the tier order (Button lift < T-bar < Double < Triple < Quad < Detachable Quad < Six < Eight < Gondola 8 < Gondola 10) per station price, price per metre and running cost. Station and per-metre prices are not in the "must be round" list; only totals are rounded.
- Targets that read lift prices:
  - `balance-parameters` "First balance targets": reference first resort at most 60 % of the start; 1,000 m Double at least 25 % of the start; 1,500 m Detachable Quad above the start.
  - `starter-resort-economy` "Growth stays a challenge" (change `game-economy-early-game-balance`, implemented, not yet archived): first-season result below a 1,000 m Double. `StarterResortTargets.CapDoubleLengthM` and `DoublePriceTaler`.
- Measured first season (`docs/financial.md` §11): result Tl 951,821; the whole starter resort costs Tl 1,379,000 to build.
- Derived prices: lift upgrades (share of the line price), replacement (new line minus 20 % salvage of the old), demolition (refund from recorded build value; fee 5 %, at least Tl 5,000).

## Goals / Non-Goals

**Goals:**
- Every lift costs half as much to build, at any length.
- All existing balance checks and targets stay green, with the growth cap adjusted where halving makes it meaningless.

**Non-Goals:**
- Changing lift running costs, clearing, terrain, slope or building prices.
- Changing the upgrade, replacement or demolition formulas.
- Re-tuning visitors or pass prices.

## Decisions

### D1. Halve both price parts in the balance file

Halve `stationTaler` and `perMetreTaler` of all 13 lift types. Halving both keeps each line at exactly half its old price before clearing and rounding, and keeps the tier order (a uniform scale preserves every comparison). Odd halves are fine: the T-bar's Tl 125 per metre and the Detachable Quad's Tl 1,250 are not on the rounding steps, but only totals are rounded.

| Lift | Station | Per metre |
| --- | --- | --- |
| Button lift | 20,000 | 60 |
| T-bar | 50,000 | 125 |
| Double chair | 150,000 | 350 |
| Triple chair | 190,000 | 425 |
| Quad chair | 225,000 | 500 |
| Detachable Quad | 900,000 | 1,250 |
| Detachable Six | 1,100,000 | 1,500 |
| Detachable Eight | 1,300,000 | 1,750 |
| Gondola 8 | 1,500,000 | 2,000 |
| Gondola 10 | 1,700,000 | 2,250 |
| Cable car 80 | 2,250,000 | 2,000 |
| Cable car 100 | 2,600,000 | 2,200 |
| Cable car 150 | 3,250,000 | 2,500 |

*Alternative considered:* halve only the per-metre price. Rejected: short lifts would barely get cheaper, and the issue asks for half the price.

*Alternative considered:* a global "lift price factor" of 0.5 in code or in the balance file. Rejected: it adds a second place where lift prices are decided; the balance file is meant to hold the actual values.

### D2. Existing targets, checked by hand

| Target | Before | After | Required |
| --- | --- | --- | --- |
| Reference first resort (lifts and slopes) | Tl 833,000 (42 %) | about Tl 525,000 (26 %) | at most 60 % |
| 1,000 m Double | Tl 1,300,000 (65 %) | Tl 650,000 (32.5 %) | at least 25 % |
| 1,500 m Detachable Quad | Tl 7,350,000 | Tl 3,675,000 | above Tl 2,000,000 |
| Simulated starter resort build | Tl 1,379,000 (69 %) | about Tl 1,071,000 (54 %) | at most 80 % |

Running costs are unchanged, so "Pays its way", the season income ratio and the positive-day share are unaffected.

### D3. Move the growth cap to a 1,500 m Detachable Quad

The halved 1,000 m Double (Tl 650,000) is below the measured first-season result (Tl 951,821), so "Not a cash machine" would fail. Being able to afford a first chairlift after one season is the point of the issue, so the cap moves instead of the economy. The new cap is the price of a 1,500 m Detachable Quad (Tl 3,675,000), the lift "something to save up for" already names, so both targets talk about the same big goal. `StarterResortTargets` swaps `CapDoubleLengthM` / `DoublePriceTaler` for a Detachable Quad length of 1,500 m and its price, and the target name becomes "Season result below a 1,500 m Detachable Quad".

*Alternative considered:* a 1,000 m fixed-grip Quad (Tl 950,000 after halving). Rejected: it sits on top of the measured result and would make the test flaky with any tuning.

*Alternative considered:* a share of the starting balance. Kept as an open question; a lift price keeps the target tied to what the player actually saves for.

### D4. Built lifts keep their build value

Lifts already built keep the build value recorded when they were built (`structure-demolition` "Build value is recorded"). Nothing is migrated. A lift from a save without a recorded build value uses today's (halved) price, as the existing fallback says. Demolishing an old lift and rebuilding it does not make money: the refund is at most 50 % of the old price minus the 5 % fee, which is below the new price (50 % of the old).

## Risks / Trade-offs

- **Economy looser.** Cheaper lifts make expansion faster and may make the mid game too easy. → The 1,500 m Detachable Quad still costs more than the start, and running costs stay; the starter resort run and a playtest show whether running costs need a rise later.
- **Hard-coded prices in tests.** Tests that assert today's prices break. → Task 2 finds and updates them; prefer reading the balance file over literals.
- **Docs drift.** `docs/financial.md` quotes many lift prices. → Task 3 updates them together.

## Migration Plan

No save format change. A loaded game uses the new prices for new builds, upgrades and replacements; built lifts keep their recorded build value.

## Open Questions

- Is a 1,500 m Detachable Quad the right cap for "growth stays a challenge", or should it be a share of the starting balance?
- Should lift running costs rise to keep the economy tight now that building is cheaper?
