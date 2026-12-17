# Proposal

> GitHub issue: [#140 Lifts are too expensive: halve lift build prices](https://github.com/hexmasternl/mogul/issues/140)

## Why

Building a new lift costs too much: after the first lifts the player waits a long time for every next one, so the core loop of game plan §4 (build, earn, expand) feels slow. Playtesting asked for lift build prices at half of today's. Today a 1,000 m Double (Tl 1,300,000) is more than the starter resort earns in a whole first season (about Tl 952,000, `docs/financial.md` §11), so the first real chairlift is more than a season away.

## What Changes

- **Lift build prices halved.** In `balance.json`, every lift type's `stationTaler` and `perMetreTaler` is set to half of its current value (Button lift through Cable car 150). Lift running costs, tree clearing, slope, terrain and building prices stay as they are.
- **Pinned shipped prices.** A new `balance-parameters` requirement states the shipped lift prices through three reference lines (640 m T-bar Tl 180,000; 1,000 m Double Tl 650,000; 1,500 m Detachable Quad Tl 3,675,000), so the cut is checked and does not drift back.
- **Growth cap moved.** The starter resort's "growth stays a challenge" target compared the first-season result with a 1,000 m Double; at the halved price (Tl 650,000) the measured result (about Tl 952,000) would fail it. The cap becomes the price of a 1,500 m Detachable Quad, the lift "something to save up for" already uses. `StarterResortTargets` changes to match.
- **Follow-on prices.** Lift upgrades (a share of the line price), lift replacement (new line minus salvage) and the demolition fee (5 % of build value) follow the lift price without code changes. Lifts already built keep their recorded build value.
- **Docs.** `docs/financial.md` §5 price table and examples and §11 (first season) are updated.
- **BREAKING** (balance): lifts cost half as much to build; existing saves keep their balance and the build values of lifts already built.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `balance-parameters`: adds "Lift build prices", pinning the halved shipped lift prices through reference lines and checking the existing targets still hold with them.
- `starter-resort-economy`: "Growth stays a challenge" caps the first-season result at the price of a 1,500 m Detachable Quad instead of a 1,000 m Double.

## Impact

- **Data:** `game/Assets/Mogul/Content/Resources/Economy/balance.json` (`lifts` section).
- **Code:** `Editor/Balance/StarterResortTargets.cs` (cap lift and its name); tests that hard-code today's lift prices (for example `EconomyBalanceTests`, `BuildCostTests`, `FirstResortPlayThroughTests`, lift upgrade, replacement and demolition tests) are updated to the new values or made to read the balance file.
- **Docs:** `docs/financial.md` §5 and §11.
- **Dependencies:** apply after `game-economy-early-game-balance` (#132) is archived, because this change modifies its `starter-resort-economy` capability and its updated "First balance targets".
- **Saves:** no format change. Balance values are read at session start; recorded build values stay as paid.

## Assumptions & open questions

- **Assumption:** "half the price of building lifts" covers every lift type (tow lifts, chairlifts, detachables, gondolas, cable cars), not only the starter lifts.
- **Assumption:** both parts of a lift's price, per station and per metre, are halved, so every line costs exactly half before clearing and rounding.
- **Assumption:** lift running costs per hour stay unchanged; the issue is about building.
- **Assumption:** tree clearing in the lift corridor keeps Tl 150 per tree, because that price is shared with slopes, buildings and terrain edits.
- **Assumption:** upgrades, replacement and the demolition fee halving with the lift price is wanted.
- **Assumption:** lifts built before the change keep their recorded build value, so their demolition refund reflects what was paid. Demolishing and rebuilding still never makes money (refund at most 50 % of the old price, minus the fee, is below the new price).
- **Open question:** is a 1,500 m Detachable Quad the right bar for "growth stays a challenge", or should the cap become a share of the starting balance?
- **Open question:** with cheaper lifts, should lift running costs rise to keep the economy tight? Not part of this change; the starter resort season run shows whether it is needed.
