# Milestones

Mogul is a sandbox with goals ([game-plan.md](game-plan.md) §13). Milestones give the player direction after the first lift and pay a reward when they are reached. Later, the area unlocks ([game-plan.md](game-plan.md) §11) can ask whether a milestone is completed.

Milestones belong to one resort and are saved with it; [achievements](achievements.md) are different: they belong to the player across every game, live in a profile file instead of the save, pay no in-game reward and are turned off for sandbox games and debug cheats (see [achievements.md](achievements.md) §7).

The code is in `Mogul.Simulation.Milestones` (`MilestoneCatalogue`, `MilestoneMetrics`, `MilestoneSystem`), wired into `GameSession.Milestones`. The UI is the Goals pill and the Milestones panel in `Mogul.UI.Hud` (`GoalsPillController`, `MilestonesPanel`).

## 1. Catalogue

The milestones are a code-side table, `MilestoneCatalogue.All`, like the hotel catalogue. Each row has an id, a title, a metric, a whole-number target, one reward and at most one prerequisite. A new milestone of a known metric is one row. A test checks that ids are unique, that every prerequisite exists and that the prerequisites have no cycles.

## 2. Metrics

| Metric | Measured from |
| --- | --- |
| Daily visitors | The distinct visitors (stay guests and day visitors) in the resort during the game day that just ended. Every arrival is counted; the night closes the day and the next day starts with the visitors still in the resort. |
| Lifts | Built lifts of every kind. |
| Slopes | Built slopes. |
| Highest top station | The highest top-station ground altitude (m, rounded down) of the built lifts, optionally of one kind: tow lift, or chairlift (fixed-grip and detachable both count). 0 when there is none. |
| Resort value stars | The current star rating of the resort value ([resort-value.md](resort-value.md)). |
| Balance | The ledger balance in Taler (negative in debt). Scenario goals only. |
| Reputation | The reputation, rounded down to whole points (0 to 100). Scenario goals only. |

**Scenario goals** ([game-plan.md](game-plan.md) §13) use these metrics with a target and "at least" or "at most". They are evaluated at the same moments as milestones (below), after the bank's day change, but they are not latched: a scenario is won only when every goal is met at the same evaluation, on or before its deadline (the nightly evaluation judges the day that just ended), and lost at the day change after the deadline or in administration. The outcome is latched and saved with the goals' last values. In a scenario the Goals panel shows the scenario's name, deadline and days left, and each goal as a bar and text ("1,240 / 5,000", "−Tl 40,000 / Tl 0") above the milestones; milestones keep working.

The panel shows progress as `min(value, target) / target`, as a bar and as text such as "412 / 1,000".

## 3. States

- **Upcoming:** the prerequisite is not completed yet.
- **Active:** no prerequisite, or the prerequisite is completed, and the target is not reached yet.
- **Completed:** the target was reached at an evaluation. Completion is latched: the milestone stays completed if the value falls later, for example when a lift is demolished.
- **Claimed:** the reward was applied.

## 4. Evaluation

Milestones are evaluated every night, after the reputation update and the daily visitor count, and straight after a lift or slope is built or a lift is taken out of the game. Builds raise their events at once, so this also works while the game is paused.

An evaluation takes a snapshot of the completed milestones at its start. A milestone can only complete if its prerequisite was already completed in that snapshot, so a chain advances one step per evaluation. The catalogue is walked in its fixed order, so the same state always gives the same result.

## 5. Rewards and claiming

A reward is applied only when the player claims it, once. Unclaimed rewards wait without a time limit.

- **Taler grant:** booked as other income through the ledger.
- **Reputation boost:** added to the reputation, capped at 100. Later nights move the reputation towards its target as usual, so the boost decays (open question: should it be permanent?).

Completing a milestone raises an Info notification "Milestone reached: <title>" that names the reward and has a **Claim** action. The action is shown only while the reward waits; claiming in the Goals panel hides it. When more than 3 milestones complete in one evaluation, one notification "<N> milestones reached" lists their titles and points to the Goals panel instead.

The Goals pill sits right of the money pill. Its badge counts the unclaimed rewards. It opens the Milestones panel with the Active, Completed and Upcoming groups. The Milestones panel and the Resort value panel are never open at the same time.

## 6. Saving

Save format 31 stores, per milestone id, the game time of completion and of the claim, the next notification id and the daily visitor count. Saved ids that are no longer in the catalogue are ignored and missing ids start not completed. While a save is restored the milestones are not evaluated; once it is restored they are evaluated once, so an older save completes what it already meets.

## 7. Starting set

| Id | Title | Metric / target | Prerequisite | Reward |
| --- | --- | --- | --- | --- |
| `first-lift` | Open your first lift | Lifts ≥ 1 | — | Tl 25,000 |
| `first-slope` | Build your first slope | Slopes ≥ 1 | — | Tl 25,000 |
| `visitors-100` | Reach 100 daily visitors | Daily visitors ≥ 100 | `first-lift` | Tl 50,000 |
| `lifts-3` | Build 3 lifts | Lifts ≥ 3 | `first-lift` | Tl 100,000 |
| `stars-3` | Earn 3 stars | Resort value stars ≥ 3 | `first-slope` | Reputation +3 |
| `visitors-1000` | Reach 1,000 daily visitors | Daily visitors ≥ 1,000 | `visitors-100` | Tl 250,000 |
| `chairlift-2200` | Build a chairlift to 2,200 m (on the base map; on other maps 1,000 m above the valley, at most the summit band: 1,750 m on Pinewood Hills, 2,600 m on Glacier Crown) | Highest top station (chairlift) ≥ that altitude | `lifts-3` | Tl 250,000 |
| `stars-4` | Earn 4 stars | Resort value stars ≥ 4 | `stars-3` | Reputation +5 |

The amounts are starting values to tune after playtests.

## 8. Open questions

- Should milestone sets differ by difficulty or map?
- Should timed or optional "challenges" come later?
- Should a reputation boost be permanent instead of decaying?
- Should the season summary list the milestones reached?
