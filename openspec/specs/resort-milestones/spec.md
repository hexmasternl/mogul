# resort-milestones Specification

## Purpose

TBD - created by archiving change game-play-milestones. Update Purpose after archive.

## Requirements

### Requirement: Milestone definitions

The game SHALL have a catalogue of milestones. Each milestone MUST have a unique id, a title, a metric, a whole-number target, one reward and at most one prerequisite milestone. The catalogue MUST support these metrics:
- **Daily visitors:** the number of distinct visitors (stay guests and day visitors) in the resort during one game day.
- **Lifts:** the number of built lifts.
- **Slopes:** the number of built slopes.
- **Highest lift top station:** the highest top-station altitude in metres of any built lift, optionally limited to one lift kind: tow lift, or chairlift (fixed-grip and detachable chairlifts both count).
- **Resort value stars:** the current star rating of the resort value.

A milestone with a known metric MUST be addable as one catalogue entry without other code changes.

#### Scenario: Chairlift altitude milestone
- **GIVEN** the milestone "Build a chairlift to 2,200 m" with metric highest lift top station, kind chairlift, target 2,200
- **WHEN** the highest chairlift top station is at 2,150 m and a tow lift ends at 2,300 m
- **THEN** the milestone's progress is 2,150 of 2,200 and it is not completed

### Requirement: Catalogue is checked

The catalogue SHALL be checked for unique ids, prerequisites that exist, and no prerequisite cycles.

#### Scenario: Catalogue check
- **WHEN** the catalogue holds two milestones with the same id, or a prerequisite chain that loops
- **THEN** the catalogue test fails and names the offending ids

### Requirement: Milestone states

Each milestone SHALL be in one of these states: **upcoming** while its prerequisite is not completed, **active** while it has no prerequisite or its prerequisite is completed and its target is not yet reached, **completed** once its target was reached at an evaluation, and **claimed** once its reward was applied. A milestone MUST become completed only from active. Once completed, a milestone MUST stay completed (or claimed) even if its metric later falls below the target.

#### Scenario: Prerequisite gates progress
- **GIVEN** "Reach 1,000 daily visitors" has the prerequisite "Reach 100 daily visitors", which is not completed
- **WHEN** a night is evaluated with 1,200 daily visitors
- **THEN** "Reach 100 daily visitors" becomes completed and "Reach 1,000 daily visitors" becomes active but not completed in that evaluation

#### Scenario: Completion is kept
- **GIVEN** "Build 3 lifts" is completed
- **WHEN** the player demolishes one of the three lifts
- **THEN** "Build 3 lifts" is still completed

### Requirement: Evaluation timing

Milestones SHALL be evaluated once every night, after the nightly reputation update, and straight away after a structure is built or demolished, also while game time is paused. In one evaluation a milestone whose prerequisite was completed earlier in the same evaluation MUST NOT be completed as well. Evaluation MUST be deterministic: the same game state gives the same results.

#### Scenario: Build while paused
- **GIVEN** the game is paused and no lift exists
- **WHEN** the player confirms the build of a first tow lift
- **THEN** the milestone "Open your first lift" is completed straight away

#### Scenario: Daily metric only at night
- **WHEN** the visitor count rises past 100 during the day
- **THEN** "Reach 100 daily visitors" completes at that night's evaluation, not before

### Requirement: Rewards are claimed once

A milestone's reward SHALL be applied only when the player claims it, and exactly once. A **Taler grant** MUST be added to the balance as income. A **reputation boost** MUST add its points to the reputation, capped at 100. Unclaimed rewards MUST wait without a time limit. Claiming a milestone that is not completed or already claimed MUST do nothing.

#### Scenario: Claim a Taler grant
- **GIVEN** "Open your first lift" is completed with a reward of Tl 25,000 and the balance is Tl 400,000
- **WHEN** the player claims it
- **THEN** the balance is Tl 425,000, the milestone is claimed, and claiming it again changes nothing

#### Scenario: Reputation boost is capped
- **GIVEN** the reputation is 98
- **WHEN** the player claims a milestone with a reputation boost of 5
- **THEN** the reputation is 100

### Requirement: Completion notification

When a milestone is completed, the game SHALL raise an Info notification titled "Milestone reached: <title>" whose message names the reward, with a **Claim** action. When more than 3 milestones complete in one evaluation, the game MUST raise a single Info notification "<N> milestones reached" with no Claim action, whose message lists their titles and points to the Goals panel.

#### Scenario: One milestone
- **WHEN** "Open your first lift" is completed
- **THEN** an Info notification "Milestone reached: Open your first lift" is raised with a Claim action

#### Scenario: Many at once
- **WHEN** an older save loads and 5 milestones complete in the first evaluation
- **THEN** one Info notification "5 milestones reached" is raised

### Requirement: Completed milestone query

Other systems SHALL be able to ask, by milestone id, whether a milestone is completed (claimed counts as completed). Asking for an unknown id MUST fail loudly rather than answer false.

#### Scenario: Area unlock asks
- **GIVEN** "Build 3 lifts" is completed but not claimed
- **WHEN** a system asks whether "Build 3 lifts" is completed
- **THEN** the answer is yes

### Requirement: Milestones are saved

The save game SHALL store, per milestone id, whether it is completed and claimed and the game dates of both. Loading MUST restore the states exactly. A save without milestone data MUST load with every milestone not completed, and the first evaluation after loading MUST complete the ones already met. Saved ids that are no longer in the catalogue MUST be ignored.

#### Scenario: Round trip
- **GIVEN** one milestone claimed and one completed but unclaimed
- **WHEN** the game is saved and loaded
- **THEN** the same milestone is claimed, the other is still waiting to be claimed, and both show their original dates

#### Scenario: Older save
- **WHEN** a save from the previous format version with two lifts is loaded
- **THEN** it loads, and the first evaluation completes "Open your first lift"
