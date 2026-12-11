# Proposal

> GitHub issue: [#48 [Game] - Season pass and peak/standard/low lift-pass price periods](https://github.com/hexmasternl/mogul/issues/48)

## Why

Game plan §8 promises day, week and season passes whose prices the player sets, and `docs/financial.md` §7 and `docs/seasons.md` §6 say prices are set per period (peak, standard, low). Today the resort sells only 1-, 3-, 5- and 7-day passes at one price all season, there are no season passes or local skiers, and the player cannot see which pass sells. The Christmas rush pays the same as a quiet January week, so pricing has no seasonal decision in it.

## What Changes

- **Season pass (new pass type):** a fifth pass with its own price (default Tl 450, 0–999) and a stable id. The 1/3/5/7-day passes stay as they are.
- **Local season-pass holders (new):** once per season, on the first open day on which day visitors can come (a parking lot and a ski loop exist), at the latest 31 December, local skiers buy season passes. The number depends on reputation and on the season price compared to the standard 1-day price. The income is lift-pass income. Each day some holders come as day visitors (more at weekends), take parking spaces and skip the pass line.
- **Price periods (new):** every season date falls in **peak** (Christmas and New Year, February holidays, Easter weeks), **standard** (spring skiing) or **low** (early season, January, closing weeks). Each period has a percentage (50–200 %, 5 % steps, default 100 %). A 1/3/5/7-day pass costs its base price × today's percentage, rounded, limited to 0–999. The season pass ignores periods.
- **Sales use the period price:** day visitors and stay guests pay the period price of the moment they are served; stay guests still choose the cheapest combination, now at those prices.
- **Sales counts per pass type:** sold today and this season, for each of the five types.
- **Lift passes panel:** season pass row; a Price periods section (percentage with − / +, date ranges, expected demand as a share of peak); today's period and when it changes; today's effective price and the sales counts per pass. Scrolls when it does not fit.
- **Saving:** season price, period percentages, this season's holders and the counts are saved; older saves load with defaults and no holders. The save format goes up one version.

Out of scope: child/senior/family/group discounts (visitors have no age yet); afternoon, beginner, pedestrian, 6- and 14-day passes; refusing a pass for poor value for money and the day-visitor price factor; off-season season-pass sales; dynamic pricing; the general pricing panel of `docs/financial.md` §8.

## Capabilities

### New Capabilities

- `lift-pass-periods`: the peak / standard / low period of each season date, the player's percentage per period, the effective pass price on a date, and how they are saved.
- `season-passes`: the season pass sale to local skiers once per season, how many buy, holders coming as day visitors without buying passes, and saving the holders.

### Modified Capabilities

- `lift-pass-pricing`: five pass types instead of four; the Lift passes panel gains the season pass, the Price periods section, today's period and effective prices, and sales counts.
- `lift-pass-sales`: passes are sold at the period price of the moment of service; season-pass holders buy nothing; sales are counted per pass type.

## Impact

- **Depends on:** `game-economy-balance-parameters` (applied, not yet archived): new defaults and tuning (season price, period range, holder base, visit rates, price-ratio curve) go into `balance.json` through `BalanceCatalogue`.
- **Code:** `Mogul.Simulation.Economy` (`PassPrices` gains the season pass and period percentages, new `PricePeriods` reusing the dates in `SeasonDemand`), `Mogul.Simulation.Visitors` (`SellPasses` uses effective prices and per-type counts; new season-pass sale and holder arrivals in the generator; `PassUntilDay` for holders), `Mogul.UI.Hud.LiftPassesPanel` and its UXML/USS, saving (`SaveFormat` + 1, `VisitorSnapshots`).
- **Docs:** `docs/financial.md` §7 and §12, `docs/seasons.md` §6 and §9, `docs/visitors.md` §6 and §7.
- **Balance:** with all percentages at 100 % the existing targets (100 day visitors × Tl 45 for the reference resort) are unchanged; holders add riders and parking use without extra daily income, which the balance tests must allow for.
- **Scope:** after the MVP (`docs/seasons.md` §9, `docs/financial.md` §12).

## Assumptions & open questions

- **Assumption:** "week" pass is the existing 7-day pass; the issue's 6-day pass is not added.
- **Assumption:** periods are percentages on one base price per pass (the issue's "price multipliers"), not a price table per period.
- **Assumption:** all percentages default to 100 % so existing balance stays as it is until the team picks peak and low defaults.
- **Assumption:** period dates follow the season phases of `docs/seasons.md` §6 (as `SeasonDemand` implements them).
- **Assumption:** the "preview of expected demand" is the period's base demand as a share of peak, not a sales forecast; a forecast needs the value-for-money model.
- **Assumption:** season passes are sold on the season's first open, ready day (until 31 December) because the off-season is not played yet.
- **Assumption:** holders are extra day visitors (they use parking) rather than a share of the paying day visitors.
- **Assumption:** child/senior discounts wait until visitors have an age.
- **Open:** default peak and low percentages (for example 115 % and 85 %)?
- **Open:** should the value-for-money refusal at the pass office come next, with its own balance pass?
- **Open:** when do visitors get an age, so discounts can follow?
