# Proposal

> GitHub issue: [#27 [Game] - Visitors stay away after the first lift, slope and accommodation are built](https://github.com/hexmasternl/mogul/issues/27)

## Why

A new game starts on 1 November 2026, but `game-play-visitor-spawning` gives the season a preparation phase with zero demand until an opening day on the first Saturday of December. A player who builds a first lift, a slope and an apartment therefore sees nobody for 34 game days. Even after that day a fresh resort (early-season demand 0.3, start reputation 20, reputation factor 0.54) gets only about one guest group every 8 days per small apartment. The game stalls right after the first build, which breaks the MVP loop of game plan §15.

The game has no opening day: it just starts, and guests should come as soon as there is something to ski and somewhere to sleep. A new resort should also draw more guests than its low reputation alone would, so that visitors are likelier to come in the first season.

## What Changes

- **No opening day, no preparation phase:** the season's demand starts on 1 November. The early-season phase (demand 0.3) runs from 1 November to 19 December in every season; the later phases are unchanged. The `OpeningDay` calculation and the `OpeningEarliestDecemberDay` tuning value are removed.
- **New-resort boost:** during the player's first season (1 November 2026 to 30 April 2027), stay-guest and day-visitor arrivals are multiplied by a new-resort factor. It starts at 3.0 on 1 November and falls linearly to 1.0 on 30 April 2027; from the second season on it is 1.0. It is applied on top of the season phase, the reputation factor and the day of the week.
- **Docs:** `docs/seasons.md` §6 loses the preparation phase and the player-chosen opening day, and `docs/visitors.md` describes the new-resort boost.

Out of scope: a player-chosen opening or closing day, a snow-base rule, a first-week guarantee, same-day arrivals, a readiness hint in the HUD, and changes to prices or reputation.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `visitor-arrivals` (introduced by `game-play-visitor-spawning`): "No visitors outside the season" no longer has a preparation phase; new requirements for the early season starting on 1 November and the new-resort boost.

## Impact

- **Depends on** `game-play-visitor-spawning` (the generator, `SeasonDemand`, the `visitor-arrivals` spec). Apply and archive after it, because the delta modifies a requirement that change adds.
- **Code:** `Mogul.Simulation.Visitors.SeasonDemand` (drop the preparation phase and `OpeningDay`), a new `NewResortDemand` (or a method on `SeasonDemand`) that gives the boost for a game day, `VisitorTuning` (`NewResortBoostStart = 3.0`, remove `OpeningEarliestDecemberDay`), and the two candidate formulas in `VisitorSystem.Generator`.
- **Saving:** none. The first season is fixed by the calendar's epoch (1 November 2026), so the boost follows from the game time.
- **Docs:** `docs/seasons.md` §6, `docs/visitors.md`.
- **Tests:** edit-mode tests for the demand table and the boost; a play-mode check of a November start.

## Assumptions & open questions

- **Assumption:** removing the opening day applies to every season, not only the first: each season's early-season phase starts on 1 November.
- **Assumption:** the boost fades linearly over the first season rather than stopping at once, so there is no sudden drop in guests in the middle of a season. Start value 3.0 roughly triples arrivals in November (about one group every 2 to 3 days per 6-bed apartment at start reputation) and is a tuning value.
- **Assumption:** the boost raises the number of candidates only. The price check still uses the real reputation factor, so overpricing is still punished.
- **Assumption:** the boost is tied to the first season of the game, not to a later area unlock or a new accommodation.
- **Open question:** is 3.0 the right start value? To be checked in play.
- **Open question:** should the HUD or the first-lift tutorial explain the boost ("Your new resort draws curious guests this season")?
