# Proposal

> GitHub issue: [#37 [Game] - Milestones with rewards and a Goals panel](https://github.com/hexmasternl/mogul/issues/37)

## Why

Mogul is a sandbox with goals (game plan §13), but the game sets no goals and gives no rewards: after the first lift the player has no direction. Game plan §11 also opens new areas "as the player reaches milestones", so the area unlock of the MVP (§15 item 8, issue #36) needs milestones to exist. The data milestones measure (reputation, resort value stars, visitor counts, lifts and slopes) is already in the game.

## What Changes

- **Milestones (new):** a catalogue of milestones, each with an id, title, metric, target, reward and optional prerequisite. Metrics in this change: daily visitors, number of lifts, number of slopes, highest lift top station (optionally of one lift kind), and resort value stars. A milestone of a known metric is one catalogue row.
- **States:** upcoming (prerequisite not completed), active, completed (latched: stays completed if the value drops), claimed.
- **Evaluation:** every night after the reputation update, and straight away when a structure is built or demolished (also while paused). Deterministic.
- **Rewards:** a Taler grant (booked as income) or a reputation boost (capped at 100), applied once, on Claim. Unclaimed rewards wait without limit.
- **Notification with an action:** completing a milestone raises an Info notification "Milestone reached: <title>" whose open drawer shows a **Claim** button. More than 3 completions in one evaluation are combined into one notification. Notifications in general may carry one action button.
- **Goals pill and Milestones panel (new):** a Goals pill in the top-left HUD group, right of the money pill, with a number badge for unclaimed rewards. It opens a left-anchored, scrollable panel with Active (progress bar and "412 / 1,000" text), Completed (Claim button or "Claimed" with date) and Upcoming ("After: <prerequisite>") groups that update live.
- **Query for other systems:** whether a milestone is completed, by id, for the area unlocks of #36.
- **Saving:** completed and claimed state with game dates are saved; the save format goes up one version and older saves migrate.
- **Starting set:** 8 MVP milestones (see design §8).
- **Docs:** a new `docs/milestones.md` (metrics, states, evaluation, rewards, starting set), linked from `docs/game-plan.md` §13; `docs/engine.md` gets the save format version and the Milestones folder.

Out of scope: area unlocks themselves (#36), research point and cosmetic rewards (#34, #35, resort flag), milestones about village or mountain connections, the season summary report, difficulty-specific sets, platform achievements.

## Capabilities

### New Capabilities

- `resort-milestones`: milestone definitions and metrics, states, evaluation timing, rewards and claiming, the completion notification, the completed-milestone query, and saving with migration.
- `milestones-panel`: the Goals pill with its unclaimed badge, the Milestones panel with its groups, progress, Claim buttons, layout and input, and the HUD fit with the extra pill.

### Modified Capabilities

- `player-notifications`: a notification may carry one action button (label and command) shown next to Close in the open drawer; the button disappears when the action is no longer available.

## Impact

- **Simulation:** new `Mogul.Simulation.Milestones` (catalogue, metrics, `MilestoneSystem`), hooks into the nightly update and the build/demolish paths in `GameSession`, `Ledger.Receive` for Taler rewards, the reputation value for boosts, a daily distinct-visitor counter in the visitor system if none exists.
- **Notifications:** `Notification` gains an optional action; `NotificationDrawerController` shows it.
- **UI:** new Goals pill and Milestones panel (UI Toolkit, design tokens), HUD layout tests for the extra pill.
- **Saving:** `SaveSnapshot` gets milestone records; `SaveFormat.Current` + 1 with a migration step and a new `vN.mgl` fixture.
- **Assumptions & open questions** (from triage of #37):
  - "Daily skiers" is the number of distinct visitors (stay guests and day visitors) in the resort during one game day.
  - "4★ reputation" uses the resort value stars; the 0–100 reputation has labels, not stars.
  - The Goals pill goes in the top-left group because the top-right group (Resort, Time, Weather, Visitors) is full.
  - Rewards are Taler and reputation only; research points and cosmetics come with the research and identity work.
  - The catalogue is a code-side table like `HotelCatalogue`; that is "data-driven" enough for now.
  - Reward amounts are starting values to tune.
  - Open: should milestone sets differ by difficulty or map? Should timed "challenges" come later? Should a reputation boost decay like the rest of the reputation (it does here)?
