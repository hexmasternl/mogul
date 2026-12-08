# Design

## Context

Issue #37 asks for milestones with rewards and a panel to follow them (game plan §13). The game already has what the first metrics need: the resort value with stars (`resort-value`), the reputation with its nightly update (`Reputation`, driven through `INightTick` when the calendar date changes), the visitor system, built lifts and slopes with `...Built` events on `GameSession`, the `Ledger` for money, the notification drawer, and the save pipeline (`SaveSnapshot`, `Migrations`, format fixtures). Demolishing is not implemented for most structures yet. The area unlocks of #36 will consume completed milestones.

## Goals / Non-Goals

**Goals:**
- A catalogue of milestones with a small, extendable set of metrics.
- Deterministic evaluation at night and after builds and demolitions.
- Rewards claimed once, from the notification or the panel.
- A Goals pill and a Milestones panel that work by touch, mouse and keyboard.
- Saved state with migration, and a query for other systems.

**Non-Goals:**
- Area unlocks (#36), research point and cosmetic rewards (#34, #35), connection milestones.
- The season summary report, difficulty-specific sets, platform achievements.
- A designer asset or JSON file for milestones (see decision 1).

## Decisions

### 1. Catalogue as a code-side table

`Mogul.Simulation.Milestones.MilestoneCatalogue` is a static table of `MilestoneDefinition` records (id, title, `MilestoneMetric`, optional lift kind, target, `MilestoneReward`, optional prerequisite id), like `HotelCatalogue`. A new milestone of a known metric is one row. An edit-mode test checks unique ids, existing prerequisites and no cycles.

*Alternative:* a JSON `TextAsset` or ScriptableObject. Rejected for now: the Simulation assembly cannot read Unity assets directly, the other catalogues are code tables, and a table keeps determinism and tests simple. It can move to an asset later without changing the spec.

### 2. Metrics behind one interface

Each metric is an `IMilestoneMetric` with `long Measure(MilestoneContext)`, where the context gives read-only access to the session (lifts, slopes, resort value, daily visitor count). Metrics:

| Metric | Measured from |
| --- | --- |
| `DailyVisitors` | Distinct visitor ids present in the resort during the game day that just ended, counted by the visitor system and reset each night. Added if no such counter exists. |
| `Lifts` | Built tow lifts, chairlifts and detachable chairlifts. |
| `Slopes` | Built slopes. |
| `HighestTopStation` | Max top-station altitude (m, rounded down) over built lifts, filtered by kind; chairlift covers fixed-grip and detachable. 0 when none. |
| `ResortValueStars` | Current star rating from the resort value bands. |

Progress shown is `min(measure, target) / target`.

### 3. `MilestoneSystem` and evaluation

`MilestoneSystem` holds a `MilestoneState` per id (completed day, claimed day, both nullable) and implements `INightTick`. The session registers it **after** the reputation so stars and reputation are fresh. It also subscribes to the structure-built events (`TowLiftBuilt`, `SlopeBuilt`, chair and detachable lift built events) and, as they are added, to demolish events; each triggers an immediate `Evaluate()`. Building while paused raises those events too, so evaluation works while paused.

`Evaluate()` takes a snapshot of which milestones are completed at its start, then walks the catalogue in its fixed order: a milestone is active only if its prerequisite was completed in that snapshot, and becomes completed if its measure reaches the target. This makes chains advance one step per evaluation and keeps results order-independent. Completions are collected and reported together (decision 5).

### 4. Rewards and claiming

`MilestoneReward` is either `TalerGrant(long)` or `ReputationBoost(int)`. `Claim(id)` checks completed and not claimed, applies the reward, records the claimed day and raises `Changed`. A Taler grant uses `Ledger.Receive`; a reputation boost adds to `Reputation`'s current value with a new clamped `Boost(int)` method, so later nights move it towards its target as usual (the boost decays: open question). `Claim` on a wrong state is a no-op that returns false.

### 5. Notifications with an action

`Notification` gets an optional `NotificationAction` (label, `Func<bool> isAvailable`, `Action run`). `NotificationDrawerController` shows the button when present and `isAvailable()` holds, and hides it otherwise; tapping it runs the action and marks the notification read. The action is a closure, not saved state: a notification restored from a save (if notifications are saved) rebuilds its action from the milestone id, or loses it, which is fine because the panel always offers Claim. Up to 3 completions in one evaluation raise one notification each; more raise one combined notification without action.

### 6. Goals pill and Milestones panel

- **Pill:** a new element in the top-left HUD group, right of the money pill, same pill style, with a badge element bound to the unclaimed count. The speed controls of `game-hud-time-controls` sit below the money pill and are not affected. HUD layout tests get the Goals pill added to their element list for all sizes, ratios and UI scales.
- **Panel:** UI Toolkit document `MilestonesPanel.uxml` with styles from tokens only. Anchored left between the top HUD row and the bottom bar, scrollable, like the Resort value panel; a shared "left panel" slot closes the other panel when one opens. Rows are built from a read-only view (`MilestoneView`: id, title, state, progress, target, reward text, prerequisite title, dates). It listens to `MilestoneSystem.Changed`.
- **Input:** Close button, tap outside, Escape. All rows and buttons ≥ 44 × 44 reference pixels; progress and rewards are text.

### 7. Saving

`SaveSnapshot` gets `List<MilestoneSnapshot>` (id, completed game day or null, claimed game day or null). `SaveFormat.Current` goes up by one; the migration step adds an empty list. On load, unknown ids are dropped, missing ids start not completed, and an evaluation runs once the session is restored, so an older save completes what is already met (with the combined notification when more than 3). A new `vN.mgl` fixture is added. The reflection test that guards unsaved state covers `MilestoneSystem`.

### 8. Starting set and docs

| Id | Title | Metric / target | Prerequisite | Reward |
| --- | --- | --- | --- | --- |
| `first-lift` | Open your first lift | Lifts ≥ 1 | — | Tl 25,000 |
| `first-slope` | Build your first slope | Slopes ≥ 1 | — | Tl 25,000 |
| `visitors-100` | Reach 100 daily visitors | Daily visitors ≥ 100 | `first-lift` | Tl 50,000 |
| `lifts-3` | Build 3 lifts | Lifts ≥ 3 | `first-lift` | Tl 100,000 |
| `stars-3` | Earn 3 stars | Resort value stars ≥ 3 | `first-slope` | Reputation +3 |
| `visitors-1000` | Reach 1,000 daily visitors | Daily visitors ≥ 1,000 | `visitors-100` | Tl 250,000 |
| `chairlift-2200` | Build a chairlift to 2,200 m | Highest top station (chairlift) ≥ 2,200 | `lifts-3` | Tl 250,000 |
| `stars-4` | Earn 4 stars | Resort value stars ≥ 4 | `stars-3` | Reputation +5 |

Amounts are starting values to tune. Docs: new `docs/milestones.md` with the metrics, states, evaluation, rewards and this table; `docs/game-plan.md` §13 links to it; `docs/engine.md` gets the Milestones folder and the save format version note.

## Risks / Trade-offs

- **Daily visitor counter cost** → a `HashSet<int>` of visitor ids per day is small; cleared each night.
- **Reward inflation** (Tl 700,000 over the set against a Tl 1,000,000 start) → values live in the catalogue and are easy to tune after playtests.
- **Concurrent changes touch the save format and HUD** (`game-play-open-to-public`, `game-hud-time-controls`) → take the next free format version when applying, and rebase the HUD layout tests on whatever is merged.
- **No demolish yet for most structures** → the evaluation hook is written against the build events now; each demolish feature calls `Evaluate()` when it lands.
- **Reputation boost decays** → acceptable for now; open question below.

## Open Questions

- Should milestone sets differ by difficulty or map?
- Should timed or optional "challenges" come later?
- Should a reputation boost be permanent (raise the target) instead of decaying with the rest of the reputation?
- Should the season summary (`docs/seasons.md` §7) list milestones reached? Expected yes, when the summary is built.
