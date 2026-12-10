# Tasks

## 1. Catalogue and metrics

- [x] 1.1 Add `Mogul.Simulation.Milestones` with `MilestoneDefinition`, `MilestoneMetric`, `MilestoneReward` (`TalerGrant`, `ReputationBoost`) and `MilestoneCatalogue` holding the starting set of design §8; verify with edit-mode tests: ids are unique, every prerequisite exists, there are no prerequisite cycles, and a catalogue with a duplicate id or a loop fails the check naming the ids
- [x] 1.2 Add `IMilestoneMetric` and the five metrics (`DailyVisitors`, `Lifts`, `Slopes`, `HighestTopStation` with optional kind, `ResortValueStars`) over a read-only `MilestoneContext` (design §2); verify with edit-mode tests per metric, including the chairlift at 2,150 m beside a tow lift at 2,300 m giving 2,150 for kind chairlift, and fixed-grip and detachable chairlifts both counting
- [x] 1.3 Add a daily distinct-visitor counter to the visitor system if none exists, reset at the nightly tick; verify with an edit-mode test that a visitor present all day counts once and the count restarts each night

## 2. Milestone system

- [x] 2.1 Add `MilestoneSystem` with per-id state (completed day, claimed day), `Evaluate()` using a start-of-evaluation snapshot for prerequisites, latched completion and a `Changed` event (design §3); verify with edit-mode tests: a chain advances one step per evaluation, a completed milestone stays completed after its metric falls, and two runs on the same state give the same result
- [x] 2.2 Register the system on `GameSession` as an `INightTick` after the reputation, and evaluate after each structure-built event (tow lift, chairlift, detachable chairlift, slope); verify with edit-mode tests that building a first tow lift while paused completes `first-lift` at once, and that `visitors-100` completes only at the night tick
- [x] 2.3 Add `Claim(id)`: Taler grant through `Ledger.Receive`, reputation boost through a new clamped `Reputation.Boost(int)`, once only (design §4); verify with edit-mode tests: Tl 400,000 + Tl 25,000 = Tl 425,000, a second claim changes nothing, claiming an uncompleted milestone returns false, a boost of 5 at 98 gives 100
- [x] 2.4 Add the completed-milestone query by id that throws on unknown ids; verify with edit-mode tests for completed, claimed, not completed and unknown ids

## 3. Notifications

- [x] 3.1 Add an optional `NotificationAction` (label, availability check, run) to `Notification`, and show it in `NotificationDrawerController` next to Close and Show me only while available (design §5); verify with play-mode tests: tapping Claim runs the action and marks the notification read, an unavailable action shows no button, and a notification without an action shows none
- [x] 3.2 Raise "Milestone reached: <title>" Info notifications with a Claim action for up to 3 completions per evaluation, and one combined "<N> milestones reached" notification for more; verify with edit-mode tests for 1 and 5 completions

## 4. Goals pill and Milestones panel

- [x] 4.1 Add the Goals pill with its unclaimed badge to the top-left HUD group, right of the money pill (design §6); verify with play-mode tests: placement at 1920×1080, hit target ≥ 44×44, badge text "2" with two unclaimed and hidden with none, no reaction to hover, and Night theme colours
- [x] 4.2 Extend the HUD fit tests (1280×720 to 3840×2160, 4:3 to 21:9, every UI scale) with the Goals pill; verify no bounds intersect and every element is fully visible
- [x] 4.3 Add `MilestonesPanel.uxml`/`.uss` and its controller with the Active, Completed and Upcoming groups, empty texts, progress bar plus text, Claim buttons, "Claimed" with date, and "After: <prerequisite>"; verify with play-mode tests on a new game and on a game with one claimed and one unclaimed milestone
- [x] 4.4 Wire live updates, Claim from the panel, closing (Close, tap outside, Escape, pill toggle) and the shared left-panel slot with the Resort value panel; verify with play-mode tests: building a third lift with the panel open moves "Build 3 lifts" to Completed, Claim updates the row, badge and money pill, opening the Goals panel closes the Resort value panel, and at 1280×720 at the largest UI scale all content scrolls into reach

## 5. Saving

- [x] 5.1 Add `MilestoneSnapshot` to `SaveSnapshot`, raise `SaveFormat.Current` to the next free version with a migration step adding an empty list, ship the new `vN.mgl` fixture, and run one evaluation after restore (design §7); verify with edit-mode tests: round trip keeps states and dates, an older fixture with two lifts loads and completes `first-lift`, unknown saved ids are ignored, and the save-coverage reflection test passes

## 6. Docs and play check

- [x] 6.1 Write `docs/milestones.md` (metrics, states, evaluation, rewards, starting set), link it from `docs/game-plan.md` §13, and add the Milestones folder and save format version to `docs/engine.md`; verify the links resolve and the tables match the catalogue
- [x] 6.2 Play a new game in the Game scene: build a tow lift and a slope while paused, claim both rewards (one from the notification, one from the panel), run a few days, then save and continue; verify by touch-only and mouse input that states, badge and balance are as expected after the reload
