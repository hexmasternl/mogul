# Proposal

> GitHub issue: [#27 [Game] - Visitors stay away after the first lift, slope and accommodation are built](https://github.com/hexmasternl/mogul/issues/27)

## Why

A new game starts on 1 November 2026, and `game-play-visitor-spawning` fixes the opening day at the first Saturday of December, with no visitors in the preparation phase before it. A player who builds a first lift, a slope and an apartment therefore sees nobody for 34 game days, and even after the opening day a fresh resort (early-season demand 0.3, start reputation 20) gets only about one guest group every week per small apartment. The game stalls right after the first build, which breaks the MVP loop of game plan §15 (arrive, ride, ski down, leave, and lift-pass income). The resort should open as soon as it can actually take visitors.

## What Changes

- **Early opening:** the resort opens on the first game day on which it has a ski loop (the existing rule: a lift whose top connects to a slope that leads back to a lift) and at least one apartment, hotel or parking lot. When that day is before the first Saturday of December, it becomes the season's opening day. Without it, the opening day stays the first Saturday of December.
- **Opening-phase demand:** from an early opening day until 19 December, the season demand is the early-season demand (0.3). The later phases are unchanged.
- **Same-day arrivals:** when the resort opens during the day, the day's arrivals are generated at once instead of at the next 06:00. Stay guests arrive between the current time and 20:00; day visitors only when it is before 10:00 and there is a parking lot.
- **First guests guaranteed:** for the first 7 days from the opening day, at least one stay-guest group arrives each day when there are free beds and the guests accept the nightly price.
- **Opening notification:** one Info notification announces that the resort is open, with **Show me** at the first accommodation that receives guests (or the parking lot).
- **Stays open:** once open, the resort stays open for the rest of the season, also if the loop is broken later.
- **Saving:** the opening day is saved; older saves load with the opening day worked out from these rules.

Out of scope: a player-chosen opening and closing day (seasons.md §6), a snow-base check, a readiness checklist in the HUD, tutorial text, and changes to prices or reputation.

## Capabilities

### New Capabilities

- `resort-opening`: when the resort opens for the season (early opening on readiness, the first-Saturday fallback, staying open), the same-day arrivals on opening, the first-week guest guarantee, the opening notification and saving the opening day.

### Modified Capabilities

- `visitor-arrivals` (introduced by `game-play-visitor-spawning`): "No visitors outside the season" now uses the resort's opening day instead of the fixed first Saturday of December.

## Impact

- **Depends on** `game-play-visitor-spawning` (the generator, the ski-loop rule, the visitor-arrivals spec), `game-hud-time-of-day` (calendar), `game-resort-value` (reputation) and `game-play-slope-creator` (slopes). Apply and archive after `game-play-visitor-spawning`, because the `visitor-arrivals` delta modifies a requirement that change adds.
- **Code:**
  - `Mogul.Simulation.Visitors`: `SeasonDemand` takes the resort's opening day; a new `SeasonOpening` state (opening day, opened flag, guarantee days left) is checked when the network or buildings change and at each generation; `VisitorSystem` runs a same-day generation on opening and applies the guarantee.
  - `Mogul.Simulation.Saving`: the opening state in `SaveSnapshot`, with a format version bump and a migration for older saves.
  - Notifications: the opening Info notification with a world location (uses the existing Show me support).
- **Docs:** `docs/seasons.md` §6 (preparation phase: the resort opens early once it is ready) and `docs/visitors.md` (arrivals on the opening day and the first-week guarantee).
- **Tests:** edit-mode tests for every rule; a play-mode test of the November scenario.

## Assumptions & open questions

- **Assumption:** "first lift, slope and accommodations" in the issue means the existing ski-loop rule plus at least one apartment or hotel. A parking lot alone also counts, because day visitors then have somewhere to arrive.
- **Assumption:** opening early uses the early-season demand (0.3) and has no snow-base check. Snowmaking and a snow-base rule come later.
- **Assumption:** the guarantee is one stay-guest group a day for 7 days from the opening day. A refused price still counts as a refusal (and can raise the existing price Warning), so overpricing is still punished.
- **Assumption:** the resort stays open for the rest of the season once it has opened, even when the loop is broken; visitors then stay in, as today.
- **Assumption:** the guarantee also applies when the resort opens on the first Saturday of December without an early opening, so every resort gets the same visible start.
- **Open question:** should the player choose the opening day (and be able to stay closed) as seasons.md §6 describes? Left to a later change.
- **Open question:** should the HUD show a readiness hint ("Build a slope back to the lift", "Build an apartment, hotel or parking lot") while the resort is not open? It fits better with the first-lift tutorial.
- **Open question:** is a guarantee of one group a day enough, or should a new resort have a higher early demand?
