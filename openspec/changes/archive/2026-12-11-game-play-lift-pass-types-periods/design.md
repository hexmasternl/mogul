# Design

## Context

See proposal.md for the motivation. What exists on `development`:

- `Mogul.Simulation.Economy.PassPrices` holds four `PassType`s (ids `pass-1d`, `pass-3d`, `pass-5d`, `pass-7d`) in a fixed `int[4]`, with defaults and the 0–999 range from `balance.json` (`BalanceCatalogue.Shipped.PlayerPrices`). Saves key prices by id; unknown ids are ignored and missing ones get their default.
- `VisitorSystem.SellPasses` reads `world.PassPrices` (an array in 1/3/5/7 order), sells a 1-day pass to day visitors and `PassPlanner.Cheapest(daysLeft, prices)` to stay guests, sets `PassUntilDay`, books `FinanceCategory.LiftPasses` against the sales point and updates `PassSalesFigures` (served, Taler, wait). Visitors with `PassUntilDay >= day` skip the pass line (`NeedsPass`).
- `SeasonDemand.On(date, openingDay)` already encodes the season phase dates (early season, Christmas, January, February holidays, Easter window via `EasterSunday`, closing, spring) and their base demand.
- The day-visitor generator (`VisitorSystem.Generator.DayVisitors`) computes `wanted = catchment × phase × weekday × reputation`, capped by free parking, and makes groups that arrive between 08:00 and 10:00. Arrivals are made once a day (at 06:00, or when the resort opens later that day).
- `LiftPassesPanel` (UI Toolkit) builds one row per `PassPrices.Types` entry, keeps edits until Apply, and relies on the text-input guard to suspend shortcuts.

## Goals / Non-Goals

**Goals:**
- Pass types become a list that can grow (the season pass now, afternoon or beginner passes later) without breaking saves.
- One function decides the price period of a date, shared by pricing, the panel and later features (calendar, dynamic pricing).
- No change to today's income with default settings.

**Non-Goals:**
- A value-for-money decision at the sales point or in the day-visitor count.
- A separate "local" visitor kind with its own routine: holders reuse the day-visitor routine.

## Decisions

### 1. Season pass as a fifth `PassType` with a kind

`PassType` gains `Kind` (`Days` or `Season`); the season pass has id `pass-season`, `Days = 0`. `PassPrices` stores prices in an array sized from `Types.Count`. Code that needs the 1/3/5/7-day prices (`PassPlanner`, `world.PassPrices`) asks for the day passes only (`PassPrices.DayPassTypes`), so the planner never sees the season pass.

Alternative: a separate `SeasonPassPrice` field. Rejected: the panel, saving and sales counts already iterate over pass types, and later pass types follow the same path.

### 2. Price periods as percentages

New `PricePeriod` enum (`Low`, `Standard`, `Peak`) and static `PricePeriods.Of(DateTime)`, built on the same date rules as `SeasonDemand` (extract the shared phase lookup into one `SeasonPhases.Of(date)` returning the phase; `SeasonDemand` maps phase → demand, `PricePeriods` maps phase → period). `PassPrices` keeps `int[3]` percentages (50–200, steps of 5, default 100 from `balance.json`) and `EffectivePrice(id, date) = clamp(round_half_up(base × pct / 100))`; for the season pass it returns the base price.

Alternative: a full price table per period (three prices per pass). Rejected for now: 15 numbers are a lot of input for touch, and the issue asks for multipliers. A table can later replace the percentages without changing the period lookup.

The demand preview in the panel shows, per period, the min–max base demand of the phases it contains (from `SeasonDemand`), for example Peak 80–100 %, Standard 60 %, Low 25–50 %. It is a static preview, honest about not being a sales forecast.

### 3. Effective price at the moment of service

`SellPasses` gets the effective prices for today's date (`world.PassPrices` becomes the effective day-pass prices of the current date). Because the existing rule already uses the price at the moment of service, no extra state is needed: a stay guest pays the period of the day they are served, and later period changes do not touch them.

### 4. Season-pass sale and holders

A small `SeasonPasses` state in `Mogul.Simulation.Visitors`: `SeasonYear`, `Sold`, `PriceTaler`. In the daily arrivals step, before day visitors are made: if the date is in the season, on or before 31 December, `Sold` is not set for this `SeasonYear`, the resort is open and day visitors can come (parking lot and ski loop), run the sale: `Sold = round_half_up(base × reputationFactor × acceptance(ratio))`, book `Sold × price` as `LiftPasses` income with no structure, count it as `Sold` season passes this season. A new season (`SeasonYearOf(date)` changed) resets `Sold` to 0.

From the next day, the generator first places `round_half_up(Sold × visitRate(weekday))` holder visitors (`VisitorTuning.SeasonHolderWeekdayRate` 0.1, `SeasonHolderWeekendRate` 0.35 in `balance.json`) in groups at parking lots, with `IsSeasonHolder = true` and `PassUntilDay` = 30 April of the season, then the paying day visitors fill the remaining parking. Holders use the normal day-visitor routine; `NeedsPass` is false for them, so they never queue.

The reputation factor is the one the generator already uses for day visitors. The new-resort boost does not apply to the sale.

Alternative: sell season passes in the off-season build phase as `docs/financial.md` describes. Rejected for now because the off-season is not played yet; the sale moves there when it is.

### 5. Sales counts per pass type

`PassSalesCounts`: per pass id, `Today` and `Season` counts, reset at day change and at a new season; incremented in `SellPasses` for each pass in the bought combination, and by `Sold` for the season pass. Kept next to the per-sales-point figures, saved with them.

### 6. Panel

The Lift passes panel becomes a header, a scrollable body (`ScrollView`, touch scrolling) and a fixed footer with Apply / Cancel. Body sections: **Passes** (five rows: name, −, field, +, per-day or `= N.N day passes`, `Today Tl X` when it differs, sold today / season) and **Price periods** (three rows: name, date ranges in words, demand preview, −, percentage, +), and a line "Today: Low period, until 31 January". Pending edits of prices and percentages are applied together on Apply.

### 7. Saving

`SaveFormat.Current` + 1. New fields: period percentages, season pass price (already keyed by id, so only the default handling matters), `SeasonPasses` state, per-type counts, `IsSeasonHolder` per visitor. Older saves: percentages 100, season price default, `Sold` unset for the current season (so the sale runs at the next arrivals if conditions hold), no holders, counts 0.

## Risks / Trade-offs

- [Holders add riders and parking use with no daily income, which can lower a small resort's daily pass income on weekends] → defaults keep the holder count modest (about 30 at default price and average reputation); balance tests (`EconomyBalanceTests`, `FirstResortPlayThroughTests`) are checked and only their expected numbers adjusted where holders change them, with a note in the PR.
- [Players set peak to 200 % with no downside, because visitors never refuse a pass yet] → recorded as an open question; the value-for-money follow-up gives prices a cost. Until then the 200 % cap limits the effect.
- [A shared phase lookup refactor of `SeasonDemand` could change demand] → existing `SeasonDemand` tests must pass unchanged.
- [Other open changes also bump `SaveFormat.Current`] → take the next free number when applying.

## Migration Plan

Saves migrate on load as in §7. No rollback needed beyond reverting the change; a save written by the new version does not load in an older build (as with every format bump).

## Open Questions

- Default peak and low percentages once a balance pass has looked at them (the spec allows any default in range; 100 % for now).
- Exact holder visit rates and base number, to be tuned in play.
