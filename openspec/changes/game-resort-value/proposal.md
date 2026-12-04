# Proposal

> GitHub issue: [#18 [GAME] - Resort value: how visitors rate the resort, reputation and its effect on arrivals](https://github.com/hexmasternl/mogul/issues/18)

## Why

The game plan (§9) says guest satisfaction drives **reputation**, and reputation drives how many and which guests arrive. Several docs already lean on it: `visitors.md` §6 multiplies day visitors by a reputation factor of 0.3 to 1.5, `financial.md` §7 uses it in the lift-pass value, and `simulator.md` §11 updates it nightly. But no doc defines how the resort as a whole is valued, and nothing in the code holds a value or a reputation. The player has no measurable answer to "is my resort good, and what is holding it back?". This change defines that calculation carefully, documents it, and builds it, so that the coming visitor simulation and economy (#17) can plug into it.

## What Changes

- A **resort value model** in the simulation. It is pure and deterministic, and it is recalculated each night and whenever the resort changes. It has three layers:
  - **Factor scores** (0–100), each with its own documented formula:
    - Terrain
    - Lift service
    - Piste quality
    - Snow conditions
    - Food & drink
    - Accommodation
    - Services
    - Value for money
  - **Visitor segments**: the five skill levels × four budgets, plus a **freerider** profile of about 5% of visitors. Freeriders value ungroomed pistes, moguls and powder. Each segment weighs the factors differently. Shortfalls against a segment's expectations cost more than surpluses earn. The result is a **segment appeal** (0–100) for each segment.
  - **Resort value**: the share-weighted mean of the segment appeals (0–100). It is shown as a score, a label and 1–5 stars, together with the **top reasons** that hold it back.
- Factors whose game system doesn't exist yet (pistes, restaurants, services, prices) report **"not available yet"**. They are left out of the weighting instead of scoring 0, and they switch on as their systems arrive.
- **Reputation** (0–100):
  - It starts as "unknown" (20).
  - Each night it moves towards a target made from the resort value and, once visitors exist, their day ratings.
  - It falls about twice as fast as it rises.
  - It is saved with the game.
- **Contracts for the visitor simulation**: the visitor generator and agents will read these:
  - the reputation factor, 0.3–1.5 (`visitors.md` §6)
  - per-segment arrival weights
  - an early-leave rule for unsatisfied visitors
- A **Resort value panel**, opened from a new **Resort value** entry in the Resort menu. It shows:
  - score, stars and label
  - reputation and its 7-day trend
  - every factor, with its score and an expandable explanation
  - the top three reasons
  It works fully by tap or click, with no hover-only information.
- **Documentation**: a new `docs/resort-value.md` with the full calculation and worked examples. `game-plan.md` §9, `visitors.md` §6 and §8, `simulator.md` §11 and `financial.md` §7 link to it.

Out of scope:
- the visitor generator and agents themselves
- prices and costs (#17)
- building pistes, restaurants and services
- milestones and area unlocks driven by reputation
- marketing

## Capabilities

### New Capabilities

- `resort-value`: the factor scores, visitor segments, segment appeal, the combined resort value with stars and reasons, the "not available yet" handling, recalculation and determinism.
- `resort-reputation`: the reputation value, its starting point, its nightly update towards a target, the asymmetric rise and fall, saving, and the effects it exposes to the visitor simulation (reputation factor, segment arrival weights, early-leave rule).
- `resort-value-panel`: the Resort menu entry and the panel that shows the value, reputation, factors and reasons, by mouse, touch and keyboard.

### Modified Capabilities

None in `openspec/specs/`. The Resort menu (`resort-menu`) and saving (`save-game`) come from the in-flight changes `game-hud-resort-menu` and `game-save-game`. The menu was designed for later entries, and the save format for later state, so this change adds to them through its own specs and does not modify their requirements.

## Impact

- **Depends on:**
  - `game-hud-resort-menu`, for the Resort menu
  - `game-save-game`, for saving reputation
  - `game-player-hud` and `game-engine-scaffolding`, for panels and tokens
  Apply this change after those.
- **Works with** #17 (economy), which supplies prices for the value-for-money factor, and with the future visitor-simulation change, which consumes the contracts. Factor inputs for pistes, restaurants and services come from their future changes. Until then, those factors are "not available yet".
- **Code:**
  - `Mogul.Simulation` gains a `ResortValue` area: factor calculators, the segment table, the combiner, `Reputation` and the provider interfaces each factor reads. Providers exist for lifts and accommodation already, and `GameSession` gains reputation in its save snapshot.
  - `Mogul.UI` gains the Resort value menu entry, the panel (UXML/USS) and its controller.
- **Docs:**
  - new `docs/resort-value.md`
  - links from the game plan and the visitors, simulator and financial docs
- **Tests:**
  - edit-mode tests for every factor formula, the segment weighting, the shortfall rule, the "not available" handling, the reputation update and the factor mapping, and determinism
  - play-mode tests for the menu entry and the panel at 44 px targets

## Assumptions & open questions

- **Assumption:** "resort value" means attractiveness to visitors, not the resort's monetary worth.
- **Assumption:** the issue's "about 5% like unprepared slopes" becomes a **freerider** profile of 5% of all visitors. It is drawn mostly from advanced and expert skiers, who score ungroomed pistes, moguls and powder positively.
- **Assumption:** reputation, not the instant resort value, drives arrivals, so one bad day doesn't empty the resort. It falls about twice as fast as it rises.
- **Assumption:** until visitors are simulated, the resort value stands in for visitor day ratings in the reputation target.
- **Assumption:** the panel lives in the Resort menu, and no new HUD pill is added.
- **Assumption:** the weights and thresholds in `design.md` are starting values to tune in play-testing. They live in one data asset so they can be tuned without code changes.
- **Open question:** should the player see exact numbers, or only labels and stars? This proposal shows both.
- **Open question:** should reputation be split later, for example per region of origin, or with a separate "safety reputation" as `emergency-services.md` hints?
- **Open question:** should reputation carry over between seasons in full, or decay a little in the off-season?
